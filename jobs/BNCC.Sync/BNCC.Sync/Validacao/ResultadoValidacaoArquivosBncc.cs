using Application.Validacao;

namespace BNCC.Sync.Validacao;

public sealed class ResultadoValidacaoArquivosBncc
{
    public ResultadoConsolidacaoBncc Consolidacao { get; }

    public ResultadoValidacaoBncc? ValidacaoSemantica { get; }

    public bool Valido =>
        Consolidacao.Valido &&
        ValidacaoSemantica?.Valido == true;

    public ResultadoValidacaoArquivosBncc(
        ResultadoConsolidacaoBncc consolidacao,
        ResultadoValidacaoBncc? validacaoSemantica)
    {
        ArgumentNullException.ThrowIfNull(consolidacao);

        Consolidacao = consolidacao;
        ValidacaoSemantica = validacaoSemantica;
    }
}