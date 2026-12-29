namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.docblocks
/// <summary>
/// O documento como uma lista de blocos, sem nada de tela. O Markdown e o Word viram estes mesmos blocos,
/// e o <c>DocumentView</c> só precisa saber desenhá-los.
/// </summary>
public abstract record DocBlock;

[Flags]
public enum DocStyle { None = 0, Bold = 1, Italic = 2, Strike = 4, Code = 8, Underline = 16 }

/// <summary>Um trecho de texto com o mesmo estilo. Link é o endereço, ou nulo.</summary>
public sealed record DocRun(string Text, DocStyle Style = DocStyle.None, string? Link = null);

public sealed record DocHeading(int Level, IReadOnlyList<DocRun> Runs) : DocBlock;

public sealed record DocParagraph(IReadOnlyList<DocRun> Runs) : DocBlock;

/// <summary>Item de lista. Checked é nulo numa lista comum e verdadeiro ou falso numa lista de tarefas.</summary>
public sealed record DocItem(int Depth, string Marker, bool? Checked, IReadOnlyList<DocRun> Runs) : DocBlock;

/// <summary>Citação, ou aviso quando Kind é NOTE, TIP, IMPORTANT, WARNING ou CAUTION (como no GitHub).</summary>
public sealed record DocQuote(string? Kind, IReadOnlyList<DocBlock> Blocks) : DocBlock;

public sealed record DocCode(string Language, string Text) : DocBlock;

public enum DocAlign { Start, Center, End }

/// <summary>Tabela: a primeira linha é o cabeçalho.</summary>
public sealed record DocTable(IReadOnlyList<DocAlign> Columns, IReadOnlyList<IReadOnlyList<IReadOnlyList<DocRun>>> Rows) : DocBlock;

/// <summary>Imagem: Data quando vem dentro do arquivo (Word), Source quando é um nome ou endereço.</summary>
public sealed record DocImage(string Source, string Description, byte[]? Data = null) : DocBlock;

public sealed record DocRule : DocBlock;

public static class DocText
{
    public static string Plain(IEnumerable<DocRun> runs) => string.Concat(runs.Select(r => r.Text));

    /// <summary>O texto corrido do documento, para contar palavras, copiar e ler em voz alta.</summary>
    public static string Plain(IEnumerable<DocBlock> blocks) => string.Join('\n', blocks.Select(block => block switch
    {
        DocHeading h => Plain(h.Runs),
        DocParagraph p => Plain(p.Runs),
        DocItem i => $"{new string(' ', i.Depth * 2)}{i.Marker} {Plain(i.Runs)}",
        DocQuote q => Plain(q.Blocks),
        DocCode c => c.Text,
        DocTable t => string.Join('\n', t.Rows.Select(r => string.Join('\t', r.Select(Plain)))),
        DocImage m => m.Description,
        _ => "",
    }));

    /// <summary>
    /// Onde o termo aparece, sem diferenciar maiúsculas nem acentos. Cada letra vira a letra básica dela e a comparação
    /// é direta: a do sistema, que ignora acentos, levava segundos num livro, no Android.
    /// </summary>
    public static IReadOnlyList<(int Start, int Length)> Find(string text, string? term)
    {
        var found = new List<(int, int)>();
        if (string.IsNullOrEmpty(term)) return found;
        term = term.Normalize();
        if (text.AsSpan().ContainsAnyInRange('\u0300', '\u036F'))
        {
            // Acento escrito à parte da letra: aqui o tamanho muda, e só a comparação do sistema acerta.
            var compare = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;
            const System.Globalization.CompareOptions Loose = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;
            for (var from = 0; from < text.Length;)
            {
                var at = compare.IndexOf(text.AsSpan(from), term, Loose, out var length);
                if (at < 0 || length == 0) break;
                found.Add((from + at, length));
                from += at + length;
            }
            return found;
        }

        var (plain, wanted) = (Fold(text), Fold(term));
        for (var at = plain.IndexOf(wanted, StringComparison.Ordinal); at >= 0; at = plain.IndexOf(wanted, at + wanted.Length, StringComparison.Ordinal))
            found.Add((at, wanted.Length));
        return found;
    }

    private static string Fold(string text) => string.Create(text.Length, text, static (letters, source) =>
    {
        for (var i = 0; i < letters.Length; i++) letters[i] = s_plain.TryGetValue(source[i], out var plain) ? plain : char.ToLowerInvariant(source[i]);
    });

    // As letras acentuadas do alfabeto latino, inclusive as do vietnamita.
    private static readonly Dictionary<char, char> s_plain = Enumerable.Range(0xC0, 0x250 - 0xC0).Concat(Enumerable.Range(0x1E00, 0x100))
        .Select(code => (char)code).ToDictionary(letter => letter, letter => char.ToLowerInvariant(letter.ToString().Normalize(System.Text.NormalizationForm.FormD)[0]));

    public const int CodePart = 40; // linhas de código por trecho

    /// <summary>O código como aparece na tela: tabulação vira espaços, e o fim não tem linhas vazias.</summary>
    public static string Code(string text) => text.Replace("\r\n", "\n").Replace("\t", "    ").TrimEnd('\n');

    /// <summary>
    /// Os trechos de um bloco, na ordem em que são desenhados. A busca e a leitura em voz alta olham aqui, e não na
    /// tela: num documento longo, quase nada está montado.
    /// </summary>
    public static IEnumerable<string> Pieces(DocBlock block) => block switch
    {
        DocHeading h => [Plain(h.Runs)],
        DocParagraph p => [Plain(p.Runs)],
        DocItem i => [Plain(i.Runs)],
        DocQuote q => q.Blocks.SelectMany(Pieces),
        DocCode c => Code(c.Text).Split('\n').Chunk(CodePart).Select(lines => string.Join('\n', lines)),
        DocTable t => t.Rows.SelectMany(row => row.Take(t.Columns.Count).Select(Plain)),
        DocImage { Description.Length: > 0 } m => [m.Description],
        _ => [],
    };

    /// <summary>Os títulos, com o bloco em que cada um está.</summary>
    public static IEnumerable<(DocHeading Heading, int Block)> Headings(IReadOnlyList<DocBlock> blocks)
    {
        return blocks.SelectMany((block, index) => In(block).Select(heading => (heading, index)));

        static IEnumerable<DocHeading> In(DocBlock block) => block switch { DocHeading h => [h], DocQuote q => q.Blocks.SelectMany(In), _ => [] };
    }

    /// <summary>Os itens que podem ser marcados.</summary>
    public static IEnumerable<DocItem> Tasks(IEnumerable<DocBlock> blocks) => blocks.SelectMany(block => block switch
    {
        DocItem { Checked: not null } item => [item],
        DocQuote q => Tasks(q.Blocks),
        _ => Enumerable.Empty<DocItem>(),
    });

    /// <summary>Minutos de leitura, a 200 palavras por minuto e no mínimo um.</summary>
    public static int ReadingMinutes(string text) =>
        Math.Max(1, (int)Math.Round(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length / 200d));
}
// /snippet:control.docblocks
