using System.ComponentModel;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.Audios;

internal static class AudioTime
{
    public static string Format(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";
}

[ShowcasePreview("audio.base")]
public partial class AudioBasePreview : ContentView
{
    public AudioBasePreview()
    {
        InitializeComponent();
        SoundOff.WhenAway(this, Player.Pause);
    }
}

[ShowcasePreview("audio.styled")]
public partial class AudioStyledPreview : ContentView
{
    private bool _seeking;

    public AudioStyledPreview()
    {
        InitializeComponent();
        Player.PropertyChanged += OnPlayerChanged;
        BuildParts();
        Train.PropertyChanged += OnTrainChanged;
        Train.MediaEnded += (_, _) => _ = Train.SeekTo(TimeSpan.Zero);
        SoundOff.WhenAway(this, () => { Player.Pause(); Train.Pause(); });
    }

    // snippet:audio.styled.code
    // A tela acompanha o MediaElement: ícone de tocar/pausar, posição e tempos.
    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState))) return;
        Dispatcher.Dispatch(() =>
        {
            PlayIcon.Icon = Player.CurrentState == MediaElementState.Playing ? FluentIcons.Pause24 : FluentIcons.Play24;
            SemanticProperties.SetDescription(PlayButton, Player.CurrentState == MediaElementState.Playing ? "Pausar" : "Tocar");
            PositionLabel.Text = AudioTime.Format(Player.Position);
            DurationLabel.Text = AudioTime.Format(Player.Duration);
            if (!_seeking && Player.Duration > TimeSpan.Zero) Seek.Value = Math.Clamp(Player.Position / Player.Duration, 0, 1);
        });
    }

    private void OnPlayTapped(object? sender, TappedEventArgs e)
    {
        if (Player.CurrentState == MediaElementState.Playing) Player.Pause();
        else { Train.Pause(); Player.Play(); }
    }

    private void OnBackTapped(object? sender, TappedEventArgs e) => _ = Jump(-10);

    private void OnForwardTapped(object? sender, TappedEventArgs e) => _ = Jump(10);

    private Task Jump(double seconds)
    {
        var target = Player.Position + TimeSpan.FromSeconds(seconds);
        return Player.SeekTo(target < TimeSpan.Zero ? TimeSpan.Zero : target > Player.Duration ? Player.Duration : target);
    }

    // Velocidade em ciclo e repetir: a cor de destaque marca o que está ligado.
    private void OnSpeedTapped(object? sender, TappedEventArgs e)
    {
        _speed = (_speed + 1) % Speeds.Length;
        Player.Speed = Speeds[_speed];
        SpeedLabel.Text = Speeds[_speed].ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "×";
        Accessible.SetState(SpeedChip, SpeedLabel.Text);
        if (_speed == 0) SpeedLabel.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        else SpeedLabel.SetThemeColor(Label.TextColorProperty, "Accent");
    }

    private void OnLoopTapped(object? sender, TappedEventArgs e)
    {
        Player.ShouldLoopPlayback = !Player.ShouldLoopPlayback;
        Accessible.SetIsOn(LoopButton, Player.ShouldLoopPlayback);
        LoopIcon.Icon = Player.ShouldLoopPlayback ? FluentIcons.ArrowRepeatAll24 : FluentIcons.ArrowRepeatAllOff24;
        LoopIcon.SetThemeColor(MauiIcons.Core.MauiIcon.IconColorProperty, Player.ShouldLoopPlayback ? "Accent" : "InkSecondary");
    }
    // /snippet:audio.styled.code

    // snippet:audio.sticky.code
    private static readonly (int Second, string Name)[] TrainParts = [(0, "Só o bumbo"), (4, "Entra o baixo"), (8, "Entra a melodia"), (12, "Todos juntos")];
    private int _part = -1;
    private bool _isStuck;

    // A barra só aparece quando o player de verdade já saiu de vista.
    private void OnNotesScrolled(object? sender, ScrolledEventArgs e) => Stick(e.ScrollY > TrainPlayer.Y + TrainPlayer.Height);

    private async void Stick(bool stuck)
    {
        if (_isStuck == stuck) return;
        _isStuck = stuck;
        Sticky.IsVisible = true;
        var (to, length) = (stuck ? 0d : -90d, ReducedMotion.IsOn ? 0u : 200u);
        await Sticky.TranslateToAsync(0, to, length, stuck ? Easing.CubicOut : Easing.CubicIn);
        if (!_isStuck) Sticky.IsVisible = false;
    }

    private void OnStickyTapped(object? sender, TappedEventArgs e) => _ = Notes.ScrollToAsync(0, 0, !ReducedMotion.IsOn);

    private void OnTrainTapped(object? sender, TappedEventArgs e)
    {
        if (Train.CurrentState == MediaElementState.Playing) Train.Pause();
        else { Player.Pause(); Train.Play(); }
    }

    private void OnTrainChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState))) return;
        Dispatcher.Dispatch(() =>
        {
            TrainIcon.Icon = StickyIcon.Icon = Train.CurrentState == MediaElementState.Playing ? FluentIcons.Pause24 : FluentIcons.Play24;
            if (Train.Duration > TimeSpan.Zero) StickyProgress.Progress = Math.Clamp(Train.Position / Train.Duration, 0, 1);
            MarkPart(Array.FindLastIndex(TrainParts, part => Train.Position.TotalSeconds >= part.Second));
        });
    }

    private void BuildParts()
    {
        foreach (var (second, name) in TrainParts)
        {
            var time = new Label { Text = AudioTime.Format(TimeSpan.FromSeconds(second)), FontFamily = "JetBrainsMono", FontSize = 14, VerticalOptions = LayoutOptions.Center };
            time.SetThemeColor(Label.TextColorProperty, "InkSecondary");
            var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14, MinimumHeightRequest = 48, BackgroundColor = Colors.Transparent };
            row.Add(time, 0, 0);
            row.Add(new Label { Text = name, FontSize = 16, VerticalOptions = LayoutOptions.Center }, 1, 0);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => { Player.Pause(); await Train.SeekTo(TimeSpan.FromSeconds(second)); Train.Play(); };
            row.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(row, $"Tocar a partir de {name}, {second} segundos");
            Parts.Add(row);
        }
        MarkPart(0);
    }

    private void MarkPart(int index)
    {
        index = Math.Max(0, index);
        if (_part == index) return;
        _part = index;
        StickyPart.Text = TrainParts[index].Name;
        for (var i = 0; i < Parts.Count; i++)
        {
            var name = (Label)((Grid)Parts[i])[1];
            name.FontFamily = i == index ? "JakartaSemiBold" : "JakartaRegular";
            name.SetThemeColor(Label.TextColorProperty, i == index ? "AccentText" : "Ink");
        }
    }
    // /snippet:audio.sticky.code

    private static readonly double[] Speeds = [1, 1.25, 1.5, 2, 0.75];
    private int _speed;

    private void OnSeekStarted(object? sender, EventArgs e) => _seeking = true;

    private async void OnSeekCompleted(object? sender, EventArgs e)
    {
        _seeking = false;
        if (Player.Duration > TimeSpan.Zero) await Player.SeekTo(Player.Duration * Seek.Value);
    }
}

