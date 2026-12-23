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

    /// <summary>Minutos de leitura, a 200 palavras por minuto e no mínimo um.</summary>
    public static int ReadingMinutes(string text) =>
        Math.Max(1, (int)Math.Round(text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length / 200d));
}
// /snippet:control.docblocks
