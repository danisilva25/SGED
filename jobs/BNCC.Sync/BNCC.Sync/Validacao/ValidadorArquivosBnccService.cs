using Application.Validacao;
using BNCC.Sync.Validacao.Interfaces;

namespace BNCC.Sync.Validacao;

public sealed class ValidadorArquivosBnccService
    : IValidadorArquivosBnccService
{
    private readonly IConsolidadorArquivosBncc _consolidador;
    private readonly IValidadorBncc _validadorBncc;

    public ValidadorArquivosBnccService(
        IConsolidadorArquivosBncc consolidador,
        IValidadorBncc validadorBncc)
    {
        ArgumentNullException.ThrowIfNull(consolidador);
        ArgumentNullException.ThrowIfNull(validadorBncc);

        _consolidador = consolidador;
        _validadorBncc = validadorBncc;
    }

    public async Task<ResultadoValidacaoArquivosBncc> ValidarAsync(
        string pastaDados,
        IReadOnlyDictionary<string, ReferenciaHabilidade>? referencia = null,
        CancellationToken cancellationToken = default)
    {
        var consolidacao = await _consolidador.ConsolidarAsync(
            pastaDados,
            cancellationToken);

        if (!consolidacao.Valido)
        {
            return new ResultadoValidacaoArquivosBncc(
                consolidacao,
                null);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var validacaoSemantica = _validadorBncc.Validar(
            consolidacao.Documento!,
            referencia);

        return new ResultadoValidacaoArquivosBncc(
            consolidacao,
            validacaoSemantica);
    }
}