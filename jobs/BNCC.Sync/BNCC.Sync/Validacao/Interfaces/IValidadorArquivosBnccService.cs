using Application.Validacao;

namespace BNCC.Sync.Validacao.Interfaces;

public interface IValidadorArquivosBnccService
{
    Task<ResultadoValidacaoArquivosBncc> ValidarAsync(
        string pastaDados,
        IReadOnlyDictionary<string, ReferenciaHabilidade>? referencia = null,
        CancellationToken cancellationToken = default);
}