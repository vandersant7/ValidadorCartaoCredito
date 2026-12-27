namespace ValidadorCartaoCredito.Core.Validators.RegrasCartao;

/// <summary>
/// Regras de bandeira em ordem de precedência: a primeira que casa vence.
/// Regras específicas (BINs Elo iniciados em 4, Visa Electron, Hipercard
/// 3841, UnionPay 62, Discover 622) vêm antes das genéricas (Visa 4,
/// Maestro 6, Aura 50) para nenhuma regra ficar inalcançável.
/// As faixas de BIN são aproximações públicas e mudam com o tempo; esta
/// lista serve à validação de formato para estudo e demonstração.
/// Emissor não é bandeira (ex.: Nubank é Mastercard) e não entra na lista.
/// </summary>
public static class RegrasDeCartoesRegex
{
    public static readonly IReadOnlyList<RegraCartao> Lista =
    [
        // Bandeiras brasileiras e BINs específicos primeiro.
        new("Elo", @"^(40117[89]|431274|438935|451416|457393|45763[12]|504175|627780|636297|636368)\d{10}$|^(506[789])\d{12}$|^509\d{13}$"),
        new("Visa Electron", @"^(4026|4508|4844|4913|4917)\d{12}$|^417500\d{10}$"),
        new("Hipercard", @"^606282(\d{10}|\d{13})$|^3841[046]\d{11}$"),
        new("Hiper", @"^(637095|637568|637599|637609|637612)(\d{10}|\d{13})$"),

        // Discover antes de UnionPay (faixa 622126-622925) e de Maestro (6).
        new("Discover", @"^(6011\d{12}|65\d{14}|64[4-9]\d{13}|622(12[6-9]|1[3-9]\d|[2-8]\d{2}|9[0-1]\d|92[0-5])\d{10})$"),
        new("UnionPay", @"^62\d{14,17}$"),

        new("American Express", @"^3[47]\d{13}$"),
        new("Diners Club", @"^3(0[0-5]|[68]\d)\d{11}$"),
        new("JCB", @"^35(2[89]|[3-8]\d)\d{12}$"),
        new("Mastercard", @"^(5[1-5]\d{14}|(222[1-9]|22[3-9]\d|2[3-6]\d{2}|27[01]\d|2720)\d{12})$"),
        new("Visa", @"^4\d{12}(\d{3})?(\d{3})?$"),

        // Aura (50) antes de Maestro, cuja faixa genérica também cobre 50.
        new("Aura", @"^50\d{14,17}$"),
        new("Maestro", @"^(5[06789]\d{14,17}|6\d{15,18})$"),
    ];
}
