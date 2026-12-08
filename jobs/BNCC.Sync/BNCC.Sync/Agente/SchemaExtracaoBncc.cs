using System.Text.Json.Nodes;

namespace BNCC.Sync.Agente;

public static class SchemaExtracaoBncc
{
    public static JsonObject Criar()
    {
        var schema = SchemaBncc.Criar();

        var propriedades = schema["properties"]!.AsObject();
        propriedades.Remove("source");

        var obrigatorias = schema["required"]!.AsArray();

        for (var i = obrigatorias.Count - 1; i >= 0; i--)
        {
            if (obrigatorias[i]?.GetValue<string>() == "source")
            {
                obrigatorias.RemoveAt(i);
            }
        }

        return schema;
    }
}