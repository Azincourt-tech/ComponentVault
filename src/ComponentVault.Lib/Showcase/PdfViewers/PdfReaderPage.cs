using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfreader
/// <summary>
/// Leitor em tela cheia, com rolagem contínua ou uma página por vez:
/// <list type="bullet">
///   <item>pinça, toque duplo ou botões ampliam mantendo o ponto no lugar; largura ou página inteira;</item>
///   <item>miniaturas, "ir para a página" e marcadores; links do documento funcionam;</item>
///   <item>papel branco, sépia ou noturno; um toque esconde as barras; a tela não apaga lendo.</item>
/// </list>
/// Só as páginas perto da tela ficam desenhadas, então um documento longo não enche a memória. A busca e
/// o menu ficam em <c>PdfReaderPage.Tools.cs</c>; a leitura obrigatória, em <c>PdfReaderPage.Order.cs</c>.
/// </summary>
public partial class PdfReaderPage : ContentPage
{
    private const double MaxZoom = 4;
    private const double PageGap = 12;
    private const double ThumbWidth = 40;
    private const double ThumbHeight = 56;
    private const int MaxPixels = 2400; // teto da largura desenhada: acima disso a memória pesa mais que a nitidez

    private readonly PdfPages _pages;
    private readonly PdfReading _reading;
    private readonly PdfReaderOptions _options;
    private readonly string _title;
    private readonly ScrollView _scroll;
    private readonly VerticalStackLayout _sheets = new() { HorizontalOptions = LayoutOptions.Center };
    private readonly Grid _content;
    private readonly Grid _root;
    private readonly List<Sheet> _items = [];
    private readonly List<Border> _thumbs = [];
    private readonly Grid _top;
    private readonly Grid _bottom;
    private readonly ScrollView _thumbScroll;
    private readonly Label _position = new() { FontFamily = "JakartaMedium", FontSize = 14, VerticalOptions = LayoutOptions.Center, Padding = new Thickness(8, 10) };
    private readonly View _previousArrow;
    private readonly View _nextArrow;
    private readonly MauiIcon _paperIcon = Icon(FluentIcons.WeatherMoon24);
    private readonly MauiIcon _markIcon = Icon(FluentIcons.BookmarkAdd24);
    private double _zoom = 1;
    private double _pinch = 1;
    private Point _pinchContent;
    private Point _pinchView;
    private int _current = -1;
    private int _tap;
    private PdfPaper _paper;
    private bool _single;
    private int _shown;     // no modo de uma página, a que está à vista
    private double _topPad; // folga acima da primeira folha, sem ampliar
    private bool _wholePage;
    private bool _barsVisible = true;
    private bool _ready;
    private bool _closing;

    /// <summary>Uma página na tela: a folha, a imagem atual, os destaques da busca e como foi desenhada.</summary>
    private sealed class Sheet
    {
        public Grid Image { get; } = [];
        public AbsoluteLayout Marks { get; } = new() { InputTransparent = true };
        public Grid View { get; }
        public int Pixels { get; set; }
        public PdfPaper Paper { get; set; }
        public int Request { get; set; }
        public IReadOnlyList<PdfLink>? Links { get; set; }

        public Sheet() => View = new Grid { BackgroundColor = Colors.White, IsClippedToBounds = true, Children = { Image, Marks } };
    }

