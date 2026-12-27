// Vetores de teste: números públicos de teste/documentação de gateways
// (ex.: 4111..., 378282246310005) e vetores sintéticos construídos a partir
// de BIN público da bandeira + zeros + dígito verificador de Luhn calculado.
// Nenhum número real é usado nesta suíte.

using ValidadorCartaoCredito.Core.Models;
using ValidadorCartaoCredito.Core.Services;

namespace ValidadorCartaoCredito.Tests;

public class EntradasInvalidasTests
{
    private readonly ValidarCartaoService _service = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("4111a11111111111")]        // letra não é removida em silêncio
    [InlineData("4111.1111.1111.1111")]     // ponto não é separador aceito
    [InlineData("4111/1111/1111/1111")]
    [InlineData("-4111111111111111")]       // separador no início
    [InlineData("4111111111111111-")]       // separador no fim
    [InlineData("4111--111111111111")]      // separador duplicado
    [InlineData("411111111111")]            // 12 dígitos
    [InlineData("41111111111111111111")]    // 20 dígitos
    [InlineData("4111 1111")]               // curto demais com separador
    public void Formato_invalido_eh_rejeitado_com_motivo(string? numero)
    {
        var resultado = _service.Validar(numero);

        Assert.False(resultado.Valido);
        Assert.False(resultado.ValidoLuhn);
        Assert.Null(resultado.Bandeira);
        Assert.Null(resultado.UltimosDigitos);
        Assert.Equal(MotivosValidacao.FormatoInvalido, resultado.Motivo);
    }

    [Fact]
    public void Entrada_gigante_eh_rejeitada_antes_das_regras()
    {
        var resultado = _service.Validar(new string('4', 10_000));

        Assert.False(resultado.Valido);
        Assert.Equal(MotivosValidacao.FormatoInvalido, resultado.Motivo);
    }
}
