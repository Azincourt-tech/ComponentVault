using ComponentVault.Lib.Showcase.SideMenus;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.nowplaying
/// <summary>
/// "Tocando agora": uma barra fixa embaixo que vira o player inteiro. Puxar para cima abre no ritmo do dedo, e a capa,
/// o título e o botão são os mesmos nas duas pontas: eles andam de um lugar ao outro. Deslizar para os lados troca de
/// faixa; para baixo, recolhe e, se já está pequeno, fecha. Põe-se por cima da tela, na mesma célula do Grid.
/// </summary>
public class NowPlaying : DragSurface, IDrawable
{
    private const string OpenAnimation = "PlayerOpen", ShiftAnimation = "PlayerShift", SinkAnimation = "PlayerSink", LiftAnimation = "PlayerLift";
    private const float BarRadius = 16;
    private readonly GraphicsView _back = new() { InputTransparent = true, BackgroundColor = Colors.Transparent };
    private readonly Grid _bar = new() { HeightRequest = PlayerSheet.Bar, VerticalOptions = LayoutOptions.Start, BackgroundColor = Colors.Transparent };
    private readonly Grid _full = new() { IsVisible = false, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None) };
    private readonly CoverArt _cover = new();
    private readonly Label _title = Text("JakartaBold", PlayerSheet.TitleSize);
    private readonly Label _artist = Text("JakartaRegular", PlayerSheet.ArtistSize);
    private readonly WaveformView _wave = new() { HeightRequest = PlayerSheet.WaveHeight, RestColor = Colors.White.WithAlpha(0.28f) };
    private readonly Label _elapsed = Text("JetBrainsMono", 13);
    private readonly Label _left = Text("JetBrainsMono", 13);
    private readonly Border _play = new() { StrokeThickness = 0, WidthRequest = PlayerSheet.PlaySize, HeightRequest = PlayerSheet.PlaySize, StrokeShape = new RoundRectangle { CornerRadius = PlayerSheet.PlaySize / 2 } };
    private readonly MauiIcon _playIcon = Icon(FluentIcons.Play24, 30);
    private readonly MauiIcon _nextIcon = Icon(FluentIcons.Next24, 26);
    private readonly MauiIcon _previousIcon = Icon(FluentIcons.Previous24, 26);
    private readonly Grid _next, _previous, _shrink, _dismiss;
    private PlayerSheet _sheet = new(0, 0);
    private Track? _track;
    private double _open, _from, _shift, _sink = 1, _lift = 1, _progress;
    private bool _sideways, _moving;

    public NowPlaying() : base(DragAxis.Both)
    {
        IsVisible = false;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None);
        _back.Drawable = this;
        _play.Content = _playIcon;
        _next = Button(_nextIcon, "Próxima faixa", () => _ = SwapAsync(1));
        _previous = Button(_previousIcon, "Faixa anterior", () => _ = SwapAsync(-1));
        _shrink = Button(Icon(FluentIcons.ChevronDown24, 24), "Recolher o player", () => IsOpen = false);
        _dismiss = Button(Icon(FluentIcons.Dismiss24, 20), "Parar e fechar o player", Dismiss);
        OnTap(_bar, () => IsOpen = true);
        _bar.Margin = new Thickness(PlayerSheet.Margin, 0); // do tamanho da barra desenhada, para o destaque do mouse não passar dela
        PointerCue.SetRadius(_bar, BarRadius);
        OnTap(_play, () => PlayTapped?.Invoke(this, EventArgs.Empty));
        _wave.SeekRequested += (_, at) => SeekRequested?.Invoke(this, at);

        var caption = Text("JakartaMedium", 13);
        (caption.Text, caption.TextColor) = ("Tocando agora", Colors.White.WithAlpha(0.8f));
        (caption.HorizontalOptions, caption.VerticalOptions, caption.HeightRequest, caption.VerticalTextAlignment) = (LayoutOptions.Center, LayoutOptions.Start, 56, TextAlignment.Center);
        _elapsed.TextColor = _left.TextColor = Colors.White.WithAlpha(0.8f);
        _left.HorizontalTextAlignment = TextAlignment.End;
        _dismiss.HorizontalOptions = LayoutOptions.End;
        foreach (var view in new View[] { caption, _shrink, _dismiss, _wave, _elapsed, _left, _previous }) _full.Add(view);
        foreach (var view in new View[] { _back, _bar, _cover, _title, _artist, _full, _play, _next }) Add(view);
        foreach (var view in new View[] { _cover, _title, _artist, _play, _next, _previous, _shrink, _wave, _elapsed, _left })
        {
            (view.AnchorX, view.AnchorY, view.VerticalOptions) = (0, 0, LayoutOptions.Start);
            view.HorizontalOptions = LayoutOptions.Start;
        }
        _dismiss.VerticalOptions = LayoutOptions.Start;

        SizeChanged += (_, _) => Measure();
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; Place(); };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public event EventHandler? PlayTapped;
    public event EventHandler<double>? SeekRequested;

    /// <summary>A pessoa fechou o player: é hora de parar o som.</summary>
    public event EventHandler? Dismissed;

    /// <summary>Abriu ou recolheu. Aberto, o que está atrás deve sair da frente do leitor de tela.</summary>
    public event EventHandler<bool>? OpenChanged;

    /// <summary>Pede a faixa seguinte (1) ou a anterior (-1) e chama <see cref="Show"/>. Falso: não há para onde ir.</summary>
    public Func<int, bool>? Moves { get; set; }

    private bool _hasNext = true;

    /// <summary>Há uma faixa depois desta? Sem ela, o botão se apaga.</summary>
    public bool HasNext
    {
        get => _hasNext;
        set
        {
            _hasNext = value;
            _next.Opacity = value ? 1 : 0.35;
            SemanticProperties.SetDescription(_next, value ? "Próxima faixa" : "Próxima faixa, indisponível: esta é a última");
        }
    }

    private bool _isOpen;
    public bool IsOpen
    {
        get => _isOpen;
        set => GoTo(value, 0);
    }

    private bool _isPlaying;
    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying == value) return;
            _isPlaying = value;
            _playIcon.Icon = value ? FluentIcons.Pause24 : FluentIcons.Play24;
            SemanticProperties.SetDescription(_play, value ? "Pausar" : "Tocar");
            // Em pausa, a capa recua um pouco: dá para ver de longe que parou.
            Run(LiftAnimation, v => { _lift = v; Place(); }, _lift, value ? 1 : 0.9, 260);
        }
    }

    public void Show(Track track)
    {
        _track = track;
        _cover.Track = track;
        (_title.Text, _artist.Text) = (track.Title, track.Artist);
        SemanticProperties.SetDescription(_bar, $"Tocando agora: {track.Title}, de {track.Artist}. Abrir o player");
        _back.Invalidate();
        if (_sink <= 0) return;
        IsVisible = true;
        Measure();
        Run(SinkAnimation, v => { _sink = v; Place(); }, _sink, 0, 280);
    }

    /// <summary>A forma de onda da faixa, lida do próprio arquivo.</summary>
    public Task LoadWaveAsync(Stream wav) => _wave.LoadWavAsync(wav);

    public void ShowPosition(TimeSpan position, TimeSpan duration)
    {
        _progress = duration > TimeSpan.Zero ? Math.Clamp(position / duration, 0, 1) : 0;
        _wave.Progress = _progress;
        _elapsed.Text = AudioTime.Format(position);
        _left.Text = "-" + AudioTime.Format(duration > position ? duration - position : TimeSpan.Zero);
        if (_open < 0.5) _back.Invalidate(); // a linha fina só existe no player pequeno
    }

    // ----- Lugar das peças -----

    private void Measure()
    {
        if (Width <= 0 || Height <= 0) return;
        var letters = Math.Clamp(LargeText.Scale, 1, 1.3); // a letra grande cresce até onde a capa ainda aparece
        _sheet = new PlayerSheet(Width, Height, letters);
        (_title.FontSize, _artist.FontSize) = (PlayerSheet.TitleSize * letters, PlayerSheet.ArtistSize * letters);
        _elapsed.FontSize = _left.FontSize = 13 * letters;
        _cover.WidthRequest = _cover.HeightRequest = _sheet.Cover;
        _wave.WidthRequest = _elapsed.WidthRequest = _left.WidthRequest = _sheet.ColumnWidth;
        Put(_wave, _sheet.WaveAt);
        Put(_elapsed, _sheet.TimesAt);
        Put(_left, _sheet.TimesAt);
        Put(_previous, _sheet.PreviousAt);
        Put(_shrink, new Spot(4, 4, 1));
        (_dismiss.TranslationX, _dismiss.TranslationY) = (-4, 4);
        Place();
    }

    // Tudo o que se mexe sai de quatro números: abertura, deslize para o lado, saída por baixo e recuo da capa.
    private void Place()
    {
        if (Width <= 0) return;
        TranslationY = (_sheet.Travel * (1 - _open)) + (_sink * (PlayerSheet.Bar + PlayerSheet.Margin + 4));

        var cover = _sheet.CoverAt(_open);
        var lift = 1 - ((1 - _lift) * _open);
        var inset = _sheet.Cover * cover.Scale * (1 - lift) / 2;
        Put(_cover, new Spot(cover.X + inset + _shift, cover.Y + inset, cover.Scale * lift));
        var (title, artist) = (_sheet.TitleAt(_open), _sheet.ArtistAt(_open));
        Put(_title, title with { X = title.X + _shift });
        Put(_artist, artist with { X = artist.X + _shift });
        // Na barra, a capa some antes de passar da borda; aberto, há mais caminho.
        _cover.Opacity = _title.Opacity = _artist.Opacity = 1 - Math.Clamp(Math.Abs(_shift) / (Width * (0.2 + (0.35 * _open))), 0, 1);
        Put(_play, _sheet.PlayAt(_open));
        Put(_next, _sheet.NextAt(_open));

        // Recolhido, o texto termina antes dos botões; a caminho de abrir, ganha a coluna inteira.
        var room = _open <= 0 ? _sheet.MiniTextWidth : _sheet.ColumnWidth;
        if (Math.Abs(_title.WidthRequest - room) > 0.5) _title.WidthRequest = room;
        var artistRoom = _open <= 0 ? room * _sheet.TitleAt(0).Scale / _sheet.ArtistAt(0).Scale : _sheet.ColumnWidth;
        if (Math.Abs(_artist.WidthRequest - artistRoom) > 0.5) _artist.WidthRequest = artistRoom;

        var full = _open > 0;
        if (_full.IsVisible != full) _full.IsVisible = full;
        _full.Opacity = PlayerSheet.Fade(_open, 0.55, 0.95);
        if (_bar.IsVisible == _open >= 0.5) _bar.IsVisible = _open < 0.5;

        // Da cor do tema para o branco sobre a cor da capa.
        var ink = ThemeColors.Resolve("Ink", Colors.Black);
        var soft = ThemeColors.Resolve("InkSecondary", Colors.Gray);
        _title.TextColor = _nextIcon.IconColor = Mix(ink, Colors.White, _open);
        _artist.TextColor = Mix(soft, Colors.White.WithAlpha(0.75f), _open);
        _playIcon.IconColor = Mix(ink, Colors.White, _open);
        _play.BackgroundColor = ThemeColors.Resolve("Accent", Colors.OrangeRed).WithAlpha((float)PlayerSheet.Fade(_open, 0.2, 0.8));
        _back.Invalidate();
    }

    void IDrawable.Draw(ICanvas canvas, RectF area)
    {
        var closed = (float)(1 - _open);
        var margin = (float)PlayerSheet.Margin * closed;
        var bottom = (float)(PlayerSheet.Bar + ((area.Height - PlayerSheet.Bar) * _open));
        var box = new RectF(margin, 0, area.Width - (margin * 2), bottom);
        var radius = BarRadius * closed;
        var shape = new PathF();
        shape.AppendRoundedRectangle(box, radius);

        canvas.FillColor = ThemeColors.Resolve("SurfaceOpaque", Colors.White);
        canvas.FillPath(shape);
        if (_open > 0 && _track is not null)
        {
            canvas.SaveState();
            canvas.Alpha = (float)PlayerSheet.Fade(_open, 0, 0.7);
            var tint = Color.FromArgb(_track.To);
            canvas.SetFillPaint(new LinearGradientPaint([new PaintGradientStop(0, tint), new PaintGradientStop(1, Color.FromArgb("#03071E"))], new Point(0, 0), new Point(0, 1)), box);
            canvas.FillPath(shape);
            canvas.RestoreState();
        }
        if (closed <= 0.02) return;

        // A linha do que já tocou, rente à borda de baixo.
        canvas.SaveState();
        canvas.ClipPath(shape);
        canvas.Alpha = (float)PlayerSheet.Fade(closed, 0.6, 1);
        canvas.FillColor = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        canvas.FillRectangle(box.X, box.Bottom - 3, (float)(box.Width * _progress), 3);
        canvas.RestoreState();
        canvas.SaveState();
        canvas.Alpha = closed;
        canvas.StrokeColor = ThemeColors.Resolve("HairlineStrong", Colors.Gray);
        canvas.StrokeSize = 1;
        canvas.DrawRoundedRectangle(box.Inflate(-0.5f, -0.5f), radius);
        canvas.RestoreState();
    }

    // ----- Movimento -----

    private void GoTo(bool opens, double velocity)
    {
        if (_track is null) return;
        var changed = _isOpen != opens;
        _isOpen = opens;
        if (changed)
        {
            OpenChanged?.Invoke(this, opens);
            SemanticScreenReader.Announce(opens ? "Player aberto" : "Player recolhido");
        }
        Run(OpenAnimation, v => { _open = v; Place(); }, _open, opens ? 1 : 0, DrawerMath.Remaining(_open, opens, velocity, _sheet.Travel));
    }

    private void Dismiss()
    {
        if (_isOpen) GoTo(false, 0);
        Run(SinkAnimation, v => { _sink = v; Place(); }, _sink, 1, 220, () => IsVisible = false);
        Dismissed?.Invoke(this, EventArgs.Empty);
    }

    // A faixa que sai vai para o lado do gesto, e a que entra vem do outro. Sem outra faixa, a de agora volta ao lugar.
    private async Task SwapAsync(int direction)
    {
        if (_moving) return;
        _moving = true;
        try
        {
            if (!ReducedMotion.IsOn) await RunAsync(ShiftAnimation, v => { _shift = v; Place(); }, _shift, -direction * Width * 0.45, 110);
            var changed = Moves?.Invoke(direction) == true;
            await RunAsync(ShiftAnimation, v => { _shift = v; Place(); }, changed && !ReducedMotion.IsOn ? direction * Width * 0.35 : _shift, 0, 220);
        }
        finally { _moving = false; }
    }

    private void Run(string name, Action<double> step, double from, double to, uint length, Action? done = null)
    {
        this.AbortAnimation(name);
        if (ReducedMotion.IsOn) { step(to); done?.Invoke(); return; }
        this.Animate(name, step, from, to, length: length, easing: Easing.CubicOut, finished: (_, canceled) => { if (!canceled) done?.Invoke(); });
    }

    private Task RunAsync(string name, Action<double> step, double from, double to, uint length)
    {
        this.AbortAnimation(name);
        if (ReducedMotion.IsOn) { step(to); return Task.CompletedTask; }
        var end = new TaskCompletionSource();
        this.Animate(name, step, from, to, length: length, easing: Easing.CubicOut, finished: (_, _) => end.TrySetResult());
        return end.Task;
    }

    // ----- Dedo -----

    protected override bool Takes(Point start, double dx, double dy)
    {
        if (_track is null || _moving) return false;
        _sideways = Math.Abs(dx) > Math.Abs(dy);
        // A onda também se arrasta para os lados: ali, o gesto é dela.
        var onWave = _isOpen && start.Y >= _sheet.WaveAt.Y - 6 && start.Y <= _sheet.WaveAt.Y + PlayerSheet.WaveHeight + 6;
        return _sideways ? !onWave : !_isOpen || dy > 0;
    }

    protected override void OnDragStarted(Point start)
    {
        this.AbortAnimation(OpenAnimation);
        this.AbortAnimation(ShiftAnimation);
        this.AbortAnimation(SinkAnimation);
        _from = _open;
    }

    protected override void OnDragged(double dx, double dy)
    {
        if (_sideways) _shift = dx * 0.85;
        else
        {
            var open = _from - (dy / _sheet.Travel);
            _open = Math.Clamp(open, 0, 1);
            _sink = _isOpen ? 0 : Math.Clamp(-open * _sheet.Travel / (PlayerSheet.Bar + PlayerSheet.Margin), 0, 1);
        }
        Place();
    }

    protected override void OnDragEnded(Point moved, Point velocity)
    {
        var action = _sheet.Release(_sideways, _isOpen, _open, _sideways ? moved.X : moved.Y, _sideways ? velocity.X : velocity.Y);
        if (action != SheetAction.None) Haptics.Tick();
        switch (action)
        {
            case SheetAction.Next: _ = SwapAsync(1); break;
            case SheetAction.Previous: _ = SwapAsync(-1); break;
            case SheetAction.Dismiss: Dismiss(); break;
            default:
                if (_sideways) _ = RunAsync(ShiftAnimation, v => { _shift = v; Place(); }, _shift, 0, 200);
                else
                {
                    GoTo(action switch { SheetAction.Open => true, SheetAction.Close => false, _ => _isOpen }, -velocity.Y);
                    if (_sink > 0) Run(SinkAnimation, v => { _sink = v; Place(); }, _sink, 0, 180);
                }
                break;
        }
    }

    // ----- Peças -----

    private static void Put(View view, Spot spot) => (view.TranslationX, view.TranslationY, view.Scale) = (spot.X, spot.Y, spot.Scale);

    private static Color Mix(Color a, Color b, double t) => Color.FromRgba(
        a.Red + ((b.Red - a.Red) * t), a.Green + ((b.Green - a.Green) * t), a.Blue + ((b.Blue - a.Blue) * t), a.Alpha + ((b.Alpha - a.Alpha) * t));

    private static Label Text(string font, double size) => new()
    {
        FontFamily = font, FontSize = size, FontAutoScalingEnabled = false, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1, InputTransparent = true,
    };

    private static MauiIcon Icon(FluentIcons icon, double size) => new()
    {
        Icon = icon, IconSize = size, IconAutoScaling = false, IconColor = Colors.White, HeightRequest = size + 4, WidthRequest = size + 4,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true,
    };

    private static Grid Button(MauiIcon icon, string description, Action action)
    {
        var button = new Grid { WidthRequest = PlayerSheet.SideSize, HeightRequest = PlayerSheet.SideSize, BackgroundColor = Colors.Transparent, Children = { icon } };
        SemanticProperties.SetDescription(button, description);
        OnTap(button, action);
        return button;
    }

    private static void OnTap(View view, Action action)
    {
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => action();
        view.GestureRecognizers.Add(tap);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Place();
}
// /snippet:control.nowplaying
