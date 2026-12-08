using System.Text;
using System.Text.RegularExpressions;

namespace BNCC.Sync.Agente;

public static class DivisorHabilidadesBncc
{
    private static readonly Regex CodigoHabilidade = new(
        @"\((?:EI|EF|EM)\d{2}[A-Z]{2,3}\d{2,3}\)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static (string Parte1, string Parte2) Dividir(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new ArgumentException("O texto está vazio.");

        var correspondencias = CodigoHabilidade.Matches(texto);

        if (correspondencias.Count < 2)
        {
            throw new InvalidOperationException(
                $"Não existem habilidades suficientes para dividir. " +
                $"Habilidades identificadas: {correspondencias.Count}.");
        }
        
        var contexto = texto[..correspondencias[0].Index];

        var habilidades = new List<string>();

        for (int i = 0; i < correspondencias.Count; i++)
        {
            int inicio = correspondencias[i].Index;

            int fim = i + 1 < correspondencias.Count
                ? correspondencias[i + 1].Index
                : texto.Length;

            habilidades.Add(texto[inicio..fim]);
        }
        
        int melhorDivisao = 1;
        int menorDiferenca = int.MaxValue;

        int tamanhoTotal = habilidades.Sum(x => x.Length);
        int tamanhoAcumulado = 0;

        for (int i = 1; i < habilidades.Count; i++)
        {
            tamanhoAcumulado += habilidades[i - 1].Length;

            int diferenca = Math.Abs(
                tamanhoAcumulado - (tamanhoTotal - tamanhoAcumulado));

            if (diferenca < menorDiferenca)
            {
                menorDiferenca = diferenca;
                melhorDivisao = i;
            }
        }

        var parte1 = new StringBuilder(contexto);
        var parte2 = new StringBuilder(contexto);

        for (int i = 0; i < habilidades.Count; i++)
        {
            if (i < melhorDivisao)
                parte1.Append(habilidades[i]);
            else
                parte2.Append(habilidades[i]);
        }

        Console.WriteLine(
            $"Divisão realizada: {melhorDivisao} habilidades na parte 1 " +
            $"e {habilidades.Count - melhorDivisao} na parte 2.");

        return (
            parte1.ToString().Trim(),
            parte2.ToString().Trim()
        );
    }
    
    public static bool PodeDividir(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return false;

        return CodigoHabilidade.Matches(texto).Count >= 2;
    }
}