namespace BNCC.Sync.Validacao.Interfaces;

public interface IConsolidadorArquivosBncc
{
    Task<ResultadoConsolidacaoBncc> ConsolidarAsync(
        string pastaDados,
        CancellationToken cancellationToken = default);
}