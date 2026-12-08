using Infrastructure.Json.Models;

namespace BNCC.Sync.Agente;

public sealed class MapeadorFonteBncc : IMapeadorFonteBncc
{
    private const int DeslocamentoPagina = 2;

    public void Mapear(Root resultado, int paginaPdf)
    {
        ArgumentNullException.ThrowIfNull(resultado);

        var paginaImpressa = ObterPaginaImpressa(paginaPdf);

        foreach (var habilidade in ObterHabilidades(resultado))
        {
            habilidade.Fonte ??= new Infrastructure.Json.Models.Fonte();
            habilidade.Fonte.Pagina = paginaImpressa;
            
            Console.WriteLine(
                $"{habilidade.Codigo} | Página: {habilidade.Fonte.Pagina}");
        }
    }

    private static int ObterPaginaImpressa(int paginaPdf)
        => paginaPdf - DeslocamentoPagina;

    private static IEnumerable<Habilidade> ObterHabilidades(Root resultado)
        => resultado.Curriculum
            .Where(c => c.Estrutura is not null)
            .SelectMany(c => c.Estrutura)
            .Where(e => e.ObjetosConhecimento is not null)
            .SelectMany(e => e.ObjetosConhecimento)
            .Where(o => o.Habilidades is not null)
            .SelectMany(o => o.Habilidades);
    
}