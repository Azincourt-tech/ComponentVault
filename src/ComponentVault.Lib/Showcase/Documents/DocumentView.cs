using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.documentview
/// <summary>
/// Um documento dentro de uma tela, sem WebView: acompanha o tema, a fonte grande do sistema e o leitor de tela.
/// Monta tudo de uma vez, para textos curtos; um arquivo inteiro vai no <see cref="DocumentList"/>.
/// </summary>
public class DocumentView : ContentView
{
    public static readonly BindableProperty MarkdownProperty = BindableProperty.Create(
        nameof(Markdown), typeof(string), typeof(DocumentView), null,
        propertyChanged: (b, _, n) => ((DocumentView)b).Show(MarkdownReader.Read((string?)n)));

    private const int BlockLimit = 100; // por vez

    private readonly VerticalStackLayout _root = new() { Spacing = 12 };
    private readonly DocRenderer _renderer;
    private DocDrawing _drawing = new();
    private IReadOnlyList<DocBlock> _blocks = [];
    private int _shown;

    public DocumentView()
    {
        _renderer = new DocRenderer(this);
        _renderer.TaskChanged += () =>
        {
            var tasks = DocText.Tasks(_blocks).ToList();
            TasksChanged?.Invoke(this, (tasks.Count(_renderer.IsDone), tasks.Count));
        };
        Content = _root;
        Loaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; ThemeColors.PaletteChanged += OnPaletteChanged; };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public string? Markdown { get => (string?)GetValue(MarkdownProperty); set => SetValue(MarkdownProperty, value); }

    /// <summary>Um link foi tocado. Sem ninguém ouvindo, endereços da web abrem no navegador.</summary>
    public event Action<string>? LinkTapped { add => _renderer.LinkTapped += value; remove => _renderer.LinkTapped -= value; }

    /// <summary>Uma tarefa foi marcada ou desmarcada: quantas estão feitas e o total.</summary>
    public event EventHandler<(int Done, int Total)>? TasksChanged;

    public void Show(IReadOnlyList<DocBlock> blocks, DocLook? look = null)
    {
        _blocks = blocks;
        _renderer.Look = look ?? _renderer.Look;
        _drawing = new DocDrawing();
        _root.Clear();
        _shown = 0;
        ShowMore();
    }

    private void ShowMore()
    {
        if (_shown > 0) _root.RemoveAt(_root.Count - 1); // o botão de continuar
        var part = _blocks.Skip(_shown).Take(BlockLimit).ToList();
        _renderer.Render(part, _root, _drawing, first: _shown == 0);
        _shown += part.Count;
        if (_shown >= _blocks.Count) return;
        var more = new Button { Text = "Continuar o documento", HorizontalOptions = LayoutOptions.Start };
        if (Application.Current!.Resources.TryGetValue("SecondaryButton", out var style)) more.Style = (Style)style;
        more.Clicked += (_, _) => ShowMore();
        _root.Add(more);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        // O bloco de código se repinta sozinho.
        foreach (var piece in _drawing.Pieces.OfType<TextPiece>()) piece.Paint();
    }
}
// /snippet:control.documentview
