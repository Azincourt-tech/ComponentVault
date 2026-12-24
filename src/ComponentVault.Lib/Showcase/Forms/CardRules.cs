using System.Globalization;

namespace ComponentVault.Lib.Showcase.Forms;

public enum CardBrand
{
    Unknown,
    Visa,
    Mastercard,
    Amex,
    Elo,
    Hipercard,
}

// snippet:form.card.rules
/// <summary>Cartão: a bandeira sai dos primeiros números, e o último confere os outros (algoritmo de Luhn).</summary>
public static class CardRules
{
    private static readonly string[] Elo =
        ["4011", "431274", "438935", "451416", "457393", "4576", "504175", "5067", "509", "627780", "636297", "636368", "650", "6516", "6550"];

    /// <summary>Elo vem primeiro: parte dos números dela começa com 4 e 5, como Visa e Mastercard.</summary>
    public static CardBrand Brand(string? number)
    {
        var digits = FormRules.Digits(number);
        if (Elo.Any(digits.StartsWith)) return CardBrand.Elo;
        if (digits.StartsWith("606282")) return CardBrand.Hipercard;
        if (digits.StartsWith("34") || digits.StartsWith("37")) return CardBrand.Amex;
        if (digits.StartsWith('4')) return CardBrand.Visa;
        var prefix = digits.Length >= 4 ? int.Parse(digits[..4], CultureInfo.InvariantCulture) : 0;
        return prefix is >= 5100 and <= 5599 or >= 2221 and <= 2720 ? CardBrand.Mastercard : CardBrand.Unknown;
    }

    public static int Length(CardBrand brand) => brand == CardBrand.Amex ? 15 : 16;

    public static int CodeLength(CardBrand brand) => brand == CardBrand.Amex ? 4 : 3;

    public static string? Number(string text)
    {
        var digits = FormRules.Digits(text);
        var missing = Length(Brand(digits)) - digits.Length;
        if (missing > 0) return missing == 1 ? "Falta 1 número." : $"Faltam {missing} números.";
        return Luhn(digits) ? null : "O número não confere com o do cartão.";
    }

    public static string? Expiry(string text, DateOnly today)
    {
        var digits = FormRules.Digits(text);
        if (digits.Length >= 2 && int.Parse(digits[..2], CultureInfo.InvariantCulture) is < 1 or > 12) return "O mês vai de 01 a 12.";
        if (digits.Length < 4) return "Use mês e ano, como 08/29.";
        var (month, year) = (int.Parse(digits[..2], CultureInfo.InvariantCulture), 2000 + int.Parse(digits[2..4], CultureInfo.InvariantCulture));
        // O cartão vale até o último dia do mês.
        if (new DateOnly(year, month, 1).AddMonths(1) <= today) return "Esse cartão venceu.";
        return year > today.Year + 20 ? "Confira o ano." : null;
    }

    public static string? Code(string text, CardBrand brand) =>
        FormRules.Digits(text).Length == CodeLength(brand) ? null : $"São {CodeLength(brand)} números.";

    /// <summary>De trás para a frente, um sim, um não, o número dobra. A soma dos algarismos termina em zero.</summary>
    public static bool Luhn(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var value = digits[^(i + 1)] - '0';
            if (i % 2 == 1) value = value * 2 > 9 ? value * 2 - 9 : value * 2;
            sum += value;
        }
        return digits.Length > 0 && sum % 10 == 0;
    }
}
// /snippet:form.card.rules

// snippet:form.money
/// <summary>
/// Valor em reais digitado como na maquininha: os números entram pela direita e empurram a vírgula.
/// O teclado só tem números, e não há como errar o lugar dos centavos.
/// </summary>
public static class MoneyInput
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public const int MaxDigits = 9; // até R$ 9.999.999,99

    public static long Cents(string? text)
    {
        var digits = FormRules.Digits(text).TrimStart('0');
        if (digits.Length > MaxDigits) digits = digits[..MaxDigits];
        return digits.Length == 0 ? 0 : long.Parse(digits, CultureInfo.InvariantCulture);
    }

    /// <summary>1234567 vira "12.345,67".</summary>
    public static string Format(long cents) => (cents / 100m).ToString("N2", Brazil);
}
// /snippet:form.money
