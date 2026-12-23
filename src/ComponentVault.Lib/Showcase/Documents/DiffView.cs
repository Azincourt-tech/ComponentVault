using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.diffview
/// <summary>
/// O que mudou entre duas versões, linha a linha: o que saiu, o que entrou e, dentro da linha, as palavras
/// trocadas. O sinal de mais ou menos repete o que a cor diz.
/// </summary>
public class DiffView : ContentView
{
    private readonly VerticalStackLayout _rows = new();
    private readonly List<TextPiece> _pieces = [];

    public DiffView()
    {
        Content = _rows;
        Loaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; ThemeColors.PaletteChanged += OnPaletteChanged; };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>Mostra a comparação e devolve quantas linhas entraram e quantas saíram.</summary>
    public (int Added, int Removed) Show(string before, string after)
    {
        _rows.Clear();
        _pieces.Clear();
        var lines = TextDiff.Lines(before, after);
        for (var i = 0; i < lines.Count;)
        {
            if (lines[i].Kind == DiffKind.Same) { Add(DiffKind.Same, [(DiffKind.Same, lines[i++].Text)]); continue; }

            // Saídas e entradas seguidas são pares: comparadas palavra a palavra.
            var removed = Take(DiffKind.Removed);
            var added = Take(DiffKind.Added);
            var pairs = removed.Zip(added, TextDiff.Words).ToList();
            for (var r = 0; r < removed.Count; r++) Add(DiffKind.Removed, r < pairs.Count ? pairs[r] : [(DiffKind.Same, removed[r])]);
            for (var a = 0; a < added.Count; a++) Add(DiffKind.Added, a < pairs.Count ? pairs[a] : [(DiffKind.Same, added[a])]);

            List<string> Take(DiffKind kind)
            {
                var taken = new List<string>();
                while (i < lines.Count && lines[i].Kind == kind) taken.Add(lines[i++].Text);
                return taken;
            }
        }
        return (lines.Count(l => l.Kind == DiffKind.Added), lines.Count(l => l.Kind == DiffKind.Removed));
    }

    private void Add(DiffKind kind, IReadOnlyList<(DiffKind Kind, string Text)> words)
    {
        var other = kind == DiffKind.Removed ? DiffKind.Added : DiffKind.Removed;
        var mine = words.Where(w => w.Kind != other).ToList();
        var color = kind switch { DiffKind.Added => "SuccessText", DiffKind.Removed => "DangerText", _ => "Ink" };

        var sign = new Label { Text = kind switch { DiffKind.Added => "+", DiffKind.Removed => "−", _ => " " }, FontFamily = "JetBrainsMono", FontSize = 14, LineHeight = 1.4 };
        sign.SetThemeColor(Label.TextColorProperty, color);
        var text = new Label { FontFamily = "JakartaRegular", FontSize = 14, LineHeight = 1.4 };
        var row = new Grid { ColumnDefinitions = [new(14), new(GridLength.Star)], ColumnSpacing = 8, Padding = new Thickness(14, 6) };
        if (kind != DiffKind.Same) row.SetThemeColor(BackgroundColorProperty, kind == DiffKind.Added ? "SuccessTint" : "DangerTint");
        row.Add(sign);
        row.Add(text, 1);
        SemanticProperties.SetDescription(row, $"{kind switch { DiffKind.Added => "Entrou: ", DiffKind.Removed => "Saiu: ", _ => "" }}{string.Join(' ', mine.Select(w => w.Text))}");
        _rows.Add(row);

        var piece = new TextPiece(text, this, [.. mine.SelectMany((word, i) => i > 0 ? new[] { (DiffKind.Same, " "), word } : [word]).Select(word => (word.Item2, (Action<Span, Func<string, Color>>)((span, resolve) =>
        {
            span.TextColor = resolve(word.Item1 == DiffKind.Same ? "Ink" : color);
            if (word.Item1 == DiffKind.Same) return;
            span.FontFamily = "JakartaBold";
            if (kind == DiffKind.Removed) span.TextDecorations = TextDecorations.Strikethrough;
        })))]);
        _pieces.Add(piece);
        piece.Paint();
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        foreach (var piece in _pieces) piece.Paint();
    }
}
// /snippet:control.diffview
