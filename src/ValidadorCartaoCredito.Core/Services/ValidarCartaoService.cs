using System.Text.RegularExpressions;
using ValidadorCartaoCredito.Core.Models;
using ValidadorCartaoCredito.Core.Validators.RegrasCartao;

namespace ValidadorCartaoCredito.Core.Services;

public partial class ValidarCartaoService : IValidarCartaoService
{
    private const int MinimoDigitos = 13;
    private const int MaximoDigitos = 19;

    // Teto da entrada bruta (19 dígitos + separadores) aplicado antes de
    // qualquer regex, para entrada gigante não chegar às regras.
    private const int MaximoCaracteres = 32;

    public CartaoResponse Validar(string? numeroCartao)
    {
        if (!TentarNormalizar(numeroCartao, out var numero))
        {
            return new CartaoResponse
            {
                Bandeira = null,
                Valido = false,
                ValidoLuhn = false,
                UltimosDigitos = null,
                Motivo = MotivosValidacao.FormatoInvalido,
                Mensagem = "Formato inválido: informe de 13 a 19 dígitos, com espaços ou hífens como separadores.",
            };
        }

        var bandeira = InferirBandeira(numero);
        var validoLuhn = ValidarLuhn(numero);
        var valido = bandeira is not null && validoLuhn;

        var (motivo, mensagem) = (bandeira, validoLuhn) switch
        {
            (not null, true) => (MotivosValidacao.Valido, $"Cartão {bandeira} válido."),
            (not null, false) => (MotivosValidacao.LuhnInvalido, "Dígito verificador inválido (falha na validação de Luhn)."),
            _ => (MotivosValidacao.BandeiraDesconhecida, "Bandeira do cartão não identificada."),
        };

        return new CartaoResponse
        {
            Bandeira = bandeira,
            Valido = valido,
            ValidoLuhn = validoLuhn,
            UltimosDigitos = numero[^4..],
            Motivo = motivo,
            Mensagem = mensagem,
        };
    }

    /// <summary>
    /// Aceita apenas dígitos com espaços ou hífens entre grupos. Qualquer
    /// outro caractere (letra, ponto etc.) é rejeitado, nunca removido em
    /// silêncio.
    /// </summary>
    private static bool TentarNormalizar(string? entrada, out string numero)
    {
        numero = string.Empty;

        if (string.IsNullOrWhiteSpace(entrada) || entrada.Length > MaximoCaracteres)
            return false;

        var texto = entrada.Trim();
        if (!FormatoAceito().IsMatch(texto))
            return false;

        numero = texto.Replace(" ", string.Empty).Replace("-", string.Empty);
        return numero.Length is >= MinimoDigitos and <= MaximoDigitos;
    }

    private static string? InferirBandeira(string numero)
    {
        foreach (var regra in RegrasDeCartoesRegex.Lista)
        {
            if (regra.Padrao.IsMatch(numero))
                return regra.Nome;
        }

        return null;
    }

    private static bool ValidarLuhn(string numero)
    {
        var soma = 0;
        var dobrar = false;

        for (var i = numero.Length - 1; i >= 0; i--)
        {
            var digito = numero[i] - '0';
            if (dobrar)
            {
                digito *= 2;
                if (digito > 9)
                    digito -= 9;
            }

            soma += digito;
            dobrar = !dobrar;
        }

        return soma % 10 == 0;
    }

    [GeneratedRegex(@"^\d+(?:[ -]\d+)*$", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex FormatoAceito();
}
