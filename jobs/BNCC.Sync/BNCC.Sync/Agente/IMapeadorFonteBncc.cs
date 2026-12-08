using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public interface IMapeadorFonteBncc
{
    void Mapear(Root resultado, int paginaPdf);
}