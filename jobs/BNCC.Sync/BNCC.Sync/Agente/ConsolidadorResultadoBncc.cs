
using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public sealed class ConsolidadorResultadoBncc : IConsolidadorResultadoBncc
{
    public Root Consolidar(Root principal, Root complementar)
    {
        ArgumentNullException.ThrowIfNull(principal);
        ArgumentNullException.ThrowIfNull(complementar);

        principal.Source ??= complementar.Source;

        foreach (var curriculoComplementar in complementar.Curriculum)
        {
            var curriculo = principal.Curriculum.FirstOrDefault(
                item => MesmoCurriculo(item, curriculoComplementar));

            if (curriculo is null)
            {
                principal.Curriculum.Add(curriculoComplementar);
                continue;
            }

            ConsolidarEstruturas(curriculo, curriculoComplementar);
        }

        return principal;
    }

    private static void ConsolidarEstruturas(
        Curriculum principal,
        Curriculum complementar)
    {
        foreach (var estruturaComplementar in complementar.Estrutura)
        {
            var estrutura = principal.Estrutura.FirstOrDefault(
                item => MesmoTexto(item.Tipo, estruturaComplementar.Tipo) &&
                        MesmoTexto(item.Nome, estruturaComplementar.Nome));

            if (estrutura is null)
            {
                principal.Estrutura.Add(estruturaComplementar);
                continue;
            }

            ConsolidarObjetos(estrutura, estruturaComplementar);
        }
    }

    private static void ConsolidarObjetos(
        Estrutura principal,
        Estrutura complementar)
    {
        foreach (var objetoComplementar in complementar.ObjetosConhecimento)
        {
            var objeto = principal.ObjetosConhecimento.FirstOrDefault(
                item => MesmoTexto(item.Nome, objetoComplementar.Nome));

            if (objeto is null)
            {
                principal.ObjetosConhecimento.Add(objetoComplementar);
                continue;
            }

            ConsolidarHabilidades(objeto, objetoComplementar);
        }
    }

    private static void ConsolidarHabilidades(
        ObjetosConhecimento principal,
        ObjetosConhecimento complementar)
    {
        foreach (var habilidadeComplementar in complementar.Habilidades)
        {
            var habilidade = principal.Habilidades.FirstOrDefault(
                item => MesmoTexto(item.Codigo, habilidadeComplementar.Codigo));

            if (habilidade is null)
            {
                principal.Habilidades.Add(habilidadeComplementar);
                continue;
            }

            if (!MesmoTexto(habilidade.Descricao, habilidadeComplementar.Descricao))
            {
                throw new InvalidOperationException(
                    $"Descrições divergentes para a habilidade " +
                    $"{habilidadeComplementar.Codigo}.");
            }
        }
    }

    private static bool MesmoCurriculo(Curriculum a, Curriculum b)
    {
        return MesmoTexto(a.Etapa?.Nome, b.Etapa?.Nome) &&
               MesmoTexto(a.AreaConhecimento?.Nome, b.AreaConhecimento?.Nome) &&
               MesmoTexto(a.ComponenteCurricular?.Nome, b.ComponenteCurricular?.Nome) &&
               MesmoTexto(a.Organizacao?.Tipo, b.Organizacao?.Tipo) &&
               MesmoTexto(a.Organizacao?.Nome, b.Organizacao?.Nome);
    }

    private static bool MesmoTexto(string? a, string? b)
    {
        return string.Equals(
            a?.Trim(),
            b?.Trim(),
            StringComparison.OrdinalIgnoreCase);
    }
}
