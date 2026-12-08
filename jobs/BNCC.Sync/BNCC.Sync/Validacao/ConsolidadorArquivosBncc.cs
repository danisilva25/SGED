
using BNCC.Sync.Validacao.Interfaces;
using Infrastructure.Json.Models;
using Newtonsoft.Json;

namespace BNCC.Sync.Validacao;

public sealed class ConsolidadorArquivosBncc
    : IConsolidadorArquivosBncc
{
    private readonly IValidadorEstruturalBncc _validadorEstrutural;
    private readonly Source _source;

    public ConsolidadorArquivosBncc(
        IValidadorEstruturalBncc validadorEstrutural,
        Source source)
    {
        ArgumentNullException.ThrowIfNull(validadorEstrutural);
        ArgumentNullException.ThrowIfNull(source);

        _validadorEstrutural = validadorEstrutural;
        _source = source;
    }

    public async Task<ResultadoConsolidacaoBncc> ConsolidarAsync(
        string pastaDados,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pastaDados);

        if (!Directory.Exists(pastaDados))
        {
            throw new DirectoryNotFoundException(
                $"Pasta não encontrada: {pastaDados}");
        }

        var arquivos = Directory
            .GetFiles(pastaDados, "parcial_*.json")
            .OrderBy(ObterPaginaInicial)
            .ToArray();

        if (arquivos.Length == 0)
        {
            throw new InvalidOperationException(
                "Nenhum arquivo parcial foi encontrado.");
        }

        var validacoes = new List<ResultadoValidacaoEstruturalBncc>();

        foreach (var arquivo in arquivos)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var validacao = await _validadorEstrutural.ValidarAsync(
                arquivo,
                cancellationToken);

            validacoes.Add(validacao);
        }

        if (validacoes.Any(validacao => !validacao.Valido))
        {
            return new ResultadoConsolidacaoBncc(
                null,
                validacoes);
        }

        var documentos = new List<Root>();

        foreach (var arquivo in arquivos)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var json = await File.ReadAllTextAsync(
                arquivo,
                cancellationToken);

            var documento = JsonConvert.DeserializeObject<Root>(json)
                ?? throw new InvalidDataException(
                    $"Não foi possível desserializar: {arquivo}");

            if (documento.Curriculum is null)
            {
                throw new InvalidDataException(
                    $"A propriedade curriculum não pode ser nula: {arquivo}");
            }

            documentos.Add(documento);
        }

        var consolidado = new Root
        {
            Source = CriarSource(),
            Curriculum = documentos
                .SelectMany(documento => documento.Curriculum)
                .ToList()
        };

        return new ResultadoConsolidacaoBncc(
            consolidado,
            validacoes);
    }

    private Source CriarSource()
    {
        return new Source
        {
            Name = _source.Name,
            Document = _source.Document,
            Version = _source.Version,
            File = _source.File
        };
    }

    private static int ObterPaginaInicial(string caminho)
    {
        var nome = Path.GetFileNameWithoutExtension(caminho);
        var partes = nome.Split('_');

        if (partes.Length != 3 ||
            !int.TryParse(partes[1], out var paginaInicial) ||
            !int.TryParse(partes[2], out _))
        {
            throw new InvalidDataException(
                $"Nome de arquivo parcial inválido: {nome}");
        }

        return paginaInicial;
    }
}
