using System.Security.Cryptography;
using UglyToad.PdfPig;

namespace BNCC.Sync.Fonte;

public sealed class FonteBnccService
{
    private readonly HttpClient _httpClient;

    public FonteBnccService(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async Task<PreparacaoFonteBncc> PrepararAtualizacaoAsync(
        string url,
        string caminhoDestino,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(caminhoDestino);

        var diretorio = Path.GetDirectoryName(
            Path.GetFullPath(caminhoDestino))!;

        Directory.CreateDirectory(diretorio);

        var caminhoTemporario = Path.Combine(
            diretorio,
            $"{Path.GetFileName(caminhoDestino)}.{Guid.NewGuid():N}.download");

        try
        {
            await BaixarAsync(
                url,
                caminhoTemporario,
                cancellationToken);

            var totalPaginas = ValidarPdf(caminhoTemporario);

            var novoHash = await CalcularSha256Async(
                caminhoTemporario,
                cancellationToken);

            if (File.Exists(caminhoDestino))
            {
                var hashAtual = await CalcularSha256Async(
                    caminhoDestino,
                    cancellationToken);

                if (string.Equals(
                    hashAtual,
                    novoHash,
                    StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(caminhoTemporario);

                    return new PreparacaoFonteBncc(
                        false,
                        totalPaginas,
                        null);
                }
            }

            return new PreparacaoFonteBncc(
                true,
                totalPaginas,
                caminhoTemporario);
        }
        catch
        {
            DescartarTemporario(caminhoTemporario);
            throw;
        }
    }

    public void ConfirmarAtualizacao(
        PreparacaoFonteBncc preparacao,
        string caminhoDestino)
    {
        ArgumentNullException.ThrowIfNull(preparacao);

        if (!preparacao.HouveAlteracao ||
            string.IsNullOrWhiteSpace(preparacao.CaminhoTemporario))
        {
            throw new InvalidOperationException(
                "Não existe uma atualização preparada para confirmar.");
        }

        if (!File.Exists(preparacao.CaminhoTemporario))
        {
            throw new FileNotFoundException(
                "O arquivo temporário da fonte não foi encontrado.",
                preparacao.CaminhoTemporario);
        }

        File.Move(
            preparacao.CaminhoTemporario,
            caminhoDestino,
            overwrite: true);
    }

    public void DescartarPreparacao(PreparacaoFonteBncc preparacao)
    {
        if (preparacao.CaminhoTemporario is not null)
            DescartarTemporario(preparacao.CaminhoTemporario);
    }

    private async Task BaixarAsync(
        string url,
        string destino,
        CancellationToken cancellationToken)
    {
        using var resposta = await _httpClient.GetAsync(
            url,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        resposta.EnsureSuccessStatusCode();

        await using var origem = await resposta.Content.ReadAsStreamAsync(
            cancellationToken);

        await using var arquivo = new FileStream(
            destino,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            options: FileOptions.Asynchronous |
                     FileOptions.SequentialScan);

        await origem.CopyToAsync(arquivo, cancellationToken);
    }

    private static int ValidarPdf(string caminho)
    {
        using var pdf = PdfDocument.Open(caminho);

        if (pdf.NumberOfPages <= 0)
        {
            throw new InvalidDataException(
                "O PDF baixado não contém páginas.");
        }

        return pdf.NumberOfPages;
    }

    private static async Task<string> CalcularSha256Async(
        string caminho,
        CancellationToken cancellationToken)
    {
        await using var arquivo = File.OpenRead(caminho);

        var hash = await SHA256.HashDataAsync(
            arquivo,
            cancellationToken);

        return Convert.ToHexString(hash);
    }

    private static void DescartarTemporario(string caminho)
    {
        if (File.Exists(caminho))
            File.Delete(caminho);
    }
}