namespace ValidadorCartaoCredito.Core.Models;

/// <summary>
/// Resultado da validação de formato de um número de cartão.
/// O número completo nunca é devolvido: apenas os últimos 4 dígitos.
/// </summary>
public class CartaoResponse
{
    /// <summary>Bandeira identificada pelo BIN, ou null se desconhecida.</summary>
    public string? Bandeira { get; set; }

    /// <summary>True somente com bandeira identificada E dígito verificador (Luhn) válido.</summary>
    public bool Valido { get; set; }

    public bool ValidoLuhn { get; set; }

    /// <summary>Últimos 4 dígitos para exibição mascarada; null em formato inválido.</summary>
    public string? UltimosDigitos { get; set; }

    public string Mensagem { get; set; } = string.Empty;

    /// <summary>Código estável do resultado; ver <see cref="MotivosValidacao"/>.</summary>
    public string Motivo { get; set; } = MotivosValidacao.FormatoInvalido;
}

/// <summary>Códigos estáveis de <see cref="CartaoResponse.Motivo"/>.</summary>
public static class MotivosValidacao
{
    public const string Valido = "valido";
    public const string LuhnInvalido = "luhn-invalido";
    public const string BandeiraDesconhecida = "bandeira-desconhecida";
    public const string FormatoInvalido = "formato-invalido";
}
