namespace ValidadorCartaoCredito.Frontend.Models;

/// <summary>
/// Resultado da validação pronto para exibição. Nunca carrega o número
/// completo: apenas a bandeira, o estado do Luhn e os últimos 4 dígitos.
/// </summary>
public class AlertViewModel
{
    /// <summary>Estado visual: valido, invalido, formato, limite ou comunicacao.</summary>
    public string Estado { get; set; } = "invalido";

    public string Titulo { get; set; } = string.Empty;
    public string Mensagem { get; set; } = string.Empty;

    /// <summary>Bandeira identificada, ou null quando desconhecida/não aplicável.</summary>
    public string? Bandeira { get; set; }

    /// <summary>"Aprovado", "Reprovado" ou null quando não foi calculado.</summary>
    public string? Luhn { get; set; }

    /// <summary>Número mascarado (•••• •••• •••• 1111), ou null sem últimos dígitos.</summary>
    public string? Mascarado { get; set; }
}
