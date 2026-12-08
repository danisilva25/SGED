
using System.Text.RegularExpressions;
using Application.Mapeadores.CatalogoComponentesCurriculares;
using Infrastructure.Json.Models;

namespace Application.Validacao;

public sealed class ValidadorBncc(
    CatalogoComponentesCurriculares catalogoSiglas) : IValidadorBncc
{
    public ResultadoValidacaoBncc Validar(
        Root documento,
        IReadOnlyDictionary<string, ReferenciaHabilidade>? referencia = null,
        IReadOnlyCollection<string>? codigosEsperadosNoLote = null)
    {
        ArgumentNullException.ThrowIfNull(documento);

        var ocorrencias = new List<OcorrenciaValidacaoBncc>();

        var encontrados = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        var curriculos = documento.Curriculum ?? [];

        if (curriculos.Count == 0)
        {
            Adicionar(
                TipoOcorrenciaBncc.CurriculumVazio,
                "O documento não possui currículos.",
                null,
                "Root");
        }

        foreach (var curriculo in curriculos)
        {
            if (curriculo is null)
                continue;

            ValidarCurriculo(curriculo);

            var estruturas = curriculo.Estrutura ?? [];

            if (estruturas.Count == 0)
            {
                Adicionar(
                    TipoOcorrenciaBncc.EstruturaVazia,
                    "O currículo não possui estruturas.",
                    null,
                    ObterLocalizacao(curriculo));
                
                continue;
            }

            foreach (var estrutura in estruturas)
            {
                if (estrutura is null)
                    continue;

                var localizacaoEstrutura = ObterLocalizacao(
                    curriculo,
                    estrutura);

                if (string.IsNullOrWhiteSpace(estrutura.Nome))
                {
                    Adicionar(
                        TipoOcorrenciaBncc.NomeEstruturaVazio,
                        "Estrutura sem nome.",
                        null,
                        localizacaoEstrutura);
                }

                var objetos = estrutura.ObjetosConhecimento ?? [];

                if (objetos.Count == 0)
                {
                    Adicionar(
                        TipoOcorrenciaBncc.ObjetosConhecimentoVazios,
                        "Estrutura sem objetos de conhecimento.",
                        null,
                        localizacaoEstrutura);

                    continue;
                }

                foreach (var objeto in objetos)
                {
                    if (objeto is null)
                        continue;

                    var localizacao = ObterLocalizacao(
                        curriculo,
                        estrutura,
                        objeto);

                    if (string.IsNullOrWhiteSpace(objeto.Nome))
                    {
                        Adicionar(
                            TipoOcorrenciaBncc.NomeObjetoConhecimentoVazio,
                            "Objeto de conhecimento sem nome.",
                            null,
                            localizacao);
                    }

                    var habilidades = objeto.Habilidades ?? [];

                    if (habilidades.Count == 0)
                    {
                        Adicionar(
                            TipoOcorrenciaBncc.HabilidadesVazias,
                            "Objeto de conhecimento sem habilidades.",
                            null,
                            localizacao);

                        continue;
                    }

                    foreach (var habilidade in habilidades)
                    {
                        if (habilidade is null)
                            continue;

                        ValidarHabilidade(
                            habilidade,
                            localizacao,
                            encontrados,
                            referencia);
                    }
                }
            }
        }

        ValidarCodigosEsperados(
            codigosEsperadosNoLote,
            encontrados);

        return new ResultadoValidacaoBncc(ocorrencias);

        void ValidarCurriculo(Curriculum curriculo)
        {
            var localizacao = ObterLocalizacao(curriculo);

            if (string.IsNullOrWhiteSpace(curriculo.Etapa?.Nome))
            {
                Adicionar(
                    TipoOcorrenciaBncc.EtapaAusente,
                    "Etapa de ensino ausente ou sem nome.",
                    null,
                    localizacao);
            }

            if (string.IsNullOrWhiteSpace(curriculo.AreaConhecimento?.Nome))
            {
                Adicionar(
                    TipoOcorrenciaBncc.AreaConhecimentoAusente,
                    "Área de conhecimento ausente ou sem nome.",
                    null,
                    localizacao);
            }

            var componente = curriculo.ComponenteCurricular?.Nome;

            if (string.IsNullOrWhiteSpace(componente))
            {
                Adicionar(
                    TipoOcorrenciaBncc.ComponenteCurricularAusente,
                    "Componente curricular ausente ou sem nome.",
                    null,
                    localizacao);
            }
            else if (!catalogoSiglas.Possui(componente))
            {
                Adicionar(
                    TipoOcorrenciaBncc.ComponenteCurricularDesconhecido,
                    $"Componente curricular sem cadastro: {componente}.",
                    null,
                    localizacao);
            }
        }

        void ValidarHabilidade(
            Habilidade habilidade,
            string localizacao,
            IDictionary<string, string> codigosEncontrados,
            IReadOnlyDictionary<string, ReferenciaHabilidade>? fonteReferencia)
        {
            var codigo = habilidade.Codigo?.Trim();
            var descricao = habilidade.Descricao?.Trim();

            if (string.IsNullOrWhiteSpace(codigo))
            {
                Adicionar(
                    TipoOcorrenciaBncc.CodigoVazio,
                    "Habilidade sem código.",
                    null,
                    localizacao);
            }
            else
            {
                if (codigosEncontrados.TryGetValue(
                    codigo,
                    out var primeiraLocalizacao))
                {
                    Adicionar(
                        TipoOcorrenciaBncc.CodigoDuplicado,
                        $"Código repetido. Primeira ocorrência: {primeiraLocalizacao}.",
                        codigo,
                        localizacao);
                }
                else
                {
                    codigosEncontrados[codigo] = localizacao;
                }
            }

            if (string.IsNullOrWhiteSpace(descricao))
            {
                Adicionar(
                    TipoOcorrenciaBncc.DescricaoVazia,
                    "Habilidade sem descrição.",
                    codigo,
                    localizacao);
            }

            if (habilidade.Fonte is null)
            {
                Adicionar(
                    TipoOcorrenciaBncc.FonteAusente,
                    "Habilidade sem informação de fonte.",
                    codigo,
                    localizacao);
            }
            else if (habilidade.Fonte.Pagina <= 0)
            {
                Adicionar(
                    TipoOcorrenciaBncc.PaginaFonteInvalida,
                    "Número da página de origem inválido.",
                    codigo,
                    localizacao);
            }

            if (codigo is null || fonteReferencia is null)
                return;

            if (!fonteReferencia.TryGetValue(
                codigo,
                out var habilidadeOficial))
            {
                Adicionar(
                    TipoOcorrenciaBncc.CodigoDesconhecido,
                    "Código não encontrado na referência fornecida.",
                    codigo,
                    localizacao);

                return;
            }

            if (descricao is null ||
                Normalizar(descricao) != Normalizar(habilidadeOficial.Descricao))
            {
                Adicionar(
                    TipoOcorrenciaBncc.DescricaoDivergente,
                    "A descrição difere da referência fornecida.",
                    codigo,
                    localizacao);
            }
        }

        void ValidarCodigosEsperados(
            IReadOnlyCollection<string>? codigosEsperados,
            IDictionary<string, string> codigosEncontrados)
        {
            if (codigosEsperados is null)
                return;

            var esperados = codigosEsperados
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var codigoEsperado in esperados)
            {
                if (!codigosEncontrados.ContainsKey(codigoEsperado))
                {
                    Adicionar(
                        TipoOcorrenciaBncc.HabilidadeAusente,
                        "Habilidade esperada não encontrada no lote.",
                        codigoEsperado,
                        "Lote");
                }
            }
        }

        void Adicionar(
            TipoOcorrenciaBncc tipo,
            string mensagem,
            string? codigo,
            string localizacao)
        {
            ocorrencias.Add(new(
                tipo,
                mensagem,
                codigo,
                localizacao));
        }
    }

    private static string ObterLocalizacao(
        Curriculum curriculo,
        Estrutura? estrutura = null,
        ObjetosConhecimento? objeto = null)
    {
        return string.Join(
            " > ",
            new[]
            {
                curriculo.Etapa?.Nome,
                curriculo.ComponenteCurricular?.Nome,
                estrutura?.Nome,
                objeto?.Nome
            }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    private static string Normalizar(string texto)
    {
        return Regex.Replace(texto.Trim(), @"\s+", " ");
    }
}
