
using Infrastructure.Json.Models;
using Newtonsoft.Json;
using UglyToad.PdfPig;

namespace BNCC.Sync.Agente;

public sealed class ProcessadorBncc : IDisposable
{
    private readonly PdfDocument _pdf;
    private readonly IAgenteBncc _agente;
    private readonly IMapeadorFonteBncc _mapeadorFonte;
    private readonly string _pastaDados;
    private readonly IConsolidadorResultadoBncc _consolidador;
    public ProcessadorBncc(
        string caminhoPdf,
        string pastaDados,
        IMapeadorFonteBncc mapeadorFonte,
        IConsolidadorResultadoBncc consolidador,
        IAgenteBncc agente)
    {
        ArgumentNullException.ThrowIfNull(mapeadorFonte);
        ArgumentNullException.ThrowIfNull(consolidador);
        ArgumentNullException.ThrowIfNull(agente);

        _pdf = PdfDocument.Open(caminhoPdf);
        _pastaDados = pastaDados;
        _mapeadorFonte = mapeadorFonte;
        _consolidador = consolidador;
        _agente = agente;

        Directory.CreateDirectory(_pastaDados);
    }

    public int TotalPaginas => _pdf.NumberOfPages;

    public async Task<Root> ProcessarLoteAsync(
        int paginaInicial,
        int paginaFinal,
        CancellationToken cancellationToken = default)
    {
        ValidarIntervalo(paginaInicial, paginaFinal);

        if (paginaInicial != paginaFinal)
        {
            throw new InvalidOperationException(
                "O processamento atual exige uma página por lote.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var pagina = _pdf.GetPage(paginaInicial);

        var conteudo = $"""
            [PÁGINA {paginaInicial}]
            {pagina.Text}
            """;

        var resultado = await ExtrairPaginaAsync(
            conteudo,
            cancellationToken);

        _mapeadorFonte.Mapear(resultado, paginaInicial);

        await SalvarResultadoAsync(
            resultado,
            paginaInicial,
            paginaFinal,
            cancellationToken);

        Console.WriteLine(
            $"Lote {paginaInicial:D4} processado.");

        return resultado;
    }

    private async Task<Root> ExtrairPaginaAsync(
        string conteudo,
        CancellationToken cancellationToken)
    {
        if (!DivisorHabilidadesBncc.PodeDividir(conteudo))
        {
            Console.WriteLine(
                "Página sem necessidade de divisão. Extraindo conteúdo completo.");

            return await _agente.ExtrairAsync(
                conteudo,
                cancellationToken);
        }

        Console.WriteLine(
            "Página com múltiplas habilidades. Iniciando divisão.");

        var (parte1, parte2) = DivisorHabilidadesBncc.Dividir(conteudo);

        Console.WriteLine("Extraindo primeira parte...");

        var resultadoParte1 = await _agente.ExtrairAsync(
            parte1,
            cancellationToken);

        Console.WriteLine("Primeira parte extraída.");

        cancellationToken.ThrowIfCancellationRequested();

        Console.WriteLine("Extraindo segunda parte...");
        
        var resultadoParte2 = await _agente.ExtrairAsync(
            parte2,
            cancellationToken);

        Console.WriteLine("Segunda parte extraída.");
        
        return _consolidador.Consolidar(
            resultadoParte1,
            resultadoParte2);
    }

    private void ValidarIntervalo(int paginaInicial, int paginaFinal)
    {
        if (paginaInicial < 1 ||
            paginaFinal < paginaInicial ||
            paginaFinal > TotalPaginas)
        {
            throw new ArgumentOutOfRangeException(
                nameof(paginaInicial),
                $"Intervalo inválido: {paginaInicial}-{paginaFinal}.");
        }
    }

    private async Task SalvarResultadoAsync(
        Root resultado,
        int paginaInicial,
        int paginaFinal,
        CancellationToken cancellationToken)
    {
        var caminhoParcial = Path.Combine(
            _pastaDados,
            $"pagina_{paginaInicial:D4}.json");

        var json = JsonConvert.SerializeObject(
            resultado,
            Formatting.Indented);

        await File.WriteAllTextAsync(
            caminhoParcial,
            json,
            cancellationToken);
    }

    public void Dispose()
    {
        _pdf.Dispose();
    }
}
