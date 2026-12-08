
using System.Text.Json.Nodes;
using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public sealed class MapeadorBncc : IMapeadorBncc
{
    public JsonObject Mapear(Root origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        var resultado = new JsonObject
        {
            ["source"] = MapearSource(origem.Source),
            ["curriculum"] = MapearCurriculum(origem.Curriculum)
        };

        return resultado;
    }

    private static JsonObject MapearSource(Source? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["name"] = origem.Name,
            ["document"] = origem.Document,
            ["version"] = origem.Version,
            ["file"] = origem.File
        };
    }

    private static JsonArray MapearCurriculum(
        IEnumerable<Curriculum> curriculos)
    {
        var resultado = new JsonArray();

        foreach (var curriculum in curriculos)
        {
            resultado.Add(new JsonObject
            {
                ["etapa"] = MapearEtapa(curriculum.Etapa),
                ["areaConhecimento"] =
                    MapearAreaConhecimento(curriculum.AreaConhecimento),
                ["componenteCurricular"] =
                    MapearComponenteCurricular(curriculum.ComponenteCurricular),
                ["organizacao"] =
                    MapearOrganizacao(curriculum.Organizacao),
                ["estrutura"] =
                    MapearEstrutura(curriculum.Estrutura)
            });
        }

        return resultado;
    }

    private static JsonObject MapearEtapa(Etapa? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["nome"] = origem.Nome
        };
    }

    private static JsonObject MapearAreaConhecimento(
        AreaConhecimento? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["nome"] = origem.Nome
        };
    }

    private static JsonObject MapearComponenteCurricular(
        ComponenteCurricular? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["nome"] = origem.Nome
        };
    }

    private static JsonObject MapearOrganizacao(Organizacao? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["tipo"] = origem.Tipo,
            ["nome"] = origem.Nome
        };
    }

    private static JsonArray MapearEstrutura(
        IEnumerable<Estrutura> estruturas)
    {
        var resultado = new JsonArray();

        foreach (var estrutura in estruturas)
        {
            resultado.Add(new JsonObject
            {
                ["tipo"] = estrutura.Tipo,
                ["nome"] = estrutura.Nome,
                ["contexto"] = MapearContexto(estrutura.Contexto),
                ["objetosConhecimento"] =
                    MapearObjetosConhecimento(estrutura.ObjetosConhecimento)
            });
        }

        return resultado;
    }

    private static JsonNode? MapearContexto(Contexto? origem)
    {
        if (origem is null)
            return null;

        return new JsonObject
        {
            ["tipo"] = origem.Tipo,
            ["nome"] = origem.Nome
        };
    }

    private static JsonArray MapearObjetosConhecimento(
        IEnumerable<ObjetosConhecimento> objetos)
    {
        var resultado = new JsonArray();

        foreach (var objeto in objetos)
        {
            resultado.Add(new JsonObject
            {
                ["nome"] = objeto.Nome,
                ["habilidades"] = MapearHabilidades(objeto.Habilidades)
            });
        }

        return resultado;
    }

    private static JsonArray MapearHabilidades(
        IEnumerable<Habilidade> habilidades)
    {
        var resultado = new JsonArray();

        foreach (var habilidade in habilidades)
        {
            resultado.Add(new JsonObject
            {
                ["codigo"] = habilidade.Codigo,
                ["descricao"] = habilidade.Descricao,
                ["anos"] = MapearAnos(habilidade.Anos),
                ["fonte"] = MapearFonte(habilidade.Fonte)
            });
        }

        return resultado;
    }

    private static JsonArray MapearAnos(IEnumerable<int> anos)
    {
        var resultado = new JsonArray();

        foreach (var ano in anos)
            resultado.Add(JsonValue.Create(ano));

        return resultado;
    }

    private static JsonObject MapearFonte(Infrastructure.Json.Models.Fonte? origem)
    {
        ArgumentNullException.ThrowIfNull(origem);

        return new JsonObject
        {
            ["pagina"] = origem.Pagina
        };
    }
}
