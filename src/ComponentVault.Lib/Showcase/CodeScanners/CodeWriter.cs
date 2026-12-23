using System.Globalization;
using System.Text;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codewriter
/// <summary>Os quadradinhos de um código, sem margem. Barras têm uma linha só.</summary>
public sealed record CodeMatrix(bool[,] Dark, int Columns, int Rows);

/// <summary>Monta o texto que cada tipo de código espera e o transforma em quadradinhos.</summary>
public static class CodeWriter
{
    // ----- O texto de cada tipo -----

    public static string Wifi(string name, string password, bool hidden = false) =>
        $"WIFI:T:{(password.Length > 0 ? "WPA" : "nopass")};S:{Escape(name)};{(password.Length > 0 ? $"P:{Escape(password)};" : "")}{(hidden ? "H:true;" : "")};";

    public static string Contact(string name, string? phone = null, string? email = null, string? company = null)
    {
        var card = new StringBuilder("BEGIN:VCARD\nVERSION:3.0\n").Append($"N:;{Line(name)};;;\nFN:{Line(name)}\n");
        if (!string.IsNullOrWhiteSpace(company)) card.Append($"ORG:{Line(company)}\n");
        if (!string.IsNullOrWhiteSpace(phone)) card.Append($"TEL;TYPE=CELL:{Line(phone)}\n");
        if (!string.IsNullOrWhiteSpace(email)) card.Append($"EMAIL:{Line(email)}\n");
        return card.Append("END:VCARD").ToString();
    }

    public static string Event(string title, DateTime start, DateTime end, string? place = null) =>
        $"BEGIN:VEVENT\nSUMMARY:{Line(title)}\nDTSTART:{start:yyyyMMdd'T'HHmmss}\nDTEND:{end:yyyyMMdd'T'HHmmss}\n{(place is null ? "" : $"LOCATION:{Line(place)}\n")}END:VEVENT";

    /// <summary>
    /// Pix estático, no padrão do Banco Central. Sem valor, quem paga escolhe. O nome vai até 25 letras e a
    /// cidade até 15, sem acento: é o que os apps de banco aceitam.
    /// </summary>
    public static string Pix(string key, string name, string city, decimal? value = null, string? note = null)
    {
        var account = Block("00", "br.gov.bcb.pix") + Block("01", key.Trim());
        if (!string.IsNullOrWhiteSpace(note)) account += Block("02", Plain(note, Math.Clamp(99 - account.Length - 4, 0, 72)));
        var text = Block("00", "01") + Block("26", account) + Block("52", "0000") + Block("53", "986")
            + (value is > 0 ? Block("54", value.Value.ToString("0.00", CultureInfo.InvariantCulture)) : "")
            + Block("58", "BR") + Block("59", Plain(name, 25)) + Block("60", Plain(city, 15)) + Block("62", Block("05", "***")) + "6304";
        return text + CodeDigits.Crc16(text);
    }

    private static string Block(string id, string value) => $"{id}{value.Length:00}{value}";

    private static string Escape(string text) => string.Concat(text.Select(c => c is '\\' or ';' or ',' or ':' or '"' ? $"\\{c}" : c.ToString()));

    private static string Line(string text) => text.Trim().Replace("\\", "\\\\").Replace("\n", "\\n").Replace(",", "\\,").Replace(";", "\\;");

    private static string Plain(string text, int max)
    {
        var letters = text.Trim().Normalize(NormalizationForm.FormD).Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c < 128);
        var plain = string.Concat(letters);
        return plain.Length > max ? plain[..max].TrimEnd() : plain;
    }

    // ----- Do texto aos quadradinhos -----

    /// <summary>
    /// Lança <see cref="ArgumentException"/> quando o texto não cabe ou não serve para o tipo.
    /// <paramref name="strong"/> reserva 30% do QR para correção: é o que permite pôr um desenho no meio.
    /// </summary>
    public static CodeMatrix Encode(string text, BarcodeFormat format = BarcodeFormat.QR_CODE, bool strong = false)
    {
        if (text.Length == 0) throw new ArgumentException("Sem texto não há código.");
        try
        {
            EncodingOptions options = format == BarcodeFormat.QR_CODE
                ? new QrCodeEncodingOptions { Margin = 0, CharacterSet = "UTF-8", DisableECI = text.All(char.IsAscii), ErrorCorrection = strong ? ErrorCorrectionLevel.H : ErrorCorrectionLevel.M }
                : new EncodingOptions { Margin = 0, PureBarcode = true };
            var matrix = new MultiFormatWriter().encode(text, format, 0, 0, options.Hints);
            // Barras repetem a mesma linha, e a margem que sobrar sai daqui: quem desenha põe a dela.
            var area = matrix.getEnclosingRectangle() ?? [0, 0, matrix.Width, matrix.Height];
            var rows = IsSquare(format) ? area[3] : 1;
            var dark = new bool[area[2], rows];
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < area[2]; x++) dark[x, y] = matrix[area[0] + x, area[1] + y];
            return new(dark, area[2], rows);
        }
        catch (Exception error) when (error is WriterException or System.FormatException or IndexOutOfRangeException)
        {
            throw new ArgumentException("Este texto não cabe neste tipo de código.", error);
        }
    }

    public static bool IsSquare(BarcodeFormat format) => CodeReader.Squares.Contains(format);
}
// /snippet:control.codewriter
