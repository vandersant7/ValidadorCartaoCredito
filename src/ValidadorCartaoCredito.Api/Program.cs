using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Scalar.AspNetCore;
using ValidadorCartaoCredito.Core.Models;
using ValidadorCartaoCredito.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Limite de corpo pequeno: o payload válido tem poucas dezenas de bytes.
// O teto também é conferido manualmente no endpoint, para valer em
// qualquer servidor (inclusive o de testes).
const int limiteCorpoBytes = 4096;
builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = limiteCorpoBytes);

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Validador de Cartão de Crédito";
        document.Info.Version = "v1";
        document.Info.Description =
            "Validação de formato de número de cartão: bandeira identificada pelo BIN " +
            "e dígito verificador pelo algoritmo de Luhn. Não processa pagamentos e não " +
            "confirma que um cartão existe. O número enviado nunca é persistido, " +
            "registrado em log ou devolvido na resposta (apenas os últimos 4 dígitos). " +
            "Use somente números públicos de teste.";
        return Task.CompletedTask;
    });
});

// Rate limiting de janela fixa por IP no endpoint de validação.
// Limite padrão: 60 requisições por minuto por IP (configurável em
// "RateLimiting:PermitLimit"); excedido, responde 429.
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("validar-cartao", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            // Lê da configuração final da aplicação (appsettings, ambiente
            // e sobrescritas), não só da configuração inicial do builder.
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = httpContext.RequestServices
                    .GetRequiredService<IConfiguration>()
                    .GetValue("RateLimiting:PermitLimit", 60),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString();
        }

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Muitas requisições",
            Detail = "Limite de validações por minuto excedido. Aguarde e tente novamente."
        }, cancellationToken);
    };
});

builder.Services.AddScoped<IValidarCartaoService, ValidarCartaoService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Validador de Cartão de Crédito";
    });
}
else if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseRateLimiter();

app.MapGet("/", () => Results.Ok(new
{
    servico = "Validador de Cartão de Crédito",
    documentacao = app.Environment.IsDevelopment() ? "/scalar" : null,
    saude = "/health"
}))
    .WithName("Raiz")
    .WithSummary("Identifica o serviço.")
    .ExcludeFromDescription();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health")
    .WithTags("Operação")
    .WithSummary("Verifica se a API está no ar.")
    .Produces(StatusCodes.Status200OK);

app.MapPost("/api/validar-cartao", async (
        HttpRequest request,
        IValidarCartaoService service,
        CancellationToken cancellationToken) =>
    {
        // Corpo ausente, malformado ou grande demais é formato inválido:
        // 400 ProblemDetails, sem ecoar o que foi enviado.
        if (request.ContentLength is > limiteCorpoBytes)
        {
            return ProblemaFormatoInvalido(
                StatusCodes.Status413PayloadTooLarge,
                "Corpo da requisição grande demais.");
        }

        string? numeroCartao;
        try
        {
            using var leitor = new StreamReader(request.Body);
            var corpo = await leitor.ReadToEndAsync(cancellationToken);
            if (corpo.Length > limiteCorpoBytes || string.IsNullOrWhiteSpace(corpo))
            {
                return ProblemaFormatoInvalido(
                    corpo.Length > limiteCorpoBytes
                        ? StatusCodes.Status413PayloadTooLarge
                        : StatusCodes.Status400BadRequest,
                    corpo.Length > limiteCorpoBytes
                        ? "Corpo da requisição grande demais."
                        : "Envie um JSON com o campo numeroCartao.");
            }

            using var documento = JsonDocument.Parse(corpo);
            if (documento.RootElement.ValueKind != JsonValueKind.Object ||
                !documento.RootElement.TryGetProperty("numeroCartao", out var campo) ||
                campo.ValueKind != JsonValueKind.String)
            {
                return ProblemaFormatoInvalido(
                    StatusCodes.Status400BadRequest,
                    "Envie um JSON com o campo numeroCartao como texto.");
            }

            numeroCartao = campo.GetString();
        }
        catch (JsonException)
        {
            return ProblemaFormatoInvalido(
                StatusCodes.Status400BadRequest,
                "O corpo da requisição não é um JSON válido.");
        }

        var resultado = service.Validar(numeroCartao);

        // Formato inválido é erro do cliente (400). Número bem-formado
        // responde 200 mesmo quando reprovado no Luhn ou sem bandeira:
        // validação que reprova não é erro HTTP.
        return resultado.Motivo == MotivosValidacao.FormatoInvalido
            ? ProblemaFormatoInvalido(StatusCodes.Status400BadRequest, resultado.Mensagem)
            : Results.Ok(resultado);
    })
    .WithName("ValidarCartao")
    .WithTags("Validação de Cartão")
    .WithSummary("Valida o formato de um número de cartão de crédito.")
    .WithDescription(
        "Recebe `{ \"numeroCartao\": \"4111 1111 1111 1111\" }` (espaços e hífens aceitos) " +
        "e devolve bandeira, resultado do Luhn, últimos 4 dígitos e o código `motivo`: " +
        "`valido`, `luhn-invalido`, `bandeira-desconhecida` ou `formato-invalido`. " +
        "Formato inválido responde 400 ProblemDetails; número bem-formado responde 200 " +
        "mesmo reprovado. Limite de 60 validações por minuto por IP (429 ao exceder) " +
        "e corpo de no máximo 4 KB. O número nunca é persistido, logado ou ecoado.")
    .Accepts<CartaoRequest>("application/json")
    .Produces<CartaoResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
    .ProducesProblem(StatusCodes.Status429TooManyRequests)
    .RequireRateLimiting("validar-cartao");

app.Run();

static IResult ProblemaFormatoInvalido(int status, string detalhe) =>
    Results.Problem(
        title: status == StatusCodes.Status413PayloadTooLarge
            ? "Corpo da requisição grande demais"
            : "Formato de cartão inválido",
        detail: detalhe,
        statusCode: status,
        extensions: new Dictionary<string, object?>
        {
            ["motivo"] = MotivosValidacao.FormatoInvalido
        });

// Expõe o Program para os testes de integração (WebApplicationFactory).
public partial class Program;
