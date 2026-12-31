using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.codeblock
/// <summary>
/// Código com cores, números de linha, quebra opcional e copiar. Sem quebra, os números ficam parados e só o
/// código rola para os lados. Um arquivo longo aparece em partes, com "Mostrar mais".
/// </summary>
public class CodeBlock : ContentView
{
    private const int Part = DocText.CodePart; // linhas por Label: a busca e a rolagem acertam o lugar, e montar fica leve

    private readonly VerticalStackLayout _body = new();
    private readonly Label _name = new() { FontFamily = "JakartaMedium", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Grid _header;
    private readonly Border _frame;
    private readonly List<TextPiece> _pieces = [];
    private readonly MauiIcon _copyIcon = Icon(FluentIcons.Copy20);
    private readonly MauiIcon _wrapIcon = Icon(FluentIcons.TextWrap20);
    private string _code = "";
    private string _language = "";
    private double _size = 13;
    private int _limit;
    private int _total;
    private int _shown;
    private VerticalStackLayout _numbers = [];
    private VerticalStackLayout _rows = [];
    private Grid _wrapped = [];
    private Button? _more;
    private bool _wrap;

    public CodeBlock()
    {
        _name.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        _header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], Padding = new Thickness(16, 2, 4, 2) };
        _header.Add(_name);
        _header.Add(Button(_wrapIcon, "Quebrar linhas longas", () => WrapLines = !WrapLines), 1);
        _header.Add(Button(_copyIcon, "Copiar código", () => _ = CopyAsync()), 2);

