namespace BNCC.Sync.Fonte;

public interface IFonteBnccService
{
    public Task<StatusAtualizacaoFonte> AtualizarAsync(
        string url,
        string caminhoDestino,
        CancellationToken cancellationToken = default);
}