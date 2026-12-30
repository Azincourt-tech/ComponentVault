using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Showcase.Images;
using ComponentVault.Lib.Showcase.PdfViewers;
using ComponentVault.Lib.Showcase.Segmented;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.documentreader
/// <summary>
/// Leitor em tela cheia para o tipo do arquivo: Markdown e Word formatados, código com cores, JSON em árvore,
/// planilha que ordena, registro com filtro e imagem com zoom. Tem busca, sumário, letra e papel ajustáveis,
/// leitura em voz alta e volta ao ponto em que a pessoa parou. O PDF vai para o <see cref="PdfReaderPage"/>.
/// </summary>
public partial class DocumentReaderPage : ContentPage
{
    private readonly DocumentFile _file;
    private readonly Grid _content = new() { MaximumWidthRequest = 760 };
    private readonly ScrollView _scroll;
    private readonly Grid _root;
    private readonly Grid _top;
    private readonly Grid _progress = new() { HeightRequest = 3, VerticalOptions = LayoutOptions.End, AnchorX = 0, ScaleX = 0 };
    private readonly string _placeKey;
    private DocLook _look = DocLook.Load();
    private Func<IReadOnlyList<TextPiece>> _pieces = () => [];
    private Func<bool> _showMore = () => false; // monta mais uma parte; falso quando acabou
    private Func<bool> _isComplete = () => true; // tudo o que há no arquivo está montado
    private Func<string> _allText = () => ""; // o texto inteiro, para contar os resultados sem montar tudo
    private Action? _openTree; // a busca abre a árvore do JSON inteira
    private DocumentList? _document; // Markdown, Word e texto; o resto fica na rolagem comum
    private CsvTable? _table;
    private bool _source;
    private bool _closing;

    private DocumentReaderPage(DocumentFile file)
    {
        _file = file;
        _placeKey = $"doc.place.{file.Name}";
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);
        Resources = _look.Colors();
        this.SetThemeColor(BackgroundColorProperty, "Ground");

