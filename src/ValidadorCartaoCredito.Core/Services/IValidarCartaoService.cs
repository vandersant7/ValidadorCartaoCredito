using ValidadorCartaoCredito.Core.Models;

namespace ValidadorCartaoCredito.Core.Services;

public interface IValidarCartaoService
{
    CartaoResponse Validar(string? numeroCartao);
}
