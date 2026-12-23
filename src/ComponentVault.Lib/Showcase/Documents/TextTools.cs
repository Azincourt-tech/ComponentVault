using System.Text;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.csvreader
/// <summary>
/// Lê CSV: descobre o separador (vírgula, ponto e vírgula ou tabulação) e respeita as aspas, inclusive
/// com separador, aspas dobradas e quebra de linha dentro do campo.
/// </summary>
public static class CsvReader
{
    public static IReadOnlyList<IReadOnlyList<string>> Read(string text)
    {
        var separator = Separator(text);
        var rows = new List<IReadOnlyList<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"' && field.Length == 0) quoted = true;
            else if (c == separator) EndField();
            else if (c == '\n') EndRow();
            else if (c != '\r') field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) EndRow();
        return rows;

        void EndField()
        {
            row.Add(field.ToString().Trim());
            field.Clear();
        }

        void EndRow()
        {
            EndField();
            if (row.Any(f => f.Length > 0)) rows.Add(row);
            row = [];
        }
    }

    private static char Separator(string text)
    {
        var first = text.Split('\n', 2)[0];
        return new[] { ';', '\t', ',' }.MaxBy(s => first.Count(c => c == s));
    }
}
// /snippet:control.csvreader

public enum DiffKind { Same, Removed, Added }

// snippet:control.linediff
/// <summary>
/// Compara dois textos linha a linha (ou palavra a palavra) pela maior sequência em comum, como o git.
/// </summary>
public static class TextDiff
{
    public static IReadOnlyList<(DiffKind Kind, string Text)> Lines(string before, string after) => Compare(before.Split('\n'), after.Split('\n'));

    public static IReadOnlyList<(DiffKind Kind, string Text)> Words(string before, string after) => Compare(before.Split(' '), after.Split(' '));

    private static List<(DiffKind Kind, string Text)> Compare(string[] a, string[] b)
    {
        // length[i, j]: tamanho da maior sequência em comum entre o que resta de a (de i) e de b (de j).
        var length = new int[a.Length + 1, b.Length + 1];
        for (var i = a.Length - 1; i >= 0; i--)
            for (var j = b.Length - 1; j >= 0; j--)
                length[i, j] = a[i] == b[j] ? length[i + 1, j + 1] + 1 : Math.Max(length[i + 1, j], length[i, j + 1]);

        var result = new List<(DiffKind, string)>();
        int x = 0, y = 0;
        while (x < a.Length || y < b.Length)
        {
            if (x < a.Length && y < b.Length && a[x] == b[y]) { result.Add((DiffKind.Same, a[x])); x++; y++; }
            else if (y == b.Length || (x < a.Length && length[x + 1, y] >= length[x, y + 1])) result.Add((DiffKind.Removed, a[x++]));
            else result.Add((DiffKind.Added, b[y++]));
        }
        return result;
    }
}
// /snippet:control.linediff