    public PdfReaderPage(PdfPages pages, string title, PdfReading reading, PdfReaderOptions? options = null)
    {
        _options = options ?? new PdfReaderOptions();
        _single = _wholePage = _options.SinglePage || _options.InOrder;
        _released = reading.Released;
        var start = Math.Clamp(_options.InOrder ? Math.Min(_options.Start, _released) : _options.Start, 0, pages.Count - 1);
        _pages = pages;
        _title = title;
        _reading = reading;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None);
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);
        this.SetThemeColor(BackgroundColorProperty, "Ground");

        for (var i = 0; i < pages.Count; i++)
        {
            var sheet = new Sheet();
            SemanticProperties.SetDescription(sheet.View, $"Página {i + 1} de {pages.Count}");
            _items.Add(sheet);
            _sheets.Add(sheet.View);
        }

        _content = new Grid { Children = { _sheets } };
        Drag.KeepPinch(_content);
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinch;
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTap;
        var twice = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        twice.Tapped += OnDoubleTap;
        AutomationProperties.SetIsInAccessibleTree(_content, false); // o toque aqui só esconde as barras: o que se lê são as páginas
        _content.GestureRecognizers.Add(pinch);
        _content.GestureRecognizers.Add(tap);
        _content.GestureRecognizers.Add(twice);
        foreach (var direction in new[] { SwipeDirection.Left, SwipeDirection.Right })
        {
            var swipe = new SwipeGestureRecognizer { Direction = direction };
            swipe.Swiped += (_, _) => { if (_single && _zoom < 1.05) _ = GoToAsync(_current + (direction == SwipeDirection.Left ? 1 : -1)); };
            _content.GestureRecognizers.Add(swipe);
        }
        _scroll = new ScrollView { Orientation = _single ? ScrollOrientation.Vertical : ScrollOrientation.Both, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), Content = _content };
        _scroll.Scrolled += (_, _) => OnScrolled();

        _top = BuildTop();
        var strip = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(16, 0, 8, 0) };
        for (var i = 0; i < pages.Count; i++) strip.Add(Thumb(i));
        _thumbScroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, HeightRequest = ThumbHeight, Content = strip };
        _previousArrow = Round(Icon(FluentIcons.ChevronLeft24), "Página anterior", () => _ = GoToAsync(_current - 1));
        _nextArrow = Round(Icon(FluentIcons.ChevronRight24), "Próxima página", () => _ = GoToAsync(_current + 1));
        _previousArrow.IsVisible = _nextArrow.IsVisible = _single;
        _bottom = _options.InOrder ? BuildOrderBar() : BuildBottom();

        // As folhas vão até as bordas da tela; só o conteúdo das barras desvia da câmera e dos cantos.
        _top.SafeAreaEdges = _bottom.SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
        _root = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), Children = { _top, _scroll, _bottom } };
        Content = _root;
        // As folhas passam por trás das barras. O leitor de tela lê primeiro o que começa mais alto na tela, e no empate, o
        // maior: com 1 de folga, a barra de cima vem antes delas.
        _scroll.Margin = new Thickness(0, 1, 0, 0);
        if (DeviceInfo.Platform != DevicePlatform.WinUI) _top.ZIndex = 1;
        Accessible.SetIsFirst(_top, true);

        // Girar a tela traz as barras do sistema de volta: esconde de novo.
        SizeChanged += (_, _) => { if (!_closing) Immersive.Set(true); };
        // Primeira medida: monta e vai para a página pedida. Girou ou mudou de tamanho: fica na mesma página.
        var opened = false;
        async void Fit(object? sender, EventArgs e)
        {
            if (_scroll.Width <= 0 || _scroll.Height <= 0 || _top.Height <= 0 || _bottom.Height <= 0) return;
            await RelayoutAsync(_current < 0 ? start : _current);
            if (opened) return;
            opened = true;
            if (_options.Search is { } search) OpenSearch(search);
        }
        _scroll.SizeChanged += Fit;
        _top.SizeChanged += Fit;
        _bottom.SizeChanged += Fit;
    }

    /// <summary>Fechou: em que página a leitura parou, contando do zero.</summary>
    public event EventHandler<int>? Closed;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Immersive.Set(true);
        DeviceDisplay.Current.KeepScreenOn = true;
        WatchWindow(true);
        if (!_options.InOrder) _ = RenderThumbsAsync();
    }

    protected override void OnDisappearing()
    {
        DeviceDisplay.Current.KeepScreenOn = false;
        _clock?.Stop();
        WatchWindow(false);
        StopReading();
        base.OnDisappearing();
    }

    protected override bool OnBackButtonPressed()
    {
        // O voltar fecha primeiro o que estiver aberto por cima: o menu, depois a busca, depois o leitor.
        if (!CloseMenu() && !CloseSearch()) _ = CloseAsync();
        return true;
    }

    // ----- Disposição e desenho -----

    // A primeira página começa abaixo da barra de cima e a última termina acima da de baixo. A altura das
    // barras inclui a área da câmera e muda com a tela deitada.
    private double TopSpace => Math.Max(_top.Height, 60) + PageGap;

    private double BottomSpace => Math.Max(_bottom.Height, 76) + PageGap;

    // Largura da folha sem ampliar. Um respiro nos lados e, numa janela larga, no máximo 820;
    // em "página inteira", a altura que sobra entre as barras manda.
    private double FitWidth(Size page)
    {
        var width = Math.Min(_scroll.Width - 24, 820);
        return _wholePage ? Math.Min(width, (_scroll.Height - TopSpace - BottomSpace) * page.Width / page.Height) : width;
    }

    // Tudo cresce na mesma medida (folhas, vãos e margens): assim o ponto ampliado é uma conta exata.
    private void LayoutSheets()
    {
        // No Android, a rolagem para os lados toma o arrasto mesmo sem ter o que rolar, e virar a página
        // deslizando não funcionaria: sem ampliar, uma página por vez rola só na vertical.
        var orientation = _single && _zoom < 1.05 ? ScrollOrientation.Vertical : ScrollOrientation.Both;
        if (_scroll.Orientation != orientation) _scroll.Orientation = orientation;
        for (var i = 0; i < _items.Count; i++)
        {
            var size = _pages.Sizes[i];
            var width = FitWidth(size) * _zoom;
            _items[i].View.WidthRequest = width;
            _items[i].View.HeightRequest = width * size.Height / size.Width;
            _items[i].View.IsVisible = !_single || i == _shown;
        }
        // Uma página por vez: a folha fica no meio do espaço entre as barras.
        var free = _single ? _scroll.Height - TopSpace - BottomSpace - _items[_shown].View.HeightRequest / _zoom : 0;
        _topPad = TopSpace + Math.Max(0, free / 2);
        _sheets.Spacing = PageGap * _zoom;
        _sheets.Padding = new Thickness(0, _topPad * _zoom, 0, BottomSpace * _zoom);
        _content.WidthRequest = _scroll.Width * _zoom;
        _content.MinimumHeightRequest = _scroll.Height; // o gesto vale também fora da folha
    }

    private async Task RelayoutAsync(int page)
    {
        _ready = false;
        _shown = page;
        LayoutSheets();
        await Task.Delay(32); // a rolagem só aceita o destino depois de medir o tamanho novo
        await _scroll.ScrollToAsync(_scroll.ScrollX, PageScroll(page), false);
        _ready = true;
        OnScrolled();
    }

    private double SheetTop(int index)
    {
        var y = _topPad * _zoom;
        if (_single) return y;
        for (var i = 0; i < index; i++) y += _items[i].View.HeightRequest + PageGap * _zoom;
        return y;
    }

    private double PageScroll(int index) => _single ? 0 : Math.Max(0, SheetTop(index) - TopSpace);

    private async Task GoToAsync(int index, bool animated = true)
    {
        if (index < 0 || index >= _pages.Count) return;
        if (!CanOpen(index)) { Refuse(); return; }
        animated &= !ReducedMotion.IsOn;
        if (!_single)
        {
            await _scroll.ScrollToAsync(_scroll.ScrollX, PageScroll(index), animated);
            return;
        }
        if (index == _shown) return;

        // A página nova entra pelo lado para onde a leitura vai.
        var view = _items[index].View;
        var from = index > _shown ? 48 : -48;
        _zoom = 1;
        if (animated) { view.Opacity = 0; view.TranslationX = from; }
        await RelayoutAsync(index);
        if (animated) await Task.WhenAll(view.TranslateToAsync(0, 0, 180, Easing.CubicOut), view.FadeToAsync(1, 180));
    }

    private void OnScrolled()
    {
        if (!_ready || _closing) return;

        if (_single)
        {
            // A vizinha de cada lado já fica pronta.
            for (var i = 0; i < _items.Count; i++)
            {
                if (Math.Abs(i - _shown) > 1) Release(_items[i]);
                else if (CanOpen(i)) _ = RenderAsync(i);
            }
            if (_shown != _current) SetCurrent(_shown);
            return;
        }

        var from = _scroll.ScrollY;
        var to = from + _scroll.Height;
        var middle = (from + to) / 2;
        var current = 0;
        for (var i = 0; i < _items.Count; i++)
        {
            var top = SheetTop(i);
            var bottom = top + _items[i].View.HeightRequest;
            if (top <= middle) current = i;

            // Uma tela para cada lado já fica pronta; o que está a mais de três telas é solto.
            if (bottom > from - _scroll.Height && top < to + _scroll.Height) _ = RenderAsync(i);
            else if (bottom < from - 3 * _scroll.Height || top > to + 3 * _scroll.Height) Release(_items[i]);
        }

        if (current != _current) SetCurrent(current);
    }

    private async Task RenderAsync(int index)
    {
        var sheet = _items[index];
        var pixels = (int)Math.Min(MaxPixels, Math.Round(sheet.View.WidthRequest * DeviceDisplay.MainDisplayInfo.Density));
        if (sheet.Pixels == pixels && sheet.Paper == _paper) return;

        sheet.Pixels = pixels;
        sheet.Paper = _paper;
        var request = ++sheet.Request;
        var source = await _pages.RenderAsync(index, pixels, _paper, _options.Watermark);
        if (source is null || request != sheet.Request || _closing) return;

        // A imagem nova entra por cima e a antiga sai depois: ampliar não pisca em branco.
        var old = sheet.Image.Children.ToArray();
        sheet.Image.Add(new Image { Source = source, Aspect = Aspect.Fill });
        if (old.Length > 0) await Task.Delay(200);
        foreach (var child in old) sheet.Image.Remove(child);
        sheet.Links ??= await _pages.LinksAsync(index);
    }

    private static void Release(Sheet sheet)
    {
        if (sheet.Pixels == 0) return;
        sheet.Pixels = 0;
        sheet.Request++;
        sheet.Image.Clear();
    }

    // ----- Ampliar -----

    // O ponto do documento (em "content") continua no mesmo lugar da tela (em "view") depois de ampliar.
    private async Task ZoomAsync(double zoom, Point content, Point view)
    {
        zoom = Math.Clamp(zoom, 1, MaxZoom);
        var factor = zoom / _zoom;
        _zoom = zoom;
        _ready = false; // a rolagem no meio da conta não troca a página atual
        LayoutSheets();
        await Task.Delay(32);
        await _scroll.ScrollToAsync(Math.Max(0, content.X * factor - view.X), Math.Max(0, content.Y * factor - view.Y), false);
        _ready = true;
        OnScrolled();
    }

    private void ZoomBy(double factor)
    {
        var view = new Point(_scroll.Width / 2, _scroll.Height / 2);
        _ = ZoomAsync(_zoom * factor, new Point(_scroll.ScrollX + view.X, _scroll.ScrollY + view.Y), view);
    }

    private void OnDoubleTap(object? sender, TappedEventArgs e)
    {
        _tap++;
        if (e.GetPosition(_content) is not { } point) return;
        _ = ZoomAsync(_zoom > 1.05 ? 1 : 2.2, point, new Point(point.X - _scroll.ScrollX, point.Y - _scroll.ScrollY));
    }

    // Durante a pinça só a escala muda, que é barata; ao soltar, a disposição e o desenho acompanham.
    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        switch (e.Status)
        {
            case GestureStatus.Started:
                _pinch = 1;
                _pinchContent = new Point(e.ScaleOrigin.X * _content.Width, e.ScaleOrigin.Y * _content.Height);
                _pinchView = new Point(_pinchContent.X - _scroll.ScrollX, _pinchContent.Y - _scroll.ScrollY);
                _content.AnchorX = e.ScaleOrigin.X;
                _content.AnchorY = e.ScaleOrigin.Y;
                break;
            case GestureStatus.Running:
                _pinch = Math.Clamp(_zoom * _pinch * e.Scale, 1, MaxZoom) / _zoom;
                _content.Scale = _pinch;
                break;
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                _content.Scale = 1;
                _ = ZoomAsync(_zoom * _pinch, _pinchContent, _pinchView);
                break;
        }
    }

    // ----- Toque, links e barras -----

    private async void OnTap(object? sender, TappedEventArgs e)
    {
        var point = e.GetPosition(_content);
        // O toque simples chega também no duplo: espera um instante para saber qual foi.
        var tap = ++_tap;
        await Task.Delay(260);
        if (tap != _tap) return;

        if (point is { } p && LinkAt(p) is { } link) await FollowAsync(link);
        else SetBars(!_barsVisible);
    }

    private PdfLink? LinkAt(Point point)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            var view = _items[i].View;
            if (!view.IsVisible) continue;
            var x = (point.X - (_content.Width - view.WidthRequest) / 2) / view.WidthRequest;
            var y = (point.Y - SheetTop(i)) / view.HeightRequest;
            if (y is < 0 or > 1) continue;
            return _items[i].Links?.FirstOrDefault(l => l.Areas.Any(a => a.Contains(x, y)));
        }
        return null;
    }

    // Link interno pula para a página; endereço abre no navegador, depois de mostrar para onde vai.
    private async Task FollowAsync(PdfLink link)
    {
        if (link.Page is { } page)
        {
            await GoToAsync(Math.Clamp(page, 0, _pages.Count - 1));
            return;
        }
        if (Uri.TryCreate(link.Address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto"
            && await DisplayAlertAsync("Abrir link?", link.Address, "Abrir", "Cancelar"))
            await Launcher.Default.OpenAsync(uri!);
    }

    private void SetBars(bool visible)
    {
        _barsVisible = visible;
        _top.InputTransparent = _bottom.InputTransparent = !visible;
        var length = ReducedMotion.IsOn ? 0u : 180u;
        _ = _top.TranslateToAsync(0, visible ? 0 : -_top.Height, length, Easing.CubicOut);
        _ = _bottom.TranslateToAsync(0, visible ? 0 : _bottom.Height, length, Easing.CubicOut);
    }

    private void SetCurrent(int index)
    {
        _current = index;
        if (_options.InOrder) BeginPage(index);
        _previousArrow.Opacity = index > 0 ? 1 : 0.35;
        _nextArrow.Opacity = index < _pages.Count - 1 ? 1 : 0.35;
        _position.Text = $"{index + 1} de {_pages.Count}";
        _previousArrow.IsEnabled = index > 0;
        _nextArrow.IsEnabled = index < _pages.Count - 1;
        SemanticProperties.SetDescription(_position, $"Página {index + 1} de {_pages.Count}");
        if (!_options.InOrder) SemanticProperties.SetHint(_position, "Ir para outra página");
        UpdateMarks();
        // A miniatura da página atual fica à vista, perto do meio da faixa.
        var x = index * (ThumbWidth + 8) - (_thumbScroll.Width - ThumbWidth) / 2;
        if (_thumbScroll.Width > 0) _ = _thumbScroll.ScrollToAsync(Math.Max(0, x), 0, !ReducedMotion.IsOn);
    }

    // Miniaturas: anel na página atual e uma fita no canto das marcadas.
    private void UpdateMarks()
    {
        var marks = _reading.Marks;
        for (var i = 0; i < _thumbs.Count; i++)
        {
            _thumbs[i].SetThemeBrush(Border.StrokeProperty, i == _current ? "Accent" : "Hairline");
            _thumbs[i].StrokeThickness = i == _current ? 2 : 1;
            Accessible.SetState(_thumbs[i], string.Join(", ", new[] { i == _current ? "página atual" : null, marks.Contains(i) ? "marcada" : null }.OfType<string>()));
            if (_thumbs[i].Content is Grid { Children: [.., View ribbon] }) ribbon.IsVisible = marks.Contains(i);
        }
        var marked = marks.Contains(_current);
        _markIcon.Icon = marked ? FluentIcons.Bookmark24 : FluentIcons.BookmarkAdd24;
        _markIcon.SetThemeColor(MauiIcon.IconColorProperty, marked ? "AccentText" : "Ink");
        if (_markIcon.Parent is Border mark) Accessible.SetIsOn(mark, marked);
    }

    private void ToggleMark()
    {
        _reading.ToggleMark(_current);
        UpdateMarks();
        Haptics.Tick();
    }

    // Branco, sépia, noturno e de volta ao branco. O ícone mostra o próximo.
    private void NextPaper()
    {
        _paper = (PdfPaper)(((int)_paper + 1) % 3);
        _paperIcon.Icon = _paper switch { PdfPaper.White => FluentIcons.WeatherMoon24, PdfPaper.Sepia => FluentIcons.DarkTheme24, _ => FluentIcons.WeatherSunny24 };
        foreach (var sheet in _items) sheet.View.BackgroundColor = PaperColor(_paper);
        if (_paperIcon.Parent is Border button) Accessible.SetState(button, _paper switch { PdfPaper.White => "branco", PdfPaper.Sepia => "sépia", _ => "noturno" });
        OnScrolled();
    }

    internal static Color PaperColor(PdfPaper paper) => paper switch
    {
        PdfPaper.Sepia => Color.FromArgb("#F6E9D2"),
        PdfPaper.Night => Color.FromArgb("#12141F"),
        _ => Colors.White,
    };

    private async Task CloseAsync()
    {
        if (_closing) return;
        _closing = true;
        _searching?.Cancel();
        _reading.Page = Math.Max(_current, 0);
        Immersive.Set(false);
        await Navigation.PopModalAsync(false);
        Closed?.Invoke(this, _reading.Page);
    }

    // ----- Montagem -----

    private Grid BuildTop()
    {
        var name = new Label { Text = _title, FontFamily = "JakartaSemiBold", FontSize = 16, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };
        name.SetThemeColor(Label.TextColorProperty, "Ink");
        _position.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        if (!_options.InOrder) _position.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = AskPageAsync()) });

        var actions = new HorizontalStackLayout { Children = { _position } };
        if (PdfPages.ReadsText && !_options.InOrder) actions.Add(Round(Icon(FluentIcons.Search24), "Buscar no documento", () => OpenSearch("")));
        if (!_options.InOrder)
        {
            var mark = Round(_markIcon, "Marcar a página", ToggleMark);
            Accessible.SetRole(mark, TouchRole.Toggle);
            actions.Add(mark);
        }
        actions.Add(Round(Icon(FluentIcons.MoreVertical24), "Mais opções", OpenMenu));

        var bar = Bar(new Thickness(8), LayoutOptions.Start);
        bar.ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)];
        bar.ColumnSpacing = 4;
        bar.Add(Round(Icon(FluentIcons.Dismiss24), "Fechar leitor", () => _ = CloseAsync()));
        bar.Add(name, 1);
        bar.Add(actions, 2);
        return bar;
    }

    private Grid BuildBottom()
    {
        var bar = Bar(new Thickness(0, 10), LayoutOptions.End);
        bar.ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)];
        bar.Add(_previousArrow);
        bar.Add(_thumbScroll, 1);
        bar.Add(new HorizontalStackLayout
        {
            Padding = new Thickness(0, 0, 8, 0),
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _nextArrow,
                Round(Icon(FluentIcons.ZoomOut24), "Reduzir", () => ZoomBy(1 / 1.5)),
                Round(Icon(FluentIcons.ZoomIn24), "Ampliar", () => ZoomBy(1.5)),
                Round(_paperIcon, "Trocar o papel", NextPaper),
            },
        }, 2);
        return bar;
    }

    private Border Thumb(int index)
    {
        var ribbon = new BoxView { WidthRequest = 8, HeightRequest = 14, Margin = new Thickness(0, 0, 6, 0), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, IsVisible = false };
        ribbon.SetThemeColor(BoxView.ColorProperty, "Accent");
        var thumb = new Border
        {
            WidthRequest = ThumbWidth,
            HeightRequest = ThumbHeight,
            Padding = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            BackgroundColor = Colors.White,
            Content = new Grid { Children = { new Image { Aspect = Aspect.AspectFill }, ribbon } },
        };
        thumb.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = GoToAsync(index)) });
        SemanticProperties.SetDescription(thumb, $"Ir para a página {index + 1}");
        _thumbs.Add(thumb);
        return thumb;
    }

    private async Task RenderThumbsAsync()
    {
        for (var i = 0; i < _thumbs.Count && !_closing; i++)
        {
            if (_thumbs[i].Content is Grid { Children: [Image { Source: null } image, ..] }) image.Source = await _pages.RenderAsync(i, 120, watermark: _options.Watermark);
        }
    }

    private static Grid Bar(Thickness padding, LayoutOptions edge)
    {
        var bar = new Grid { Padding = padding, VerticalOptions = edge };
        bar.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        return bar;
    }

    private static MauiIcon Icon(FluentIcons icon)
    {
        var view = new MauiIcon { Icon = icon, IconSize = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        view.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        return view;
    }

    private static Border Round(View icon, string description, Action action)
    {
        var button = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            Padding = 0,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            BackgroundColor = Colors.Transparent,
            Content = icon,
        };
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(action) });
        Motion.SetPress(button, true);
        SemanticProperties.SetDescription(button, description);
        return button;
    }
}
// /snippet:control.pdfreader
