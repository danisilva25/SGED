namespace BNCC.Sync.Validacao.Interfaces;

public interface IValidadorEstruturalBncc
{
    Task<ResultadoValidacaoEstruturalBncc> ValidarAsync(
        string caminhoArquivo,
        CancellationToken cancellationToken = default);
}