        // As barras do sistema somem; o conteúdo desvia da câmera e do teclado.
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.All);
        _scroll = new ScrollView { Content = _content };
        _scroll.Scrolled += (_, _) => OnScrolled();
        _progress.SetThemeColor(BackgroundColorProperty, "Accent");
        _top = BuildTop();
        _root = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        _root.Add(_top);
        _root.Add(_scroll, 0, 1);
        Content = _root;
        SizeChanged += (_, _) => { if (!_closing) Immersive.Set(true); }; // girar traz as barras de volta
        Loaded += async (_, _) =>
        {
            Build();
            await Task.Delay(80); // a rolagem só aceita o destino depois de medir o conteúdo
            var place = Preferences.Default.Get(_placeKey, 0d);
            if (place is > 0 and < 0.99) await ReturnToAsync(place);
        };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
        ThemeColors.PaletteChanged += OnPaletteChanged;
    }

    /// <summary>Abre o arquivo no leitor certo para ele. Erros de leitura chegam a quem chamou.</summary>
    public static async Task OpenAsync(INavigation navigation, string path)
    {
        var file = await DocumentFile.OpenAsync(path);
        Page page;
        if (file.Kind == DocumentKind.Pdf)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var reading = new PdfReading(name);
            var pages = await PdfPages.OpenAsync(path);
            var reader = new PdfReaderPage(pages, name, reading, new PdfReaderOptions { Start = reading.Page });
            reader.Closed += (_, _) => pages.Dispose();
            page = reader;
        }
        else page = new DocumentReaderPage(file);
        await Modal.PushAsync(navigation, page);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Immersive.Set(true);
        DeviceDisplay.Current.KeepScreenOn = true;
    }

    protected override void OnDisappearing()
    {
        DeviceDisplay.Current.KeepScreenOn = false;
        StopReading();
        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        // O voltar fecha primeiro o que estiver aberto por cima.
        if (!CloseOverlay() && !CloseSearch()) _ = CloseAsync();
        return true;
    }

    // ----- Conteúdo -----

    private bool HasSource => _file.Kind is DocumentKind.Markdown or DocumentKind.Json or DocumentKind.Table;

    private bool HasText => _file.Text.Length > 0;

    private void Build()
    {
        StopReading();
        ClearHits();
        if (_document is not null) _root.Remove(_document);
        _scroll.IsVisible = true;
        _content.Clear();
        _content.Padding = new Thickness(20, 20, 20, 48);
        _document = null;
        _table = null;
        _openTree = null;
        _pieces = () => [];
        _showMore = () => false;
        _isComplete = () => true;

        var kind = _source ? DocumentKind.Code : _file.Kind;
        try { Fill(kind); }
        catch (System.Text.Json.JsonException error)
        {
            // JSON com erro: mostra o texto como está e diz em que linha parou.
            _content.Clear();
            Fill(DocumentKind.Code, $"O JSON tem um erro{(error.LineNumber is { } line ? $" perto da linha {line + 1}" : "")}. Aqui vai o texto como está.");
        }
        _outlineButton.IsVisible = _document is { Headings.Count: > 1 };
        OnScrolled();
    }

    private void Fill(DocumentKind kind, string? notice = null)
    {
        var stack = new VerticalStackLayout { Spacing = 16 };
        _content.Add(stack);
        if (_file.Truncated) notice = "Arquivo muito grande: só o começo aparece aqui.";
        if (notice is not null) stack.Add(Notice(notice));

        switch (kind)
        {
            case DocumentKind.Markdown or DocumentKind.Word or DocumentKind.Text:
                // No texto simples, cada linha vazia separa um parágrafo e as quebras são mantidas.
                var blocks = kind != DocumentKind.Text ? _file.Blocks
                    : [.. _file.Text.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Select(p => new DocParagraph([new DocRun(p.Trim('\n'))]))];
                if (notice is not null) blocks = [new DocQuote("WARNING", [new DocParagraph([new DocRun(notice)])]), .. blocks];
                var document = _document = new DocumentList(blocks, _look);
                document.LinkTapped += link => _ = FollowAsync(link);
                document.Scrolled += (_, _) => OnScrolled();
                document.SizeChanged += (_, _) => Dispatcher.Dispatch(OnScrolled);
                _scroll.IsVisible = false; // a lista rola sozinha: dentro de outra rolagem, montaria tudo
                _root.Insert(0, document);
                Grid.SetRow(document, 1);
                break;
            case DocumentKind.Code:
                var code = new CodeBlock();
                stack.Add(code);
                code.Show(_file.Text, _file.Extension, _look.Size - 3);
                _pieces = () => code.Pieces;
                (_showMore, _isComplete, _allText) = (code.ShowMore, () => code.IsComplete, () => code.Code);
                code.PiecesChanged += (_, _) => SearchAgain();
                break;
            case DocumentKind.Log:
                var log = new LogView();
                stack.Add(log);
                log.Show(_file.Text, _look.Size - 4);
                log.Code.PiecesChanged += (_, _) => SearchAgain();
                _pieces = () => log.Code.Pieces;
                (_showMore, _isComplete, _allText) = (log.Code.ShowMore, () => log.Code.IsComplete, () => log.Code.Code);
                break;
            case DocumentKind.Json:
                var tree = new JsonTree();
                stack.Add(Framed(tree));
                tree.Show(_file.Text, 2, _look.Size - 2);
                _pieces = () => tree.Pieces;
                _openTree = () => tree.SetAll(true);
                break;
            case DocumentKind.Table:
                _table = new CsvTable();
                stack.Add(Framed(_table));
                _table.Show(_file.Text);
                if (_table.RowCount > CsvTable.RowLimit) stack.Insert(0, Notice($"São {_table.RowCount} linhas; aparecem as primeiras {CsvTable.RowLimit}. A busca olha todas."));
                break;
            case DocumentKind.Image:
                _content.Padding = 0;
                _content.MaximumWidthRequest = double.PositiveInfinity;
                _content.Clear();
                var picture = new ZoomImage { Source = ImageSource.FromFile(_file.FilePath), HeightRequest = Math.Max(240, _scroll.Height) };
                SemanticProperties.SetDescription(picture, _file.Name);
                _content.Add(picture);
                break;
            default:
                stack.Add(Unknown());
                break;
        }
    }

    private static Border Framed(View content)
    {
        var frame = new Border { Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = content };
        frame.SetThemeBrush(Border.StrokeProperty, "Hairline");
        frame.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        return frame;
    }

    private static Border Notice(string text)
    {
        var label = Text(text, "Ink", 14);
        label.LineBreakMode = LineBreakMode.WordWrap;
        var frame = new Border { Padding = new Thickness(14, 12), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Content = label };
        frame.SetThemeColor(BackgroundColorProperty, "WarningTint");
        return frame;
    }

    // Tipo que o leitor não conhece: diz o que é e oferece o próximo passo.
    private VerticalStackLayout Unknown()
    {
        var icon = Icon(_file.Icon, 48);
        var open = new Button { Text = "Abrir em outro app", HorizontalOptions = LayoutOptions.Center };
        if (Application.Current!.Resources.TryGetValue("PrimaryButton", out var style)) open.Style = (Style)style;
        open.Clicked += (_, _) => _ = RunAsync("Abrir em outro app", OpenElsewhereAsync);
        var name = Text(_file.Name, "Ink", 18, "JakartaSemiBold");
        var details = Text($"{_file.Details}\nEste tipo de arquivo não tem prévia aqui.", "InkSecondary", 14);
        details.LineBreakMode = LineBreakMode.WordWrap;
        name.HorizontalTextAlignment = details.HorizontalTextAlignment = TextAlignment.Center;
        return new VerticalStackLayout { Spacing = 14, Padding = new Thickness(0, 72, 0, 0), Children = { icon, name, details, open } };
    }

    // ----- Rolagem, links e fechar -----

    private double Range => Math.Max(1, _content.Height - _scroll.Height);

    private void OnScrolled()
    {
        if (_closing) return;
        if (_document is { } document) { _progress.ScaleX = document.Progress; return; }
        var place = Math.Clamp(_scroll.ScrollY / Range, 0, 1);
        _progress.ScaleX = _content.Height > _scroll.Height + 1 ? place : 0;
    }

    // Onde a leitura está, de 0 a 1; 1 é o fim, e quem terminou volta a abrir do começo.
    private double Place => _document is { } document ? document.IsAtEnd ? 1 : document.Place
        : _content.Height > _scroll.Height + 1 ? Math.Clamp(_scroll.ScrollY / Range, 0, 1) : 0;

    private Task ReturnToAsync(double place) => _document?.ReturnToAsync(place) ?? _scroll.ScrollToAsync(0, place * Range, false);

    // Posição de um elemento dentro do conteúdo que rola.
    private double Top(VisualElement view)
    {
        double y = 0;
        for (Element? e = view; e is VisualElement v && e != _scroll; e = e.Parent) y += v.Y;
        return y;
    }

    private Task ScrollToAsync(double y) => _scroll.ScrollToAsync(0, Math.Clamp(y, 0, Range), !ReducedMotion.IsOn);

    // Endereço da web abre no navegador, depois de mostrar para onde vai; #titulo rola até o título.
    private async Task FollowAsync(string link)
    {
        if (link.StartsWith('#') && _document is { } document)
        {
            var target = document.Headings.FirstOrDefault(h => Slug(DocText.Plain(h.Heading.Runs)) == Slug(Uri.UnescapeDataString(link[1..])));
            if (target.Heading is not null) await document.GoToBlockAsync(target.Block);
            return;
        }
        if (Uri.TryCreate(link, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto"
            && await DisplayAlertAsync("Abrir link?", link, "Abrir", "Cancelar"))
            await Launcher.Default.OpenAsync(uri!);
        Immersive.Set(true);
    }

    private static string Slug(string title) => string.Concat(title.ToLowerInvariant().Replace(' ', '-').Where(c => char.IsLetterOrDigit(c) || c is '-' or '_'));

    private async Task CloseAsync()
    {
        if (_closing) return;
        Preferences.Default.Set(_placeKey, Place);
        _closing = true;
        StopReading();
        Immersive.Set(false);
        await Navigation.PopModalAsync(false);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Dispatcher.Dispatch(ApplyLook);

    // ----- Peças -----

    private readonly Border _outlineButton = Round(Icon(FluentIcons.AppsList24), "Sumário");

    private Grid BuildTop()
    {
        var name = Text(_file.Name, "Ink", 16, "JakartaSemiBold");
        var bar = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container), Padding = new Thickness(8, 8, 8, 10), ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 4 };
        bar.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        var actions = new HorizontalStackLayout();
        OnTap(_outlineButton, OpenOutline);
        _outlineButton.IsVisible = false;
        actions.Add(_outlineButton);
        if (HasText)
        {
            actions.Add(OnTap(Round(Icon(FluentIcons.Search24), "Buscar no documento"), OpenSearch));
            actions.Add(OnTap(Round(Icon(FluentIcons.TextFontSize24), "Letra e papel"), OpenLook));
        }
        actions.Add(OnTap(Round(Icon(FluentIcons.MoreVertical24), "Mais opções"), OpenMenu));
        bar.Add(OnTap(Round(Icon(FluentIcons.Dismiss24), "Fechar leitor"), () => _ = CloseAsync()));
        bar.Add(name, 1);
        bar.Add(actions, 2);
        return new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), Children = { bar, _progress } };
    }

    private static Label Text(string text, string color, double size, string family = "JakartaRegular")
    {
        var label = new Label { Text = text, FontFamily = family, FontSize = size, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };
        label.SetThemeColor(Label.TextColorProperty, color);
        return label;
    }

    private static MauiIcon Icon(FluentIcons icon, double size = 22)
    {
        var view = new MauiIcon { Icon = icon, IconSize = size, HeightRequest = size, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        view.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        return view;
    }

    private static Border Round(View icon, string description)
    {
        var button = new Border { WidthRequest = 44, HeightRequest = 44, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 22 }, BackgroundColor = Colors.Transparent, Content = icon };
        Motion.SetPress(button, true);
        SemanticProperties.SetDescription(button, description);
        return button;
    }

    private static T OnTap<T>(T view, Action action) where T : View
    {
        view.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(action) });
        return view;
    }
}
// /snippet:control.documentreader
