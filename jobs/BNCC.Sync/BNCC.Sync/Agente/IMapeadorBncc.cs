using System.Text.Json.Nodes;
using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public interface IMapeadorBncc
{
    JsonObject Mapear(Root origem);
}