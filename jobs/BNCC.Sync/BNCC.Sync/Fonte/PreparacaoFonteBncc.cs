namespace BNCC.Sync.Fonte;

public record PreparacaoFonteBncc(
    bool HouveAlteracao,
    int TotalPaginas,
    string? CaminhoTemporario);