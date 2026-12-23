using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.documentview
/// <summary>
/// Desenha os blocos de um documento com controles do próprio MAUI, sem WebView: cada parágrafo é um Label,
/// a tabela é um Grid que rola para os lados e o código é um <see cref="CodeBlock"/>. Por isso acompanha o
/// tema, a fonte grande do sistema e o leitor de tela.
/// </summary>
public class DocumentView : ContentView
{
    public static readonly BindableProperty MarkdownProperty = BindableProperty.Create(
        nameof(Markdown), typeof(string), typeof(DocumentView), null,
        propertyChanged: (b, _, n) => ((DocumentView)b).Show(MarkdownReader.Read((string?)n)));

    private const int BlockLimit = 100; // por vez
    private const int MostBlocks = 1500; // até onde o sumário monta

    private readonly VerticalStackLayout _root = new() { Spacing = 12 };
    private readonly List<object> _pieces = []; // TextPiece ou CodeBlock, na ordem do documento
    private readonly List<(DocHeading Heading, View View)> _headings = [];
    private IReadOnlyList<DocBlock> _blocks = [];
    private DocLook _look = new();
    private int _shown;

    public DocumentView()
    {
        Content = _root;
        Loaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; ThemeColors.PaletteChanged += OnPaletteChanged; };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public string? Markdown { get => (string?)GetValue(MarkdownProperty); set => SetValue(MarkdownProperty, value); }

    public IReadOnlyList<(DocHeading Heading, View View)> Headings => _headings;

    public IReadOnlyList<TextPiece> Pieces => [.. _pieces.SelectMany(p => p is CodeBlock code ? code.Pieces : [(TextPiece)p])];

    /// <summary>Um link foi tocado. Sem ninguém ouvindo, endereços da web abrem no navegador.</summary>
    public event EventHandler<string>? LinkTapped;

    /// <summary>Uma tarefa foi marcada ou desmarcada: quantas estão feitas e o total.</summary>
    public event EventHandler<(int Done, int Total)>? TasksChanged;

    public void Show(IReadOnlyList<DocBlock> blocks, DocLook? look = null)
    {
        _blocks = blocks;
        _look = look ?? _look;
        _root.Clear();
        _pieces.Clear();
        _headings.Clear();
        _tasks.Clear();
        _shown = 0;
        ShowUntil(BlockLimit);
    }

    /// <summary>Tudo o que há no documento está montado.</summary>
    public bool IsComplete => _shown >= _blocks.Count;

    /// <summary>Um documento muito longo aparece em partes. Monta o resto, até 1.500 blocos, para o sumário.</summary>
    public void ShowAll() => ShowUntil(MostBlocks);

    /// <summary>Todo o texto, inclusive o que ainda não está montado.</summary>
    public string PlainText => DocText.Plain(_blocks);

    /// <summary>Acrescenta mais uma parte. Falso quando não há mais o que mostrar.</summary>
    public bool ShowMore()
    {
        if (IsComplete) return false;
        ShowUntil(_shown + BlockLimit);
        return true;
    }

    private void ShowUntil(int count)
    {
        if (IsComplete || count <= _shown) return;
        if (_shown > 0) _root.RemoveAt(_root.Count - 1); // o botão de continuar
        var part = _blocks.Skip(_shown).Take(count - _shown).ToList();
        _shown += part.Count;
        Render(part, _root, "Ink");
        if (IsComplete) return;
        var more = new Button { Text = "Continuar o documento", HorizontalOptions = LayoutOptions.Start };
        if (Application.Current!.Resources.TryGetValue("SecondaryButton", out var style)) more.Style = (Style)style;
        more.Clicked += (_, _) => ShowUntil(_shown + BlockLimit);
        _root.Add(more);
    }

