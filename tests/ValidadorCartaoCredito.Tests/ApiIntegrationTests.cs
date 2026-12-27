using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ValidadorCartaoCredito.Tests;

// Testes de integração da API. Só números públicos de teste ou vetores
// sintéticos de BIN público com dígito verificador calculado.
public class ApiIntegrationTests : IClassFixture<ApiIntegrationTests.ApiFactory>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(ApiFactory factory) => _client = factory.CreateClient();

    public class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseEnvironment("Testing");
    }

    private async Task<(HttpStatusCode Status, JsonDocument Corpo, string Texto)> PostarAsync(string corpo)
    {
        var resposta = await _client.PostAsync(
            "/api/validar-cartao",
            new StringContent(corpo, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);
        var texto = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (resposta.StatusCode, JsonDocument.Parse(texto), texto);
    }

    [Fact]
    public async Task Health_RetornaOk()
    {
        var resposta = await _client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("ok", corpo.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Validar_CartaoValido_Retorna200SemEcoarNumero()
    {
        var (status, corpo, texto) = await PostarAsync("""{"numeroCartao":"4111 1111 1111 1111"}""");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Visa", corpo.RootElement.GetProperty("bandeira").GetString());
        Assert.True(corpo.RootElement.GetProperty("valido").GetBoolean());
        Assert.True(corpo.RootElement.GetProperty("validoLuhn").GetBoolean());
        Assert.Equal("1111", corpo.RootElement.GetProperty("ultimosDigitos").GetString());
        Assert.Equal("valido", corpo.RootElement.GetProperty("motivo").GetString());
        Assert.DoesNotContain("4111111111111111", texto);
        Assert.DoesNotContain("4111 1111", texto);
    }

    [Fact]
    public async Task Validar_LuhnInvalido_Retorna200ComMotivo()
    {
        var (status, corpo, _) = await PostarAsync("""{"numeroCartao":"4111111111111112"}""");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(corpo.RootElement.GetProperty("valido").GetBoolean());
        Assert.False(corpo.RootElement.GetProperty("validoLuhn").GetBoolean());
        Assert.Equal("luhn-invalido", corpo.RootElement.GetProperty("motivo").GetString());
    }

    [Fact]
    public async Task Validar_BandeiraDesconhecida_Retorna200ComMotivo()
    {
        // Luhn válido, BIN fora de todas as regras mantidas.
        var (status, corpo, _) = await PostarAsync("""{"numeroCartao":"9000000000000001"}""");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Null, corpo.RootElement.GetProperty("bandeira").ValueKind);
        Assert.False(corpo.RootElement.GetProperty("valido").GetBoolean());
        Assert.Equal("bandeira-desconhecida", corpo.RootElement.GetProperty("motivo").GetString());
    }

    [Theory]
    [InlineData("""{"numeroCartao":"4111-abcd-1111"}""")] // letras
    [InlineData("""{"numeroCartao":"123"}""")]            // curto demais
    [InlineData("""{"numeroCartao":""}""")]               // vazio
    [InlineData("""{}""")]                                 // campo ausente
    [InlineData("""{"numeroCartao":4111111111111111}""")] // campo não é texto
    [InlineData("""{"numeroCartao":null}""")]             // campo nulo
    [InlineData("""["4111111111111111"]""")]              // corpo não é objeto
    [InlineData("""{numeroCartao:""")]                    // JSON malformado
    [InlineData("")]                                       // corpo vazio
    public async Task Validar_FormatoInvalido_Retorna400ProblemDetails(string corpoEnviado)
    {
        var (status, corpo, texto) = await PostarAsync(corpoEnviado);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(400, corpo.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("formato-invalido", corpo.RootElement.GetProperty("motivo").GetString());
        Assert.DoesNotContain("4111111111111111", texto);
    }

    [Fact]
    public async Task Validar_CorpoGrandeDemais_Retorna413()
    {
        var corpoGrande = $$"""{"numeroCartao":"{{new string('4', 5000)}}"}""";

        var (status, corpo, _) = await PostarAsync(corpoGrande);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
        Assert.Equal("formato-invalido", corpo.RootElement.GetProperty("motivo").GetString());
    }
}

public class ApiRateLimitTests
{
    private sealed class ApiFactoryLimiteBaixo : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:PermitLimit"] = "3"
                }));
        }
    }

    [Fact]
    public async Task Validar_AlemDoLimitePorIp_Retorna429()
    {
        using var factory = new ApiFactoryLimiteBaixo();
        var client = factory.CreateClient();
        const string corpo = """{"numeroCartao":"4111111111111111"}""";

        for (var i = 0; i < 3; i++)
        {
            var dentro = await client.PostAsync(
                "/api/validar-cartao",
                new StringContent(corpo, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, dentro.StatusCode);
        }

        var excedida = await client.PostAsync(
            "/api/validar-cartao",
            new StringContent(corpo, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TooManyRequests, excedida.StatusCode);
        var texto = await excedida.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("4111111111111111", texto);
    }
}

public class ApiDocumentacaoTests
{
    private sealed class ApiFactoryDevelopment : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseEnvironment("Development");
    }

    [Fact]
    public async Task OpenApi_DocumentaEndpointEMotivos()
    {
        using var factory = new ApiFactoryDevelopment();
        var client = factory.CreateClient();

        var resposta = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var texto = await resposta.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("/api/validar-cartao", texto);
        Assert.Contains("luhn-invalido", texto);
        Assert.Contains("formato-invalido", texto);
    }

    [Fact]
    public async Task Scalar_RespondeEmDevelopment()
    {
        using var factory = new ApiFactoryDevelopment();
        var client = factory.CreateClient();

        var resposta = await client.GetAsync("/scalar", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Contains("text/html", resposta.Content.Headers.ContentType?.MediaType);
    }
}