        _frame = new Border
        {
            Padding = 0,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = new VerticalStackLayout { Children = { _header, _body } },
        };
        _frame.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        _frame.SetThemeBrush(Border.StrokeProperty, "Hairline");
        Content = _frame;
        Loaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; ThemeColors.PaletteChanged += OnPaletteChanged; };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public bool ShowLineNumbers { get; init; } = true;

    /// <summary>Linhas que aparecem de início e a cada "Mostrar mais".</summary>
    public int LineLimit { get; init; } = 200;

    public IReadOnlyList<TextPiece> Pieces => _pieces;

    public bool WrapLines
    {
        get => _wrap;
        set { _wrap = value; Build(); }
    }

    /// <summary>O código foi montado de novo: quem busca precisa procurar outra vez.</summary>
    public event EventHandler? PiecesChanged;

    /// <summary>Quem está lendo pediu mais linhas.</summary>
    public event EventHandler? Grown;

    /// <summary>Até quantas linhas podem aparecer agora.</summary>
    public int VisibleLines => _limit;

    /// <param name="lines">Linhas de início, para voltar a um código que já estava aberto; 0 usa LineLimit.</param>
    public void Show(string code, string language, double size = 13, int lines = 0, bool wrap = false)
    {
        _wrap = wrap;
        _code = DocText.Code(code);
        _language = language;
        _size = size;
        _limit = Math.Max(LineLimit, lines);
        _total = _code.AsSpan().Count((char)10) + 1;
        _name.Text = CodeColors.Name(language);
        Build();
    }

    /// <summary>Tudo o que há no arquivo está montado.</summary>
    public bool IsComplete => _total <= _limit;

    /// <summary>Todo o código, inclusive o que ainda não está montado.</summary>
    public string Code => _code;

    /// <summary>Acrescenta mais uma parte. Falso quando não há mais o que mostrar.</summary>
    public bool ShowMore()
    {
        if (IsComplete) return false;
        _limit += LineLimit;
        Append();
        return true;
    }

    private void Build()
    {
        _wrapIcon.SetThemeColor(MauiIcon.IconColorProperty, _wrap ? "AccentText" : "InkSecondary");
        _body.Clear();
        _pieces.Clear();

        _shown = 0;
        _more = null;
        if (_wrap)
        {
            _wrapped = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 16, Padding = new Thickness(16, 10, 12, 14) };
            _body.Add(_wrapped);
        }
        else
        {
            // No Android, a primeira linha de um Label não leva a entrelinha: o espaço entre as partes repõe.
            var gap = DeviceInfo.Platform == DevicePlatform.Android ? _size * 0.58 : 0;
            _numbers = new VerticalStackLayout { Padding = new Thickness(16, 10, 0, 14), Spacing = gap };
            _rows = new VerticalStackLayout { Padding = new Thickness(16, 10, 24, 14), Spacing = gap };
            var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
            if (ShowLineNumbers) grid.Add(_numbers);
            grid.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = _rows }, 1);
            _body.Add(grid);
        }
        Append();
        PiecesChanged?.Invoke(this, EventArgs.Empty);
    }

    // Acrescenta as linhas que faltam até o limite, sem refazer as que já estão na tela.
    private void Append()
    {
        var lines = Lines();
        var to = Math.Min(lines.Count, _limit);
        var digits = _total.ToString().Length;
        if (_wrap) Wrapped(lines, to, digits);
        else Scrolling(lines, to, digits);
        _shown = to;

        if (_more is not null) _body.Remove(_more);
        _more = null;
        if (IsComplete) return;
        _more = new Button { Text = $"Mostrar mais ({_total - _shown} linhas)", Margin = new Thickness(12, 0, 12, 12), HorizontalOptions = LayoutOptions.Start };
        if (Application.Current!.Resources.TryGetValue("SecondaryButtonSmall", out var style)) _more.Style = (Style)style;
        _more.Clicked += (_, _) => { ShowMore(); Grown?.Invoke(this, EventArgs.Empty); };
        _body.Add(_more);
    }

    // Um só Label de números e outro de código por parte, com a mesma letra e entrelinha: ficam alinhados.
    private void Scrolling(List<List<(string Text, CodeKind Kind)>> lines, int end, int digits)
    {
        for (var from = _shown; from < end; from += Part)
        {
            var to = Math.Min(from + Part, end);
            // Sem NoWrap: no Android ele deixa o Label com uma linha só. Dentro da rolagem horizontal, nada quebra.
            _numbers.Add(Number(string.Join('\n', Enumerable.Range(from + 1, to - from).Select(n => n.ToString().PadLeft(digits)))));
            var label = CodeLabel();
            var parts = new List<(string, CodeKind)>();
            for (var i = from; i < to; i++)
            {
                // Linha vazia leva um espaço: sem trecho nela, a altura sai menor e os números desalinham.
                if (lines[i].Count == 0) parts.Add((" ", CodeKind.Plain));
                parts.AddRange(lines[i]);
                if (i < to - 1) parts.Add(("\n", CodeKind.Plain));
            }
            Add(label, parts);
            _rows.Add(label); // já com o texto: trocar o texto de um Label na tela custa bem mais
        }
    }

    // Com quebra, cada linha do arquivo é uma linha da grade: o número fica ao lado do começo dela.
    private void Wrapped(List<List<(string Text, CodeKind Kind)>> lines, int end, int digits)
    {
        for (var i = _shown; i < end; i++)
        {
            _wrapped.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            if (ShowLineNumbers) _wrapped.Add(Number((i + 1).ToString().PadLeft(digits)), 0, i);
            var label = CodeLabel();
            Add(label, lines[i].Count == 0 ? [(" ", CodeKind.Plain)] : lines[i]);
            _wrapped.Add(label, 1, i);
        }
    }

    private void Add(Label label, IEnumerable<(string Text, CodeKind Kind)> parts)
    {
        var piece = new TextPiece(label, this, [.. parts.Select(p => (p.Text, (Action<Span, Func<string, Color>>)((span, color) =>
        {
            span.TextColor = color($"Syntax{p.Kind}");
            if (p.Kind == CodeKind.Comment) span.FontAttributes = FontAttributes.Italic;
        })))]);
        _pieces.Add(piece);
        piece.Paint();
    }

    // Só separa as cores das linhas que vão aparecer. Um comentário de várias linhas é um trecho só: aqui
    // ele é cortado nas quebras.
    private List<List<(string Text, CodeKind Kind)>> Lines()
    {
        var end = _code.Length;
        for (int at = -1, n = 0; !IsComplete && n < _limit; n++) end = at = _code.IndexOf((char)10, at + 1);

        var lines = new List<List<(string, CodeKind)>> { new() };
        foreach (var (text, kind) in CodeColors.Split(_code[..end], _language))
        {
            var rows = text.Split('\n');
            for (var i = 0; i < rows.Length; i++)
            {
                if (i > 0) lines.Add([]);
                if (rows[i].Length > 0) lines[^1].Add((rows[i], kind));
            }
        }
        return lines;
    }

    private Label CodeLabel() =>
        new() { FontFamily = "JetBrainsMono", FontSize = _size, LineHeight = 1.5 };

    private Label Number(string text)
    {
        var label = CodeLabel();
        // Num Span, como o código: a entrelinha do Label e a do trecho não dão a mesma altura no Android.
        var span = new Span { Text = text, LineHeight = LineSpacing.ForSpan(TextPiece.TakeLineHeight(label), label.FontFamily) };
        span.SetThemeColor(Span.TextColorProperty, "InkTertiary");
        label.FormattedText = new FormattedString { Spans = { span } };
        label.HorizontalTextAlignment = TextAlignment.End;
        AutomationProperties.SetIsInAccessibleTree(label, false);
        return label;
    }

    private async Task CopyAsync()
    {
        await Clipboard.Default.SetTextAsync(_code);
        SemanticScreenReader.Announce("Código copiado");
        _copyIcon.Icon = FluentIcons.Checkmark20;
        await Task.Delay(1600);
        _copyIcon.Icon = FluentIcons.Copy20;
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Repaint();

    public void Repaint()
    {
        foreach (var piece in _pieces) piece.Paint();
    }

    private static MauiIcon Icon(FluentIcons icon)
    {
        var view = new MauiIcon { Icon = icon, IconSize = 18, HeightRequest = 18, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        view.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        return view;
    }

    private static Border Button(View icon, string description, Action action)
    {
        var button = new Border { WidthRequest = 44, HeightRequest = 44, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 22 }, BackgroundColor = Colors.Transparent, Content = icon };
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(action) });
        Motion.SetPress(button, true);
        SemanticProperties.SetDescription(button, description);
        return button;
    }
}
// /snippet:control.codeblock
