using Infrastructure.Json.Models;

namespace Application.Validacao;

public interface IValidadorBncc
{
    ResultadoValidacaoBncc Validar(
        Root documento,
        IReadOnlyDictionary<string, ReferenciaHabilidade>? referencia = null,
        IReadOnlyCollection<string>? codigosEsperadosNoLote = null);
}