[ShowcasePreview("audio.custom")]
public partial class AudioCustomPreview : ContentView
{
    // snippet:audio.nowplaying.code
    private static readonly Track[] Demo =
    [
        new("Brasa", "Trio do Catálogo", "faixa_demonstracao.wav", "#FFBA08", "#6A040F"),
        new("Chuva fina", "Oficina de Sons", "faixa_chuva_fina.wav", "#7FC8C2", "#0B3C49", CoverPattern.Rain),
        new("Último trem", "Máquina de Ritmo", "faixa_ultimo_trem.wav", "#C9CFD8", "#26323F", CoverPattern.Rails),
    ];
    private readonly TrackPlayer _music;
    private readonly List<(Label Title, PlayingBars Bars)> _songs = [];

    private void BuildSongs()
    {
        for (var i = 0; i < Demo.Length; i++)
        {
            var (track, index) = (Demo[i], i);
            var title = new Label { Text = track.Title, FontFamily = "JakartaSemiBold", FontSize = 16, LineBreakMode = LineBreakMode.TailTruncation };
            var artist = new Label { Text = track.Artist, LineBreakMode = LineBreakMode.TailTruncation };
            artist.SetDynamicResource(StyleProperty, "BodySmall");
            var bars = new PlayingBars { VerticalOptions = LayoutOptions.Center, Opacity = 0 }; // o lugar já fica guardado: a linha não pula
            var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 14, Padding = new Thickness(0, 8), BackgroundColor = Colors.Transparent };
            row.Add(new CoverArt { Track = track, Roundness = 0.2, WidthRequest = 52, HeightRequest = 52 }, 0, 0);
            row.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { title, artist } }, 1, 0);
            row.Add(bars, 2, 0);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => _music.Pick(index);
            row.GestureRecognizers.Add(tap);
            _songs.Add((title, bars));
            Songs.Add(row);
        }
        MarkSongs();
    }

    private void MarkSongs()
    {
        for (var i = 0; i < _songs.Count; i++)
        {
            var here = i == _music.Queue.Index;
            _songs[i].Title.SetThemeColor(Label.TextColorProperty, here ? "AccentText" : "Ink");
            (_songs[i].Bars.Opacity, _songs[i].Bars.IsPlaying) = (here ? 1 : 0, here && _music.IsPlaying);
            SemanticProperties.SetDescription((View)Songs[i], $"{Demo[i].Title}, de {Demo[i].Artist}{(here ? _music.IsPlaying ? ", tocando" : ", em pausa" : "")}");
        }
    }

    private void OnPlaceChanged(object? sender, int index) => (Songs.IsVisible, About.IsVisible) = (index == 0, index == 1);

    // Com o player aberto, o leitor de tela não deve passear pela lista escondida atrás dele.
    private void OnPlayerOpenChanged(object? sender, bool open) => AutomationProperties.SetExcludedWithChildren(Screen, open);
    // /snippet:audio.nowplaying.code

    private static readonly double[] Speeds = [1, 1.5, 2, 0.75];
    private int _speed;

    public AudioCustomPreview()
    {
        InitializeComponent();
        Player.PropertyChanged += OnPlayerChanged;
        Places.Items = ["Faixas", "Sobre"];
        _music = new TrackPlayer(Sound, Now, new PlayQueue(Demo));
        _music.Changed += (_, _) => { MarkSongs(); if (_music.IsPlaying) Player.Pause(); }; // uma coisa toca por vez
        BuildSongs();
        Loaded += async (_, _) =>
        {
            // snippet:audio.custom.code
            await using var wav = await FileSystem.OpenAppPackageFileAsync("faixa_demonstracao.wav");
            await Wave.LoadWavAsync(wav);
            // /snippet:audio.custom.code
        };
        SoundOff.WhenAway(this, () => { Player.Pause(); _music.Pause(); });
    }

    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState))) return;
        Dispatcher.Dispatch(() =>
        {
            var playing = Player.CurrentState == MediaElementState.Playing;
            PlayIcon.Icon = playing ? FluentIcons.Pause24 : FluentIcons.Play24;
            SemanticProperties.SetDescription(PlayButton, playing ? "Pausar" : "Tocar");
            if (Player.Duration > TimeSpan.Zero) Wave.Progress = Math.Clamp(Player.Position / Player.Duration, 0, 1);
            // Parado, mostra a duração; tocando, quanto falta.
            TimeLabel.Text = playing || Player.Position > TimeSpan.Zero
                ? AudioTime.Format(Player.Duration - Player.Position)
                : AudioTime.Format(Player.Duration);
        });
    }

    private void OnPlayTapped(object? sender, TappedEventArgs e)
    {
        if (Player.CurrentState == MediaElementState.Playing) { Player.Pause(); return; }
        if (Player.Duration > TimeSpan.Zero && Player.Position >= Player.Duration - TimeSpan.FromMilliseconds(300)) _ = Player.SeekTo(TimeSpan.Zero);
        _music.Pause();
        Player.Play();
    }

    private void OnSeekRequested(object? sender, double fraction)
    {
        Wave.Progress = fraction;
        if (Player.Duration > TimeSpan.Zero) _ = Player.SeekTo(Player.Duration * fraction);
    }

    private void OnSpeedTapped(object? sender, TappedEventArgs e)
    {
        _speed = (_speed + 1) % Speeds.Length;
        Player.Speed = Speeds[_speed];
        SpeedLabel.Text = Speeds[_speed].ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + "×";
        Accessible.SetState(SpeedChip, SpeedLabel.Text);
    }
}
