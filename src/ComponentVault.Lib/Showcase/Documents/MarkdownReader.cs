using System.Text;
using System.Text.RegularExpressions;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.markdownreader
/// <summary>
/// Lê Markdown e devolve blocos. Cobre o que aparece em documentos de verdade: seis níveis de título,
/// listas dentro de listas, tarefas, citações e avisos, tabelas com alinhamento, código, imagens, linhas
/// e notas de rodapé; no meio do texto, negrito, itálico, riscado, código e links. HTML não é interpretado.
/// </summary>
public static partial class MarkdownReader
{
    public static IReadOnlyList<DocBlock> Read(string? markdown)
    {
        var lines = (markdown ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ").Split('\n').ToList();
        var notes = TakeNotes(lines);
        var blocks = Blocks(lines);
        if (notes.Count > 0)
        {
            blocks.Add(new DocRule());
            foreach (var (id, text) in notes) blocks.Add(new DocItem(0, $"{id}.", null, Inline(text)));
        }
        return blocks;
    }

    // As notas de rodapé ([^1]: texto) saem do lugar em que foram escritas e vão para o fim.
    private static List<(string Id, string Text)> TakeNotes(List<string> lines)
    {
        var notes = new List<(string, string)>();
        var code = false;
        for (var i = 0; i < lines.Count; i++)
        {
            if (FenceRegex().IsMatch(lines[i])) code = !code;
            if (code || NoteRegex().Match(lines[i]) is not { Success: true } note) continue;
            notes.Add((note.Groups[1].Value, note.Groups[2].Value));
            lines.RemoveAt(i--);
        }

        // Numeradas na ordem em que o texto as chama; uma nota que ninguém chama vai para o fim.
        var text = string.Join('\n', lines);
        notes = [.. notes.OrderBy(n => text.IndexOf($"[^{n.Item1}]", StringComparison.Ordinal) is >= 0 and var at ? at : int.MaxValue)];
        for (var n = 0; n < notes.Count; n++)
        {
            for (var i = 0; i < lines.Count; i++) lines[i] = lines[i].Replace($"[^{notes[n].Item1}]", $"[^{n + 1}]");
            notes[n] = ((n + 1).ToString(), notes[n].Item2);
        }
        return notes;
    }

    private static List<DocBlock> Blocks(IReadOnlyList<string> lines)
    {
        var blocks = new List<DocBlock>();
        var text = new List<string>();
        var indents = new List<int>(); // recuo de cada nível da lista em andamento

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();

            if (FenceRegex().Match(line) is { Success: true } fence)
            {
                Flush();
                var mark = fence.Groups[1].Value;
                var code = new List<string>();
                while (++i < lines.Count && !(lines[i].Trim().StartsWith(mark, StringComparison.Ordinal) && lines[i].Trim().Trim(mark[0]).Length == 0)) code.Add(lines[i]);
                blocks.Add(new DocCode(fence.Groups[2].Value.ToLowerInvariant(), string.Join('\n', code)));
            }
            else if (trimmed.Length == 0)
            {
                Flush();
                // Linha vazia não encerra a lista: só o próximo texto sem recuo encerra.
            }
            else if (HeadingRegex().Match(trimmed) is { Success: true } heading)
            {
                EndList();
                blocks.Add(new DocHeading(heading.Groups[1].Length, Inline(heading.Groups[2].Value)));
            }
            else if (text.Count > 0 && indents.Count == 0 && UnderlineRegex().IsMatch(trimmed))
            {
                // Título sublinhado: a linha de cima é o texto.
                var title = string.Join(' ', text);
                text.Clear();
                blocks.Add(new DocHeading(trimmed[0] == '=' ? 1 : 2, Inline(title)));
            }
            else if (RuleRegex().IsMatch(trimmed))
            {
                EndList();
                blocks.Add(new DocRule());
            }
            else if (trimmed[0] == '>')
            {
                EndList();
                var quote = new List<string>();
                for (; i < lines.Count && lines[i].TrimStart().StartsWith('>'); i++)
                {
                    var inner = lines[i].TrimStart()[1..];
                    quote.Add(inner.StartsWith(' ') ? inner[1..] : inner);
                }
                i--;
                string? kind = null;
                if (AlertRegex().Match(quote[0].Trim()) is { Success: true } alert)
                {
                    kind = alert.Groups[1].Value.ToUpperInvariant();
                    quote.RemoveAt(0);
                }
                blocks.Add(new DocQuote(kind, Blocks(quote)));
            }
            else if (trimmed.Contains('|') && i + 1 < lines.Count && lines[i + 1].Contains('-') && DividerRegex().IsMatch(lines[i + 1].Trim())
                && Cells(trimmed).Count == Cells(lines[i + 1].Trim()).Count)
            {
                EndList();
                var columns = Cells(lines[i + 1].Trim()).Select(c => (c.StartsWith(':'), c.EndsWith(':')) switch
                {
                    (true, true) => DocAlign.Center,
                    (false, true) => DocAlign.End,
                    _ => DocAlign.Start,
                }).ToList();
                var rows = new List<IReadOnlyList<IReadOnlyList<DocRun>>> { Row(trimmed) };
                for (i += 2; i < lines.Count && lines[i].Contains('|') && lines[i].Trim().Length > 0; i++) rows.Add(Row(lines[i].Trim()));
                i--;
                blocks.Add(new DocTable(columns, rows));

                // Célula a menos fica vazia; a mais é ignorada.
                IReadOnlyList<IReadOnlyList<DocRun>> Row(string source)
                {
                    var cells = Cells(source);
                    return [.. columns.Select((_, c) => c < cells.Count ? Inline(cells[c]) : [])];
                }
            }
            else if (ItemRegex().Match(line) is { Success: true } item)
            {
                Flush();
                var indent = item.Groups[1].Length;
                while (indents.Count > 0 && indent < indents[^1]) indents.RemoveAt(indents.Count - 1);
                if (indents.Count == 0 || indent > indents[^1]) indents.Add(indent);
                var marker = item.Groups[2].Value;
                var content = item.Groups[3].Value;
                bool? done = null;
                if (TaskRegex().Match(content) is { Success: true } task)
                {
                    done = task.Groups[1].Value != " ";
                    content = task.Groups[2].Value;
                }
                // A linha seguinte com recuo e sem marcador continua o mesmo item.
                while (i + 1 < lines.Count && lines[i + 1].Trim().Length > 0 && lines[i + 1].StartsWith("  ", StringComparison.Ordinal)
                    && !ItemRegex().IsMatch(lines[i + 1]) && !FenceRegex().IsMatch(lines[i + 1])) content += " " + lines[++i].Trim();
                blocks.Add(new DocItem(indents.Count - 1, char.IsDigit(marker[0]) ? marker.TrimEnd(')', '.') + "." : "•", done, Inline(content)));
            }
            else if (ImageRegex().Match(trimmed) is { Success: true } image)
            {
                EndList();
                blocks.Add(new DocImage(image.Groups[2].Value, image.Groups[1].Value));
            }
            else
            {
                if (text.Count == 0) indents.Clear();
                // Duas barras de espaço (ou \) no fim da linha pedem quebra; sem isso, as linhas se juntam.
                text.Add(line.EndsWith("  ", StringComparison.Ordinal) ? trimmed + "\n" : trimmed.EndsWith('\\') ? trimmed[..^1] + "\n" : trimmed);
            }
        }
        Flush();
        return blocks;

        void Flush()
        {
            if (text.Count == 0) return;
            blocks.Add(new DocParagraph(Inline(string.Join(' ', text).Replace("\n ", "\n").TrimEnd('\n'))));
            text.Clear();
        }

        void EndList()
        {
            Flush();
            indents.Clear();
        }
    }

