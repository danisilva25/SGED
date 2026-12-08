using Infrastructure.Json.Models;

namespace BNCC.Sync.Validacao;

public sealed class ResultadoConsolidacaoBncc
{
    public Root? Documento { get; }

    public IReadOnlyList<ResultadoValidacaoEstruturalBncc> Validacoes { get; }

    public bool Valido =>
        Documento is not null &&
        Validacoes.Count > 0 &&
        Validacoes.All(validacao => validacao.Valido);

    public ResultadoConsolidacaoBncc(
        Root? documento,
        IReadOnlyList<ResultadoValidacaoEstruturalBncc> validacoes)
    {
        ArgumentNullException.ThrowIfNull(validacoes);

        Documento = documento;
        Validacoes = validacoes;
    }
}