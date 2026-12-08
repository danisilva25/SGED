using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public interface IConsolidadorResultadoBncc
{
    Root Consolidar(Root principal, Root complementar);
}