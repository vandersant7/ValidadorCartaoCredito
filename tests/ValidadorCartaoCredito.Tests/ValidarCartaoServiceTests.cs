// Vetores de teste: números públicos de teste/documentação de gateways
// (ex.: 4111..., 378282246310005) e vetores sintéticos construídos a partir
// de BIN público da bandeira + zeros + dígito verificador de Luhn calculado.
// Nenhum número real é usado nesta suíte.

using ValidadorCartaoCredito.Core.Models;
using ValidadorCartaoCredito.Core.Services;

namespace ValidadorCartaoCredito.Tests;

public class ValidarCartaoServiceTests
{
    private readonly ValidarCartaoService _service = new();

    [Theory]
    [InlineData("4111111111111111", "Visa")]
    [InlineData("4222222222222", "Visa")]               // 13 dígitos
    [InlineData("4000000000000000006", "Visa")]         // 19 dígitos
    [InlineData("4026000000000002", "Visa Electron")]
    [InlineData("4175000000000001", "Visa Electron")]
    [InlineData("5555555555554444", "Mastercard")]
    [InlineData("2223000048400011", "Mastercard")]      // faixa 2-series
    [InlineData("378282246310005", "American Express")] // 15 dígitos
    [InlineData("30569309025904", "Diners Club")]       // 14 dígitos
    [InlineData("6011111111111117", "Discover")]
    [InlineData("6500000000000002", "Discover")]
    [InlineData("3530111333300000", "JCB")]
    [InlineData("6200000000000005", "UnionPay")]
    [InlineData("6200000000000000000", "UnionPay")]     // 19 dígitos
    [InlineData("6759649826438453", "Maestro")]
    [InlineData("4011780000000006", "Elo")]
    [InlineData("6362970000000003", "Elo")]
    [InlineData("5067000000000009", "Elo")]
    [InlineData("6062820000000003", "Hipercard")]
    [InlineData("3841000000000007", "Hipercard")]
    [InlineData("6370950000000005", "Hiper")]
    [InlineData("5000000000000009", "Aura")]
    public void Bandeira_conhecida_com_luhn_valido_eh_valida(string numero, string bandeiraEsperada)
    {
        var resultado = _service.Validar(numero);

        Assert.True(resultado.Valido);
        Assert.True(resultado.ValidoLuhn);
        Assert.Equal(bandeiraEsperada, resultado.Bandeira);
        Assert.Equal(MotivosValidacao.Valido, resultado.Motivo);
        Assert.Equal(numero[^4..], resultado.UltimosDigitos);
    }

    [Theory]
    // Precedência: regra específica vence a genérica que também casaria.
    [InlineData("4011780000000006", "Elo")]          // BIN Elo iniciado em 4, não Visa
    [InlineData("4026000000000002", "Visa Electron")] // não Visa
    [InlineData("6200000000000005", "UnionPay")]      // não Maestro (6)
    [InlineData("3841000000000007", "Hipercard")]     // não Diners Club (38)
    [InlineData("6362970000000003", "Elo")]           // não UnionPay (62)/Maestro (6)
    [InlineData("6062820000000003", "Hipercard")]     // não Maestro (6)
    [InlineData("5000000000000009", "Aura")]          // não Maestro (50)
    public void Precedencia_classifica_pela_regra_especifica(string numero, string bandeiraEsperada)
    {
        var resultado = _service.Validar(numero);

        Assert.Equal(bandeiraEsperada, resultado.Bandeira);
        Assert.True(resultado.Valido);
    }

    [Fact]
    public void Regressao_luhn_invalido_nunca_eh_valido()
    {
        // Bug original: Valido ignorava o Luhn e este Visa aparecia válido.
        var resultado = _service.Validar("4111111111111112");

        Assert.False(resultado.Valido);
        Assert.False(resultado.ValidoLuhn);
        Assert.Equal("Visa", resultado.Bandeira);
        Assert.Equal(MotivosValidacao.LuhnInvalido, resultado.Motivo);
    }

    [Theory]
    [InlineData("4111 1111 1111 1111")]
    [InlineData("4111-1111-1111-1111")]
    [InlineData("4111 1111-1111 1111")]
    [InlineData(" 4111111111111111 ")]
    public void Separadores_espaco_e_hifen_sao_aceitos(string numero)
    {
        var resultado = _service.Validar(numero);

        Assert.True(resultado.Valido);
        Assert.Equal("Visa", resultado.Bandeira);
        Assert.Equal("1111", resultado.UltimosDigitos);
    }

    [Fact]
    public void Bandeira_desconhecida_com_luhn_valido_nao_eh_valida()
    {
        var resultado = _service.Validar("9000000000000001");

        Assert.False(resultado.Valido);
        Assert.True(resultado.ValidoLuhn);
        Assert.Null(resultado.Bandeira);
        Assert.Equal(MotivosValidacao.BandeiraDesconhecida, resultado.Motivo);
        Assert.Equal("0001", resultado.UltimosDigitos);
    }

    [Theory]
    // Emissor não é bandeira: BIN antes rotulado "Nubank" é Mastercard;
    // a antiga regra "Teste" (9999) não existe mais.
    [InlineData("5155900000000003", "Mastercard")]
    [InlineData("9999000000000004", null)]
    public void Regras_removidas_nao_classificam_mais(string numero, string? bandeiraEsperada)
    {
        var resultado = _service.Validar(numero);

        Assert.Equal(bandeiraEsperada, resultado.Bandeira);
    }
}
