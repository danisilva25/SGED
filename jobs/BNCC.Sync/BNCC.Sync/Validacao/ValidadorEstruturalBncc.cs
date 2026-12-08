
using System.Text.Json.Nodes;
using BNCC.Sync.Agente;
using BNCC.Sync.Validacao.Interfaces;
using Json.Schema;

namespace BNCC.Sync.Validacao;

public sealed class ValidadorEstruturalBncc : IValidadorEstruturalBncc
{
    private readonly JsonSchema _schema;

    private readonly EvaluationOptions _opcoes = new()
    {
        OutputFormat = OutputFormat.Hierarchical
    };

    public ValidadorEstruturalBncc()
        : this(SchemaBncc.Criar())
    {
    }

    public ValidadorEstruturalBncc(JsonObject schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        _schema = JsonSchema.FromText(schema.ToJsonString());
    }

    public async Task<ResultadoValidacaoEstruturalBncc> ValidarAsync(
        string caminhoArquivo,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(caminhoArquivo);

        var erros = new List<ErroValidacaoEstruturalBncc>();

        var conteudo = await File.ReadAllTextAsync(
            caminhoArquivo,
            cancellationToken);

        try
        {
            using var documento = System.Text.Json.JsonDocument.Parse(conteudo);

            var resultado = _schema.Evaluate(
                documento.RootElement,
                _opcoes);

            ExtrairErros(resultado, erros);
        }
        catch (System.Text.Json.JsonException ex)
        {
            erros.Add(new("$", "JSON inválido", ex.Message));
        }

        return new ResultadoValidacaoEstruturalBncc(
            caminhoArquivo,
            erros);
    }

    private static void ExtrairErros(
        EvaluationResults resultado,
        ICollection<ErroValidacaoEstruturalBncc> erros)
    {
        if (resultado.Errors is not null)
        {
            foreach (var erro in resultado.Errors)
            {
                erros.Add(new(
                    resultado.InstanceLocation.ToString(),
                    erro.Key,
                    erro.Value));
            }
        }

        if (resultado.Details is null)
        {
            return;
        }

        foreach (var detalhe in resultado.Details)
        {
            ExtrairErros(detalhe, erros);
        }
    }
}
