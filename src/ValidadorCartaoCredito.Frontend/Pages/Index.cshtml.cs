using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ValidadorCartaoCredito.Core.Models;
using ValidadorCartaoCredito.Frontend.Models;

namespace ValidadorCartaoCredito.Frontend.Pages;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(IHttpClientFactory httpClientFactory, ILogger<IndexModel> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    // Só POST: o número nunca trafega em query string (sem SupportsGet) e
    // é apagado antes de renderizar, para não voltar inteiro na página.
    [BindProperty]
    public string NumeroCartao { get; set; } = string.Empty;

    public AlertViewModel? Resultado { get; set; }

    public async Task OnPostAsync()
    {
        var numero = NumeroCartao?.Trim() ?? string.Empty;
        NumeroCartao = string.Empty;

        if (string.IsNullOrWhiteSpace(numero))
        {
            Resultado = new AlertViewModel
            {
                Estado = "formato",
                Titulo = "Digite o número do cartão",
                Mensagem = "Informe um número com 13 a 19 dígitos para validar o formato."
            };
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("ApiClient");
            var response = await client.PostAsJsonAsync(
                "/api/validar-cartao", new CartaoRequest { NumeroCartao = numero });

            Resultado = response.StatusCode switch
            {
                HttpStatusCode.OK => MontarResultado(
                    await response.Content.ReadFromJsonAsync<CartaoResponse>()),
                HttpStatusCode.BadRequest => new AlertViewModel
                {
                    Estado = "formato",
                    Titulo = "Formato inválido",
                    Mensagem = "Confira o número digitado: são aceitos apenas dígitos, " +
                               "espaços e hífens, de 13 a 19 dígitos."
                },
                HttpStatusCode.TooManyRequests => new AlertViewModel
                {
                    Estado = "limite",
                    Titulo = "Muitas tentativas",
                    Mensagem = "O limite de validações por minuto foi atingido. " +
                               "Aguarde um pouco e tente novamente."
                },
                _ => ErroComunicacao()
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Log sem o número digitado, sempre.
            _logger.LogWarning("Falha de comunicação com a API de validação ({Tipo}).",
                ex.GetType().Name);
            Resultado = ErroComunicacao();
        }
    }

    private static AlertViewModel ErroComunicacao() => new()
    {
        Estado = "comunicacao",
        Titulo = "Serviço indisponível",
        Mensagem = "Não foi possível falar com a API de validação agora. " +
                   "Confira se ela está no ar e tente novamente."
    };

    private static AlertViewModel MontarResultado(CartaoResponse? resposta)
    {
        if (resposta is null)
            return ErroComunicacao();

        var mascarado = string.IsNullOrEmpty(resposta.UltimosDigitos)
            ? null
            : $"•••• •••• •••• {resposta.UltimosDigitos}";
        var luhn = resposta.ValidoLuhn ? "Aprovado" : "Reprovado";

        return resposta.Motivo switch
        {
            MotivosValidacao.Valido => new AlertViewModel
            {
                Estado = "valido",
                Titulo = "Formato válido",
                Mensagem = "Bandeira identificada e dígito verificador (Luhn) aprovado. " +
                           "Isso valida o formato do número, não a existência do cartão.",
                Bandeira = resposta.Bandeira,
                Luhn = luhn,
                Mascarado = mascarado
            },
            MotivosValidacao.LuhnInvalido => new AlertViewModel
            {
                Estado = "invalido",
                Titulo = "Dígito verificador inválido",
                Mensagem = "A bandeira foi identificada, mas o número reprova no " +
                           "algoritmo de Luhn. Confira se algum dígito foi trocado.",
                Bandeira = resposta.Bandeira,
                Luhn = luhn,
                Mascarado = mascarado
            },
            MotivosValidacao.BandeiraDesconhecida => new AlertViewModel
            {
                Estado = "invalido",
                Titulo = "Bandeira não identificada",
                Mensagem = "O dígito verificador foi aprovado, mas o início do número " +
                           "não corresponde a nenhuma bandeira conhecida.",
                Bandeira = null,
                Luhn = luhn,
                Mascarado = mascarado
            },
            _ => new AlertViewModel
            {
                Estado = "formato",
                Titulo = "Formato inválido",
                Mensagem = "Confira o número digitado: são aceitos apenas dígitos, " +
                           "espaços e hífens, de 13 a 19 dígitos."
            }
        };
    }
}
