using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.docrenderer
/// <summary>O que foi desenhado: os trechos de texto e os blocos de código, na ordem do documento.</summary>
public sealed class DocDrawing
{
    /// <summary>TextPiece ou CodeBlock.</summary>
    public List<object> Pieces { get; } = [];

    public List<(DocCode Source, CodeBlock View)> Codes { get; } = [];
}

/// <summary>
/// Desenha blocos de documento com controles do próprio MAUI: cada parágrafo é um Label, a tabela é um Grid que
/// rola para os lados e o código é um <see cref="CodeBlock"/>. Guarda o que a pessoa mudou (tarefa marcada, código
/// aberto), porque numa lista que recicla o mesmo bloco é desenhado várias vezes.
/// </summary>
/// <param name="owner">De quem vêm as cores: o papel do leitor fica nos recursos da página.</param>
public sealed class DocRenderer(VisualElement owner)
{
    private readonly Dictionary<DocItem, bool> _checks = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<DocCode, (int Lines, bool Wrap)> _codes = new(ReferenceEqualityComparer.Instance);

    public DocLook Look { get; set; } = new();

    /// <summary>Largura da coluna de texto, quando já se sabe: a imagem nasce com a altura certa.</summary>
    public double Width { get; set; }

    public event Action<string>? LinkTapped;

    public event Action? TaskChanged;

    public bool IsDone(DocItem item) => _checks.TryGetValue(item, out var done) ? done : item.Checked == true;

    /// <summary>Lembra quanto do código estava aberto, antes de a view dele ser descartada.</summary>
    public void Remember(DocDrawing drawing)
    {
        foreach (var (source, view) in drawing.Codes) _codes[source] = (view.VisibleLines, view.WrapLines);
    }

    /// <param name="first">O bloco abre o documento: o título não leva espaço em cima.</param>
    public void Render(IReadOnlyList<DocBlock> blocks, VerticalStackLayout target, DocDrawing drawing, string color = "Ink", bool first = false)
    {
        for (var i = 0; i < blocks.Count; i++)
        {
            View? view = blocks[i] switch
            {
                DocHeading heading => Heading(heading, drawing, first && i == 0),
                DocParagraph paragraph => Text(paragraph.Runs, drawing, color),
                DocItem item => Item(item, drawing, color),
                DocTable table => Table(table, drawing),
                DocImage image => Picture(image, drawing),
                DocRule => Rule(),
                _ => null,
            };
            if (view is not null)
            {
                // Itens da mesma lista ficam mais juntos que os parágrafos.
                if (blocks[i] is DocItem && i > 0 && blocks[i - 1] is DocItem) view.Margin = new Thickness(0, -4, 0, 0);
                target.Add(view);
            }
            else if (blocks[i] is DocCode code)
            {
                var block = new CodeBlock { ShowLineNumbers = code.Text.Contains('\n') };
                target.Add(block);
                drawing.Pieces.Add(block);
                drawing.Codes.Add((code, block));
                var (lines, wrap) = _codes.GetValueOrDefault(code);
                block.Show(code.Text, code.Language, Look.Size - 3, lines, wrap);
            }
            else if (blocks[i] is DocQuote quote) Quote(quote, target, drawing);
        }
    }

    /// <summary>
    /// Põe outro bloco do mesmo tipo nos controles que já estão na tela. Criar um Label é o que mais custa ao rolar.
    /// Falso quando o bloco precisa ser desenhado do zero.
    /// </summary>
    public bool TryReuse(DocBlock before, DocBlock block, VerticalStackLayout target, DocDrawing drawing, bool first)
    {
        switch (before, block, target.Count == 1 ? target[0] : null)
        {
            case (DocParagraph, DocParagraph paragraph, Label label):
                Text(paragraph.Runs, drawing, "Ink", reuse: label);
                return true;
            case (DocHeading, DocHeading heading, Label label):
                Heading(heading, drawing, first, label);
                return true;
            case (DocItem { Checked: null }, DocItem { Checked: null } item, Grid { Count: 2 } row) when row[0] is Label text && row[1] is Label marker:
                row.Padding = Indent(item);
                Text(item.Runs, drawing, "Ink", reuse: text);
                (marker.Text, marker.FontSize, marker.LineHeight) = (Bullet(item), Look.Size, Look.Spacing);
                return true;
            default:
                return false;
        }
    }