    private void Render(IReadOnlyList<DocBlock> blocks, VerticalStackLayout target, string color)
    {
        for (var i = 0; i < blocks.Count; i++)
        {
            View? view = blocks[i] switch
            {
                DocHeading heading => Heading(heading),
                DocParagraph paragraph => Text(paragraph.Runs, color),
                DocItem item => Item(item, color),
                DocTable table => Table(table),
                DocImage image => Picture(image),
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
                _pieces.Add(block);
                block.Show(code.Text, code.Language, _look.Size - 3);
            }
            else if (blocks[i] is DocQuote quote) Quote(quote, target);
        }
    }

    // ----- Texto -----

    private Label Text(IReadOnlyList<DocRun> runs, string color, double scale = 1, bool bold = false, double? spacing = null)
    {
        var label = new Label { FontSize = _look.Size * scale, LineHeight = spacing ?? _look.Spacing };
        label.SetThemeColor(Label.TextColorProperty, color);
        var piece = new TextPiece(label, this, [.. runs.Select(run => (run.Text, (Action<Span, Func<string, Color>>)((span, resolve) => Style(span, run, resolve))))]);
        _pieces.Add(piece);
        piece.Paint();
        return label;

        void Style(Span span, DocRun run, Func<string, Color> resolve)
        {
            (span.FontFamily, span.FontAttributes) = _look.Face(bold || run.Style.HasFlag(DocStyle.Bold), run.Style.HasFlag(DocStyle.Italic));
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
        if (LinkTapped is not null) LinkTapped.Invoke(this, link);
        else if (Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto") _ = Launcher.Default.OpenAsync(uri!);
    }

    private Label Heading(DocHeading heading)
    {
        double[] scales = [1.7, 1.35, 1.15, 1.05, 1, 1];
        var label = Text(heading.Runs, heading.Level > 5 ? "InkSecondary" : "Ink", scales[heading.Level - 1], bold: true, spacing: 1.2);
        label.Margin = new Thickness(0, _root.Count == 0 ? 0 : heading.Level < 3 ? 14 : 8, 0, 0);
        SemanticProperties.SetHeadingLevel(label, (SemanticHeadingLevel)heading.Level);
        _headings.Add((heading, label));
        return label;
    }

    private Grid Item(DocItem item, string color)
    {
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 10, Padding = new Thickness(4 + item.Depth * 22, 0, 0, 0) };
        var text = Text(item.Runs, color);
        grid.Add(text, 1);
        if (item.Checked is { } done) Task(grid, text, done);
        else
        {
            var marker = new Label { Text = item.Depth % 2 == 1 && item.Marker == "•" ? "–" : item.Marker, FontFamily = "JakartaSemiBold", FontSize = _look.Size, LineHeight = _look.Spacing, MinimumWidthRequest = 14 };
            marker.SetThemeColor(Label.TextColorProperty, "AccentText");
            grid.Add(marker);
        }
        return grid;
    }

    // ----- Tarefas -----

    private readonly List<Func<bool>> _tasks = [];

    private void Task(Grid row, Label text, bool done)
    {
        var check = new MauiIcon { Icon = FluentIcons.Checkmark16, IconSize = 14, HeightRequest = 14, IconColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var box = new Border { WidthRequest = 22, HeightRequest = 22, Padding = 0, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 6 }, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 1, 0, 0), Content = check };
        row.Add(box);
        row.BackgroundColor = Colors.Transparent; // a linha inteira recebe o toque
        row.MinimumHeightRequest = DeviceInfo.Idiom == DeviceIdiom.Desktop ? 28 : 36;
        _tasks.Add(() => done);
        Update();
        row.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                done = !done;
                Update();
                Haptics.Tick();
                TasksChanged?.Invoke(this, (_tasks.Count(t => t()), _tasks.Count));
            }),
        });

        void Update()
        {
            check.IsVisible = done;
            box.SetThemeColor(BackgroundColorProperty, done ? "Accent" : "SurfaceOpaque");
            box.SetThemeBrush(Border.StrokeProperty, done ? "Accent" : "HairlineStrong");
            text.Opacity = done ? 0.62 : 1;
            SemanticProperties.SetDescription(row, $"{string.Concat(text.FormattedText.Spans.Select(s => s.Text))}, {(done ? "feito" : "a fazer")}");
        }
    }

    // ----- Citação e avisos -----

    private void Quote(DocQuote quote, VerticalStackLayout target)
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
            Render(quote.Blocks, inner, "InkSecondary");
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
        var name = new Label { Text = title, FontFamily = "JakartaSemiBold", FontSize = _look.Size - 1, VerticalOptions = LayoutOptions.Center };
        name.SetThemeColor(Label.TextColorProperty, color);
        inner.Add(new HorizontalStackLayout { Spacing = 8, Children = { icon, name } });
        var frame = new Border { Padding = new Thickness(16, 14), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = inner };
        frame.SetThemeColor(BackgroundColorProperty, tint);
        target.Add(frame);
        Render(quote.Blocks, inner, "Ink");
    }

    // ----- Tabela, imagem e linha -----

    private Border Table(DocTable table)
    {
        var grid = new Grid();
        for (var c = 0; c < table.Columns.Count; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (var r = 0; r < table.Rows.Count; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < table.Columns.Count; c++)
            {
                var cell = Text(table.Rows[r][c], "Ink", 0.92, bold: r == 0, spacing: 1.3);
                cell.Padding = new Thickness(14, 10);
                cell.MaximumWidthRequest = 240;
                cell.HorizontalTextAlignment = table.Columns[c] switch { DocAlign.Center => TextAlignment.Center, DocAlign.End => TextAlignment.End, _ => TextAlignment.Start };
                cell.VerticalTextAlignment = TextAlignment.Center;
                // Linhas alternadas; o cabeçalho tem fundo próprio.
                if (r % 2 == 0) cell.SetThemeColor(BackgroundColorProperty, r == 0 ? "SurfaceAlt" : "FieldFill");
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
        scroll.SizeChanged += (s, e) => Dispatcher.Dispatch(() => Fill(s, e));

        // Colunas escondidas à direita: uma seta avisa e rola até elas.
        var chevron = new MauiIcon { Icon = FluentIcons.ChevronRight20, IconSize = 16, HeightRequest = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        chevron.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        var more = new Border { WidthRequest = 32, HeightRequest = 32, Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 16 }, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 4, 6, 0), IsVisible = false, Content = chevron };
        more.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        more.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");
        more.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = scroll.ScrollToAsync(scroll.ScrollX + scroll.Width * 0.7, 0, !ReducedMotion.IsOn)) });
        SemanticProperties.SetDescription(more, "Mostrar mais colunas");
        void Hint(object? sender, EventArgs e) => more.IsVisible = scroll.Width > 0 && grid.Width - scroll.ScrollX - scroll.Width > 4;
        scroll.Scrolled += Hint;
        grid.SizeChanged += Hint;
        scroll.SizeChanged += Hint;

        var frame = new Border { Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = new Grid { Children = { scroll, more } } };
        frame.SetThemeBrush(Border.StrokeProperty, "Hairline");
        frame.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        return frame;
    }

    private VerticalStackLayout Picture(DocImage image)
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
        var frame = new Border { Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = picture, HeightRequest = 180 };
        frame.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        frame.SizeChanged += (_, _) =>
        {
            var height = Math.Round(frame.Width * ratio);
            if (frame.Width > 0 && Math.Abs(frame.HeightRequest - height) > 1) frame.HeightRequest = height;
        };
        var stack = new VerticalStackLayout { Spacing = 6, Children = { frame } };
        if (image.Description.Length > 0) stack.Add(Text([new DocRun(image.Description)], "InkSecondary", 0.82));
        return stack;
    }

    private static BoxView Rule()
    {
        var line = new BoxView { HeightRequest = 1, Margin = new Thickness(0, 10) };
        line.SetThemeColor(BoxView.ColorProperty, "HairlineStrong");
        return line;
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        // O bloco de código se repinta sozinho.
        foreach (var piece in _pieces.OfType<TextPiece>()) piece.Paint();
    }
}
// /snippet:control.documentview
