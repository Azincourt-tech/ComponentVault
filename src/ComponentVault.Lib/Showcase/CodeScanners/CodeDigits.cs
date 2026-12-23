using System.Globalization;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codedigits
/// <summary>
/// Os dígitos de conferência dos códigos brasileiros. Um leitor de barras erra pouco, mas quem digita erra:
/// é aqui que um número trocado aparece, antes de virar pagamento ou estoque errado.
/// </summary>
public static class CodeDigits
{
    /// <summary>Só os números, quando o resto é pontuação de boleto. Nulo quando há letras.</summary>
    public static string? Only(string text)
    {
        if (text.Length == 0 || text.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '.' or '-'))) return null;
        var digits = string.Concat(text.Where(char.IsAsciiDigit));
        return digits.Length > 0 ? digits : null;
    }

    /// <summary>EAN-8, UPC-A, EAN-13, ISBN e DUN-14: pesos 3 e 1, a partir da direita.</summary>
    public static bool IsProduct(string digits) =>
        digits.Length is 8 or 12 or 13 or 14 && digits.All(char.IsAsciiDigit) && Ean(digits[..^1]) == digits[^1] - '0';

    /// <summary>O último dígito de um código de produto.</summary>
    public static int Ean(string body)
    {
        var sum = 0;
        for (var i = 0; i < body.Length; i++) sum += (body[^(i + 1)] - '0') * (i % 2 == 0 ? 3 : 1);
        return (10 - sum % 10) % 10;
    }

    /// <summary>Módulo 10: pesos 2 e 1, somando os algarismos de cada produto.</summary>
    public static int Mod10(string body)
    {
        var sum = 0;
        for (var i = 0; i < body.Length; i++)
        {
            var product = (body[^(i + 1)] - '0') * (i % 2 == 0 ? 2 : 1);
            sum += product / 10 + product % 10;
        }
        return (10 - sum % 10) % 10;
    }

    // Módulo 11: pesos de 2 a 9, a partir da direita. Devolve o resto.
    private static int Mod11(string body)
    {
        var sum = 0;
        for (var i = 0; i < body.Length; i++) sum += (body[^(i + 1)] - '0') * (2 + i % 8);
        return sum % 11;
    }

    // ----- Boleto de banco: 44 números nas barras, 47 na linha digitável -----

    public static bool IsBoleto(string bars) => bars.Length == 44 && bars[3] == '9' && BoletoDigit(bars) == bars[4] - '0';

    /// <summary>O dígito geral, na quinta posição das barras.</summary>
    public static int BoletoDigit(string bars)
    {
        var digit = 11 - Mod11(bars[..4] + bars[5..]);
        return digit is 0 or 10 or 11 ? 1 : digit;
    }

    public static string TypedBoleto(string bars)
    {
        var free = bars[19..];
        string a = bars[..4] + free[..5], b = free[5..15], c = free[15..25];
        return $"{a[..5]}.{a[5..]}{Mod10(a)} {b[..5]}.{b[5..]}{Mod10(b)} {c[..5]}.{c[5..]}{Mod10(c)} {bars[4]} {bars[5..19]}";
    }

    /// <summary>
    /// O vencimento vem como dias contados desde 7/10/1997. A conta chegou a 9999 em 21/02/2025 e recomeçou
    /// em 1000 no dia seguinte: o mesmo número vale para duas datas, e fica a que faz sentido hoje.
    /// </summary>
    public static DateOnly? DueDate(int factor, DateOnly today)
    {
        if (factor < 1000) return null; // sem vencimento
        var current = new DateOnly(2025, 2, 22).AddDays(factor - 1000);
        return current.DayNumber - today.DayNumber > 5500 ? new DateOnly(1997, 10, 7).AddDays(factor) : current;
    }

    // ----- Conta de consumo e tributo: 44 números nas barras, 48 na linha digitável -----

    public static bool IsBill(string bars) =>
        bars.Length == 44 && bars[0] == '8' && bars[2] is '6' or '7' or '8' or '9' && BillDigit(bars[2], bars[..3] + bars[4..]) == bars[3] - '0';

    public static string TypedBill(string bars) =>
        string.Join(' ', bars.Chunk(11).Select(c => new string(c)).Select(block => $"{block}-{BillDigit(bars[2], block)}"));

    /// <summary>O terceiro número diz qual conta usar: 6 e 7 no módulo 10, 8 e 9 no módulo 11.</summary>
    public static int BillDigit(char rule, string body)
    {
        if (rule is '6' or '7') return Mod10(body);
        var rest = Mod11(body);
        return rest is 0 or 1 ? 0 : 11 - rest;
    }

    /// <summary>Da linha digitável para as barras. Nulo quando algum dígito não confere.</summary>
    public static string? FromTyped(string digits)
    {
        if (digits.Length == 48 && digits[0] == '8')
        {
            var blocks = digits.Chunk(12).Select(c => new string(c)).ToArray();
            return blocks.All(b => BillDigit(digits[2], b[..11]) == b[11] - '0') ? string.Concat(blocks.Select(b => b[..11])) : null;
        }
        if (digits.Length != 47) return null;
        string a = digits[..10], b = digits[10..21], c = digits[21..32];
        if (new[] { a, b, c }.Any(f => Mod10(f[..^1]) != f[^1] - '0')) return null;
        return a[..4] + digits[32] + digits[33..] + a[4..9] + b[..10] + c[..10];
    }

    // ----- Chave de acesso da nota fiscal: 44 números -----

    public static bool IsInvoice(string key) =>
        key.Length == 44 && key.All(char.IsAsciiDigit)
        && key.Substring(20, 2) is "55" or "57" or "58" or "65" or "67"
        && int.Parse(key.AsSpan(4, 2), CultureInfo.InvariantCulture) is >= 1 and <= 12
        && InvoiceDigit(key[..43]) == key[43] - '0';

    public static int InvoiceDigit(string body) => Mod11(body) is var rest && rest is 0 or 1 ? 0 : 11 - Mod11(body);

    // ----- Pix -----

    /// <summary>CRC-16/CCITT-FALSE, em quatro letras: o fim do "copia e cola".</summary>
    public static string Crc16(string text)
    {
        var crc = 0xFFFF;
        foreach (var part in System.Text.Encoding.UTF8.GetBytes(text))
        {
            crc ^= part << 8;
            for (var bit = 0; bit < 8; bit++) crc = (crc & 0x8000) != 0 ? (crc << 1 ^ 0x1021) & 0xFFFF : crc << 1 & 0xFFFF;
        }
        return crc.ToString("X4", CultureInfo.InvariantCulture);
    }
}
// /snippet:control.codedigits
