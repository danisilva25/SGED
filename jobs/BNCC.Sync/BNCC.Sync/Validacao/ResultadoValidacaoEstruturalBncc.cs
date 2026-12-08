namespace BNCC.Sync.Validacao;

public sealed class ResultadoValidacaoEstruturalBncc
{
    public string Arquivo { get; }

    public IReadOnlyList<ErroValidacaoEstruturalBncc> Erros { get; }

    public bool Valido => Erros.Count == 0;

    public ResultadoValidacaoEstruturalBncc(
        string arquivo,
        IReadOnlyList<ErroValidacaoEstruturalBncc> erros)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(arquivo);
        ArgumentNullException.ThrowIfNull(erros);

        Arquivo = arquivo;
        Erros = erros;
    }
}