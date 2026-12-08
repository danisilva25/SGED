using Application.Mapeadores.CatalogoComponentesCurriculares;
using Application.Validacao;
using BNCC.Sync.Agente;
using BNCC.Sync.Extracao;
using BNCC.Sync.Fonte;
using BNCC.Sync.Validacao;
using DotNetEnv;
using Infrastructure.Gemini;
using Infrastructure.Ollama;
using Infrastructure.Persistence;
using Infrastructure.RabbitMq;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Infrastructure.Json.Models;

Env.Load();

const int paginasPorLote = 1;

const string urlPdf =
    "https://basenacionalcomum.mec.gov.br/images/BNCC_EI_EF_110518_versaofinal_site.pdf";

const string pastaDados =
    "/home/danilo/Área de trabalho/Backup/SGED/SGED/data/bncc";

var pastaParciais = Path.Combine(pastaDados, "parciais");

Directory.CreateDirectory(pastaDados);

Directory.CreateDirectory(pastaParciais);

var caminhoPdf = Path.Combine(pastaDados, "bncc.pdf");

using var cts = new CancellationTokenSource();
var cancellationToken = cts.Token;

var connectionString =
    Environment.GetEnvironmentVariable("BNCC_DATABASE_CONNECTION")
    ?? throw new InvalidOperationException(
        "A variável BNCC_DATABASE_CONNECTION não foi configurada.");

var opcoesDb = new DbContextOptionsBuilder<BnccSyncDbContext>()
    .UseNpgsql(connectionString)
    .Options;

var fabricaDb = new BnccSyncDbContextFactory(opcoesDb);
var controle = new ControleProcessamentoBncc(fabricaDb);

using var httpClient = new HttpClient
{
    Timeout = TimeSpan.FromMinutes(5)
};

var fonteBncc = new FonteBnccService(httpClient);

var preparacao = await fonteBncc.PrepararAtualizacaoAsync(
    urlPdf,
    caminhoPdf,
    cancellationToken);

try
{
    if (preparacao.HouveAlteracao)
    {
        Console.WriteLine(
            "Nova versão da fonte BNCC identificada.");

        await controle.ReiniciarAsync(
            preparacao.TotalPaginas,
            paginasPorLote,
            cancellationToken);

        fonteBncc.ConfirmarAtualizacao(
            preparacao,
            caminhoPdf);

        Console.WriteLine(
            "Fonte atualizada e controle de processamento reiniciado.");
    }
    else
    {
        Console.WriteLine(
            "A fonte BNCC não sofreu alterações.");
    }
}
finally
{
    fonteBncc.DescartarPreparacao(preparacao);
}


var agenteOllama = new AgenteBncc(
    new OllamaOptions());

var agenteGemini = new AgenteBnccGemini(
    new GeminiOptions());

var agente = new AgenteBnccComFallback(
    agenteOllama,
    agenteGemini);


var mapeadorFonte = new MapeadorFonteBncc();
var consolidador = new ConsolidadorResultadoBncc();

using var processador = new ProcessadorBncc(
    caminhoPdf,
    pastaParciais,
    mapeadorFonte,
    consolidador,
    agente);


var rabbitOptions = new RabbitMqOptions
{
    Host = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",

    Port = int.TryParse(
        Environment.GetEnvironmentVariable("RABBITMQ_PORT"),
        out var porta)
        ? porta
        : 5672,

    Username = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME") ?? "guest",
    Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest",
    VirtualHost = Environment.GetEnvironmentVariable("RABBITMQ_VHOST") ?? "/",
    Queue = Environment.GetEnvironmentVariable("RABBITMQ_QUEUE") ?? "bncc.extracao"
};

var extrator = new ExtratorBnccService(
    processador,
    controle,
    rabbitOptions);

await extrator.ExtrairAsync(
    paginasPorLote,
    cancellationToken);

Console.WriteLine("Etapa de extração finalizada.");

var sourceBncc = new Source
{
    Name = "BNCC",
    Document = "Base Nacional Comum Curricular",
    Version = "versao-final",
    File = Path.GetFileName(caminhoPdf)
};

var validadorEstruturalParcial = new ValidadorEstruturalBncc(
    SchemaExtracaoBncc.Criar());

var validadorEstruturalFinal = new ValidadorEstruturalBncc();

var consolidadorArquivos = new ConsolidadorArquivosBncc(
    validadorEstruturalParcial,
    sourceBncc);

var catalogoComponentesCurriculares = new CatalogoComponentesCurriculares();

var validadorBncc = new ValidadorBncc(
    catalogoComponentesCurriculares);

var validadorArquivos = new ValidadorArquivosBnccService(
    consolidadorArquivos,
    validadorBncc);

var resultadoValidacao = await validadorArquivos.ValidarAsync(
    pastaParciais,
    cancellationToken: cancellationToken);

if (!resultadoValidacao.Valido)
{
    Console.WriteLine("A validação da BNCC encontrou inconsistências.");

    foreach (var validacao in resultadoValidacao.Consolidacao.Validacoes)
        foreach (var erro in validacao.Erros)
            Console.WriteLine(
                $"[ESTRUTURAL] {validacao.Arquivo} | " +
                $"{erro.Localizacao} | {erro.Regra}: {erro.Mensagem}");

    if (resultadoValidacao.ValidacaoSemantica is not null)
        foreach (var ocorrencia in resultadoValidacao.ValidacaoSemantica.Ocorrencias)
            Console.WriteLine(
                $"[SEMÂNTICA] {ocorrencia.Localizacao} | " +
                $"{ocorrencia.Tipo}: {ocorrencia.Mensagem}");
    

    throw new InvalidOperationException(
        "A validação dos arquivos BNCC não foi concluída com sucesso.");
}

Console.WriteLine("Validação estrutural e semântica finalizada com sucesso.");


var documentoConsolidado =
    resultadoValidacao.Consolidacao.Documento
    ?? throw new InvalidOperationException(
        "O documento consolidado não foi encontrado.");

var mapeadorBncc = new MapeadorBncc();

var documentoFinal = mapeadorBncc.Mapear(
    documentoConsolidado);

var caminhoCurrent = Path.Combine(
    pastaDados,
    "current.json");

var caminhoTemporario = Path.Combine(
    pastaDados,
    "current.tmp.json");

try
{
    var jsonFinal = documentoFinal.ToJsonString(
        new JsonSerializerOptions
        {
            WriteIndented = true
        });

    await File.WriteAllTextAsync(
        caminhoTemporario,
        jsonFinal,
        cancellationToken);

    var validacaoFinal = await validadorEstruturalFinal.ValidarAsync(
        caminhoTemporario,
        cancellationToken);

    if (!validacaoFinal.Valido)
    {
        Console.WriteLine(
            "O JSON final apresentou inconsistências estruturais.");

        foreach (var erro in validacaoFinal.Erros)
        {
            Console.WriteLine(
                $"[JSON FINAL] {erro.Localizacao} | " +
                $"{erro.Regra}: {erro.Mensagem}");
        }

        throw new InvalidOperationException(
            "O documento final não passou na validação estrutural.");
    }

    File.Move(
        caminhoTemporario,
        caminhoCurrent,
        overwrite: true);

    Console.WriteLine(
        $"Documento BNCC gerado e validado: {caminhoCurrent}");
}
finally
{
    if (File.Exists(caminhoTemporario))
        File.Delete(caminhoTemporario);
}

