namespace BNCC.Sync.Validacao;

public sealed record ErroValidacaoEstruturalBncc(
    string Localizacao,
    string Regra,
    string Mensagem);