    private static Thickness Indent(DocItem item) => new(4 + item.Depth * 22, 0, 0, 0);

    private static string Bullet(DocItem item) => item.Depth % 2 == 1 && item.Marker == "•" ? "–" : item.Marker;

    // ----- Texto -----

    private Label Text(IReadOnlyList<DocRun> runs, DocDrawing drawing, string color, double scale = 1, bool bold = false, double? spacing = null, Label? reuse = null)
    {
        var lineHeight = spacing ?? Look.Spacing;
        var label = reuse ?? new Label { LineHeight = lineHeight };
        label.FontSize = Look.Size * scale;
        if (reuse is not null && DeviceInfo.Platform != DevicePlatform.Android) label.LineHeight = lineHeight;
        label.SetThemeColor(Label.TextColorProperty, color);
        var piece = new TextPiece(label, owner, [.. runs.Select(run => (run.Text, (Action<Span, Func<string, Color>>)((span, resolve) => Style(span, run, resolve))))], reuse is null ? 0 : lineHeight);
        drawing.Pieces.Add(piece);
        piece.Paint();
        // Um link no meio da frase não tem lugar próprio para o foco: ele entra no menu de ações do parágrafo.
        var links = runs.Where(run => run.Link is not null).GroupBy(run => run.Link!).ToList();
        if (links.Count > 0 || reuse is not null)
            Accessible.SetActions(label, [.. links.Select(link => new AccessibleAction($"Abrir {string.Concat(link.Select(run => run.Text)).Trim()}", () => OpenLink(link.Key)))]);
        return label;

        void Style(Span span, DocRun run, Func<string, Color> resolve)
        {
            (span.FontFamily, span.FontAttributes) = Look.Face(bold || run.Style.HasFlag(DocStyle.Bold), run.Style.HasFlag(DocStyle.Italic));
            span.FontSize = label.FontSize;
            span.TextColor = resolve(color);
            if (run.Style.HasFlag(DocStyle.Strike)) span.TextDecorations = TextDecorations.Strikethrough;
            if (run.Style.HasFlag(DocStyle.Underline)) span.TextDecorations |= TextDecorations.Underline;
            if (run.Style.HasFlag(DocStyle.Code))
            {
                span.FontFamily = "JetBrainsMono";
                span.FontSize = label.FontSize - 2;
                span.TextColor = resolve("SyntaxNumber"); // cor, e não fundo: no Android o fundo pega a entrelinha toda
            }
            if (run.Link is not { } link) return;
            span.TextColor = resolve("AccentText");
            span.TextDecorations |= TextDecorations.Underline;
            span.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => OpenLink(link)) });
        }
    }

    private void OpenLink(string link)
    {
        if (LinkTapped is not null) LinkTapped.Invoke(link);
        else if (Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto") _ = Launcher.Default.OpenAsync(uri!);
    }

    private Label Heading(DocHeading heading, DocDrawing drawing, bool first, Label? reuse = null)
    {
        double[] scales = [1.7, 1.35, 1.15, 1.05, 1, 1];
        var label = Text(heading.Runs, drawing, heading.Level > 5 ? "InkSecondary" : "Ink", scales[heading.Level - 1], bold: true, spacing: 1.2, reuse);
        label.Margin = new Thickness(0, first ? 0 : heading.Level < 3 ? 14 : 8, 0, 0);
        SemanticProperties.SetHeadingLevel(label, (SemanticHeadingLevel)heading.Level);
        return label;
    }

    private Grid Item(DocItem item, DocDrawing drawing, string color)
    {
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 10, Padding = Indent(item) };
        var text = Text(item.Runs, drawing, color);
        grid.Add(text, 1);
        if (item.Checked is not null) Task(grid, text, item);
        else
        {
            var marker = new Label { Text = Bullet(item), FontFamily = "JakartaSemiBold", FontSize = Look.Size, LineHeight = Look.Spacing, MinimumWidthRequest = 14 };
            marker.SetThemeColor(Label.TextColorProperty, "AccentText");
            grid.Add(marker);
        }
        return grid;
    }

    // ----- Tarefas -----

    private void Task(Grid row, Label text, DocItem item)
    {
        var check = new MauiIcon { Icon = FluentIcons.Checkmark16, IconSize = 14, HeightRequest = 14, IconColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var box = new Border { WidthRequest = 22, HeightRequest = 22, Padding = 0, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 6 }, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 1, 0, 0), Content = check };
        row.Add(box);
        row.BackgroundColor = Colors.Transparent; // a linha inteira recebe o toque
        row.MinimumHeightRequest = DeviceInfo.Idiom == DeviceIdiom.Desktop ? 28 : 36;
        Accessible.SetRole(row, TouchRole.Check);
        Update();
        row.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _checks[item] = !IsDone(item);
                Update();
                Haptics.Tick();
                TaskChanged?.Invoke();
            }),
        });

        void Update()
        {
            var done = IsDone(item);
            check.IsVisible = done;
            box.SetThemeColor(VisualElement.BackgroundColorProperty, done ? "Accent" : "SurfaceOpaque");
            box.SetThemeBrush(Border.StrokeProperty, done ? "Accent" : "HairlineStrong");
            text.Opacity = done ? 0.62 : 1;
            SemanticProperties.SetDescription(row, string.Concat(text.FormattedText.Spans.Select(s => s.Text)));
            Accessible.SetIsOn(row, done);
        }
    }

    // ----- Citação e avisos -----

    private void Quote(DocQuote quote, VerticalStackLayout target, DocDrawing drawing)
    {
        var inner = new VerticalStackLayout { Spacing = 8 };
        if (quote.Kind is null)
        {
            var bar = new BoxView { WidthRequest = 3, CornerRadius = 1.5 };
            bar.SetThemeColor(BoxView.ColorProperty, "Accent");
            var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14 };
            grid.Add(bar);
            grid.Add(inner, 1);
            target.Add(grid);
            Render(quote.Blocks, inner, drawing, "InkSecondary");
            return;
        }

        var (title, glyph, color, tint) = quote.Kind switch
        {
            "TIP" => ("Dica", FluentIcons.Lightbulb24, "SuccessText", "SuccessTint"),
            "IMPORTANT" => ("Importante", FluentIcons.Important24, "AccentText", "AccentTint"),
            "WARNING" => ("Atenção", FluentIcons.Warning24, "WarningText", "WarningTint"),
            "CAUTION" => ("Cuidado", FluentIcons.ErrorCircle24, "DangerText", "DangerTint"),
            _ => ("Nota", FluentIcons.Info24, "InkSecondary", "InfoTint"),
        };
        var icon = new MauiIcon { Icon = glyph, IconSize = 20, HeightRequest = 20, VerticalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, color);
        var name = new Label { Text = title, FontFamily = "JakartaSemiBold", FontSize = Look.Size - 1, VerticalOptions = LayoutOptions.Center };
        name.SetThemeColor(Label.TextColorProperty, color);
        inner.Add(new HorizontalStackLayout { Spacing = 8, Children = { icon, name } });
        var frame = new Border { Padding = new Thickness(16, 14), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = inner };
        frame.SetThemeColor(VisualElement.BackgroundColorProperty, tint);
        target.Add(frame);
        Render(quote.Blocks, inner, drawing, "Ink");
    }

    // ----- Tabela, imagem e linha -----

    private Border Table(DocTable table, DocDrawing drawing)
    {
        var grid = new Grid();
        for (var c = 0; c < table.Columns.Count; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (var r = 0; r < table.Rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = Text(table.Rows[r][c], drawing, "Ink", 0.92, bold: r == 0, spacing: 1.3);
                cell.Padding = new Thickness(14, 10);
                cell.MaximumWidthRequest = 240;
                cell.HorizontalTextAlignment = table.Columns[c] switch { DocAlign.Center => TextAlignment.Center, DocAlign.End => TextAlignment.End, _ => TextAlignment.Start };
                cell.VerticalTextAlignment = TextAlignment.Center;
                // Linhas alternadas; o cabeçalho tem fundo próprio.
                if (r % 2 == 0)
                {
                    var fill = r == 0 ? "SurfaceAlt" : "FieldFill";
                    cell.SetThemeColor(VisualElement.BackgroundColorProperty, fill);
                    ((TextPiece)drawing.Pieces[^1]).Fill = fill;
                }
                grid.Add(cell, c, r);
            }
        }

        // Tabela estreita: a sobra é dividida entre as colunas, para ir até a borda.
        var scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = grid };
        double[]? natural = null;
        void Fill(object? sender, EventArgs e)
        {
            if (scroll.Width <= 0 || grid.Width <= 0) return;
            if (natural is null)
            {
                var cells = grid.Children.OfType<Label>().ToList();
                natural = [.. Enumerable.Range(0, table.Columns.Count).Select(c => cells.Where(l => Grid.GetColumn(l) == c).Max(l => l.Width))];
                foreach (var cell in cells) cell.MaximumWidthRequest = double.PositiveInfinity; // a coluna já tem largura; o fundo vai até a borda
            }
            var extra = Math.Max(0, (scroll.Width - natural.Sum()) / natural.Length);
            for (var c = 0; c < natural.Length; c++)
                if (Math.Abs(grid.ColumnDefinitions[c].Width.Value - natural[c] - extra) > 0.5 || !grid.ColumnDefinitions[c].Width.IsAbsolute)
                    grid.ColumnDefinitions[c].Width = natural[c] + extra;
        }
        scroll.SizeChanged += (s, e) => scroll.Dispatcher.Dispatch(() => Fill(s, e));

        // Colunas escondidas à direita: uma seta avisa e rola até elas.
        var chevron = new MauiIcon { Icon = FluentIcons.ChevronRight20, IconSize = 16, HeightRequest = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        chevron.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        var more = new Border { WidthRequest = 32, HeightRequest = 32, Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 16 }, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 4, 6, 0), IsVisible = false, Content = chevron };
        more.SetThemeColor(VisualElement.BackgroundColorProperty, "SurfaceOpaque");
        more.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");
        more.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = scroll.ScrollToAsync(scroll.ScrollX + scroll.Width * 0.7, 0, !ReducedMotion.IsOn)) });
        SemanticProperties.SetDescription(more, "Mostrar mais colunas");
        void Hint(object? sender, EventArgs e) => more.IsVisible = scroll.Width > 0 && grid.Width - scroll.ScrollX - scroll.Width > 4;
        scroll.Scrolled += Hint;
        grid.SizeChanged += Hint;
        scroll.SizeChanged += Hint;

        var frame = new Border { Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = new Grid { Children = { scroll, more } } };
        frame.SetThemeBrush(Border.StrokeProperty, "Hairline");
        frame.SetThemeColor(VisualElement.BackgroundColorProperty, "SurfaceOpaque");
        return frame;
    }

    private VerticalStackLayout Picture(DocImage image, DocDrawing drawing)
    {
        // A proporção vem do próprio arquivo quando ele está no documento; senão, 16:9.
        var ratio = 9d / 16;
        if (image.Data is { } data && SkiaSharp.SKBitmap.DecodeBounds(data) is { Width: > 0 } size) ratio = (double)size.Height / size.Width;
        var picture = new Image
        {
            Source = image.Data is { } bytes ? ImageSource.FromStream(() => new MemoryStream(bytes)) : image.Source,
            Aspect = Aspect.AspectFill,
        };
        SemanticProperties.SetDescription(picture, image.Description);
        var frame = new Border { Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = picture, HeightRequest = Width > 0 ? Math.Round(Width * ratio) : 180 };
        frame.SetThemeColor(VisualElement.BackgroundColorProperty, "SurfaceAlt");
        frame.SizeChanged += (_, _) =>
        {
            var height = Math.Round(frame.Width * ratio);
            if (frame.Width > 0 && Math.Abs(frame.HeightRequest - height) > 1) frame.HeightRequest = height;
        };
        var stack = new VerticalStackLayout { Spacing = 6, Children = { frame } };
        if (image.Description.Length > 0) stack.Add(Text([new DocRun(image.Description)], drawing, "InkSecondary", 0.82));
        return stack;
    }

    private static BoxView Rule()
    {
        var line = new BoxView { HeightRequest = 1, Margin = new Thickness(0, 10) };
        line.SetThemeColor(BoxView.ColorProperty, "HairlineStrong");
        return line;
    }
}
// /snippet:control.docrenderer