    // Separa as células, respeitando \| e o que está entre crases.
    private static List<string> Cells(string row)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var code = false;
        row = row.Trim();
        if (row.StartsWith('|')) row = row[1..];
        if (row.EndsWith('|') && !row.EndsWith("\\|", StringComparison.Ordinal)) row = row[..^1];
        for (var i = 0; i < row.Length; i++)
        {
            if (row[i] == '\\' && i + 1 < row.Length && row[i + 1] == '|') { cell.Append('|'); i++; continue; }
            if (row[i] == '`') code = !code;
            if (row[i] == '|' && !code) { cells.Add(cell.ToString().Trim()); cell.Clear(); }
            else cell.Append(row[i]);
        }
        cells.Add(cell.ToString().Trim());
        return cells;
    }

    /// <summary>O texto de uma linha em trechos com estilo. Um estilo pode estar dentro de outro.</summary>
    public static IReadOnlyList<DocRun> Inline(string text, DocStyle style = DocStyle.None, string? link = null)
    {
        var runs = new List<DocRun>();
        var plain = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length && (char.IsPunctuation(text[i + 1]) || char.IsSymbol(text[i + 1])))
            {
                plain.Append(text[++i]);
                continue;
            }
            if (c == '`')
            {
                var ticks = Count(text, i, '`');
                var end = text.IndexOf(new string('`', ticks), i + ticks, StringComparison.Ordinal);
                if (end > 0)
                {
                    Add(new DocRun(text[(i + ticks)..end].Trim(), style | DocStyle.Code, link));
                    i = end + ticks - 1;
                    continue;
                }
            }
            if (c is '*' or '_' or '~')
            {
                var size = Math.Min(Count(text, i, c), 3);
                var end = c == '~' && size != 2 ? -1 : Closing(text, i, c, size);
                if (end > 0)
                {
                    var inner = c == '~' ? DocStyle.Strike : size switch { 1 => DocStyle.Italic, 2 => DocStyle.Bold, _ => DocStyle.Bold | DocStyle.Italic };
                    Add([.. Inline(text[(i + size)..end], style | inner, link)]);
                    i = end + size - 1;
                    continue;
                }
                plain.Append(c, Count(text, i, c));
                i += Count(text, i, c) - 1;
                continue;
            }
            if (link is null && LinkRegex().Match(text, i) is { Success: true } found && found.Index == i)
            {
                if (found.Groups["note"].Success) Add(new DocRun(Raised(found.Groups["note"].Value), style | DocStyle.Bold));
                else if (found.Groups["label"].Success && found.Value[0] == '!') Add(new DocRun(found.Groups["label"].Value, style | DocStyle.Italic));
                else if (found.Groups["label"].Success) Add([.. Inline(found.Groups["label"].Value, style, found.Groups["url"].Value)]);
                else
                {
                    var address = found.Groups["bare"].Value.TrimEnd('.', ',', ';', ':', '!', '?');
                    if (address.Length == 0) address = found.Groups["auto"].Value;
                    Add(new DocRun(address, style, address));
                    if (found.Groups["bare"].Success) { i += address.Length - 1; continue; }
                }
                i += found.Length - 1;
                continue;
            }
            plain.Append(c);
        }
        Add();
        return runs;

        void Add(params DocRun[] more)
        {
            if (plain.Length > 0) runs.Add(new DocRun(plain.ToString(), style, link));
            plain.Clear();
            runs.AddRange(more);
        }
    }

    // O número da nota, no alto da linha: 1 vira ¹.
    private static string Raised(string note) => note.All(char.IsAsciiDigit) ? string.Concat(note.Select(d => "⁰¹²³⁴⁵⁶⁷⁸⁹"[d - '0'])) : $"[{note}]";

    private static int Count(string text, int start, char c)
    {
        var end = start;
        while (end < text.Length && text[end] == c) end++;
        return end - start;
    }

    // Onde o estilo aberto em "start" fecha, ou -1 se for só um asterisco solto (2 * 3) ou nome_com_traço.
    private static int Closing(string text, int start, char c, int size)
    {
        var from = start + size;
        if (from >= text.Length || char.IsWhiteSpace(text[from])) return -1;
        if (c == '_' && start > 0 && char.IsLetterOrDigit(text[start - 1])) return -1;
        for (var i = from; i < text.Length; i++)
        {
            if (text[i] == '\\') { i++; continue; }
            if (text[i] != c) continue;
            var run = Count(text, i, c);
            var closes = i > from && !char.IsWhiteSpace(text[i - 1]) && run >= size && (run == size || run - size >= 1 && size != 1 || run == 3)
                && (c != '_' || i + run >= text.Length || !char.IsLetterOrDigit(text[i + run]));
            // Em **a *b***, os três do fim fecham o de dentro primeiro: este fecha com os últimos.
            if (closes) return run > size ? i + run - size : i;
            i += run - 1;
        }
        return -1;
    }

    [GeneratedRegex(@"^\s{0,3}(`{3,}|~{3,})\s*([\w+#-]*)\s*$")]
    private static partial Regex FenceRegex();

    [GeneratedRegex(@"^(#{1,6})\s+(.+?)\s*#*$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"^(=+|-+)$")]
    private static partial Regex UnderlineRegex();

    [GeneratedRegex(@"^([-*_])(\s*\1){2,}$")]
    private static partial Regex RuleRegex();

    [GeneratedRegex(@"^\[!(note|tip|important|warning|caution)\]$", RegexOptions.IgnoreCase)]
    private static partial Regex AlertRegex();

    [GeneratedRegex(@"^\|?\s*:?-+:?\s*(\|\s*:?-+:?\s*)*\|?$")]
    private static partial Regex DividerRegex();

    [GeneratedRegex(@"^(\s*)([-*+]|\d{1,9}[.)])\s+(.+)$")]
    private static partial Regex ItemRegex();

    [GeneratedRegex(@"^\[([ xX])\]\s+(.*)$")]
    private static partial Regex TaskRegex();

    [GeneratedRegex(@"^!\[([^\]]*)\]\(([^)\s]+)[^)]*\)$")]
    private static partial Regex ImageRegex();

    [GeneratedRegex(@"^\[\^([^\]]+)\]:\s*(.+)$")]
    private static partial Regex NoteRegex();

    [GeneratedRegex(@"\[\^(?<note>[^\]]+)\]|!?\[(?<label>[^\]]+)\]\((?<url>[^)\s]+)[^)]*\)|<(?<auto>https?://[^>\s]+)>|(?<bare>https?://[^\s<>()\]]+)")]
    private static partial Regex LinkRegex();
}
// /snippet:control.markdownreader
