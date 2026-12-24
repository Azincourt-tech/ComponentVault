using System.Globalization;
using System.Text;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.spokenwords
/// <summary>O que todas as regras de fala usam: comparar sem acento nem maiúscula e entender números por extenso.</summary>
public static class SpokenWords
{
    private static readonly Dictionary<string, int> Numbers = new()
    {
        ["um"] = 1, ["uma"] = 1, ["dois"] = 2, ["duas"] = 2, ["tres"] = 3, ["quatro"] = 4, ["cinco"] = 5, ["seis"] = 6, ["sete"] = 7,
        ["oito"] = 8, ["nove"] = 9, ["dez"] = 10, ["onze"] = 11, ["doze"] = 12, ["treze"] = 13, ["quatorze"] = 14, ["catorze"] = 14,
        ["quinze"] = 15, ["dezesseis"] = 16, ["dezessete"] = 17, ["dezoito"] = 18, ["dezenove"] = 19, ["vinte"] = 20, ["trinta"] = 30,
        ["quarenta"] = 40, ["cinquenta"] = 50,
    };

    /// <summary>"Às Oito" vira "as oito".</summary>
    public static string Fold(string text)
    {
        var plain = new StringBuilder(text.Length);
        foreach (var letter in text.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark) plain.Append(char.ToLowerInvariant(letter));
        return plain.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>As palavras, sem a pontuação que alguns reconhecedores já escrevem.</summary>
    public static string[] Split(string phrase) =>
        [.. phrase.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(word => word.Trim(',', '.', ';', '!', '?', '…', '"', '“', '”')).Where(word => word.Length > 0)];

    /// <summary>Lê "quatro", "4" ou "vinte e cinco" a partir de uma posição. Devolve quantas palavras usou (0 se não era número).</summary>
    public static int ReadNumber(IReadOnlyList<string> folded, int at, out int value)
    {
        value = 0;
        if (at < 0 || at >= folded.Count) return 0;
        if (int.TryParse(folded[at], NumberStyles.None, CultureInfo.InvariantCulture, out value)) return 1;
        if (!Numbers.TryGetValue(folded[at], out value)) return 0;
        if (value >= 20 && at + 2 < folded.Count && folded[at + 1] == "e" && Numbers.TryGetValue(folded[at + 2], out var unit) && unit < 10)
        {
            value += unit;
            return 3;
        }

        return 1;
    }

    /// <summary>Quantas letras é preciso trocar, pôr ou tirar para uma palavra virar a outra.</summary>
    public static int Distance(string a, string b)
    {
        var row = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) row[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            var corner = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), corner + (a[i - 1] == b[j - 1] ? 0 : 1));
                corner = above;
            }
        }

        return row[b.Length];
    }
}
// /snippet:control.spokenwords
