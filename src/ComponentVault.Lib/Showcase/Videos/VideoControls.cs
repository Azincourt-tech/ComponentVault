using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Videos;

// snippet:control.videocontrols
/// <summary>
/// Controles do player por cima do vídeo, no visual do design system, com tudo o que o MediaElement
/// permite:
/// <list type="bullet">
///   <item>tocar/pausar (botão grande com o vídeo parado), tempo, barra de posição e som;</item>
///   <item>voltar e avançar 10 s por botão e por toque duplo nas laterais, como nos apps de celular;</item>
///   <item>velocidade (0,5× a 2×), repetir, encaixar ou preencher e tela cheia (deitada no celular);</item>
///   <item>volume por barra quando há espaço (no celular manda o botão do aparelho);</item>
///   <item>carregando, erro e tela ligada enquanto toca.</item>
/// </list>
/// Tocando, os controles somem depois de 2,5 s; um toque no vídeo traz de volta. Funciona com qualquer
/// <see cref="MediaElement"/> com os controles nativos desligados.
/// </summary>
public class VideoControls : Grid
{
    public static readonly BindableProperty PlayerProperty = BindableProperty.Create(
        nameof(Player), typeof(MediaElement), typeof(VideoControls), null,
        propertyChanged: (b, o, n) => ((VideoControls)b).Attach((MediaElement?)o, (MediaElement?)n));

    /// <summary>Na página de tela cheia, o botão de tela cheia vira "sair".</summary>
    public static readonly BindableProperty IsFullScreenProperty = BindableProperty.Create(
        nameof(IsFullScreen), typeof(bool), typeof(VideoControls), false,
        propertyChanged: (b, _, _) => ((VideoControls)b).Update());

    private static readonly double[] Speeds = [1, 1.25, 1.5, 2, 0.5];
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private readonly Grid _bar;
    private readonly HorizontalStackLayout _top;
    private readonly Border _bigPlay;
    private readonly ActivityIndicator _loading = new() { Color = Colors.White, WidthRequest = 40, HeightRequest = 40, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, IsVisible = false };
    private readonly Label _message = new() { TextColor = Colors.White, FontFamily = "JakartaRegular", FontSize = 14, HorizontalTextAlignment = TextAlignment.Center, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(24, 0), IsVisible = false };
    private readonly Border _skipBadge;
    private readonly Label _skipText = new() { TextColor = Colors.White, FontFamily = "JakartaSemiBold", FontSize = 15 };
    private readonly MauiIcon _playIcon = Icon(FluentIcons.Play24, 20);
    private readonly MauiIcon _soundIcon = Icon(FluentIcons.Speaker224, 18);
    private readonly MauiIcon _loopIcon = Icon(FluentIcons.ArrowRepeatAllOff24, 18);
    private readonly MauiIcon _aspectIcon = Icon(FluentIcons.ScaleFill24, 18);
    private readonly MauiIcon _fullIcon = Icon(FluentIcons.FullScreenMaximize24, 18);
    private readonly Label _speed = new() { TextColor = Colors.White, FontFamily = "JakartaSemiBold", FontSize = 13, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
    private readonly Label _time = new() { TextColor = Colors.White, FontFamily = "JetBrainsMono", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Slider _seek = new() { Minimum = 0, Maximum = 1, VerticalOptions = LayoutOptions.Center };
    private readonly Slider _volume = new() { Minimum = 0, Maximum = 1, Value = 1, WidthRequest = 84, VerticalOptions = LayoutOptions.Center };
    private readonly View _back10;
    private readonly View _forward10;
    private IDispatcherTimer? _hideTimer;
    private readonly Border _speedChip;
    private readonly Border _play;
    private readonly Border _loop;
    private readonly Border _aspect;
    private readonly Border _full;
    private readonly Border _sound;
    private bool _seeking;
    private int _speedIndex;

    public VideoControls()
    {
        BackgroundColor = Colors.Transparent;

        // Um toque mostra ou esconde os controles; dois toques nas laterais voltam ou avançam 10 s.
        var single = new TapGestureRecognizer();
        // Parado, os controles ficam sempre à vista; tocando, o toque alterna.
        single.Tapped += (_, _) => ShowControls(Player?.CurrentState != MediaElementState.Playing || !_bar!.IsVisible);
        var twice = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        twice.Tapped += OnDoubleTap;
        AutomationProperties.SetIsInAccessibleTree(this, false); // com o leitor de tela os botões não somem: não há o que mostrar
        GestureRecognizers.Add(single);
        GestureRecognizers.Add(twice);

        _bigPlay = Round(Icon(FluentIcons.Play24, 28), 64, "Tocar vídeo", TogglePlay);
        _bigPlay.BackgroundColor = Color.FromArgb("#E85D04");
        _bigPlay.HorizontalOptions = _bigPlay.VerticalOptions = LayoutOptions.Center;

        _skipBadge = new Border
        {
            Padding = new Thickness(14, 8),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            BackgroundColor = Colors.Black.WithAlpha(0.55f),
            VerticalOptions = LayoutOptions.Center,
            Opacity = 0,
            InputTransparent = true,
            Content = _skipText,
        };

        // Linha de cima: velocidade, repetir, encaixe e tela cheia.
        var speedChip = new Border
        {
            HeightRequest = 32,
            Padding = new Thickness(12, 0),
            StrokeThickness = 1,
            Stroke = new SolidColorBrush(Colors.White.WithAlpha(0.45f)),
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            BackgroundColor = Colors.Black.WithAlpha(0.35f),
            Content = _speed,
            VerticalOptions = LayoutOptions.Center,
        };
        _speedChip = speedChip;
        speedChip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(CycleSpeed) });
        SemanticProperties.SetDescription(speedChip, "Velocidade");
        Motion.SetPress(speedChip, true);
        (_loop, _aspect, _full) = (Round(_loopIcon, 40, "Repetir", ToggleLoop), Round(_aspectIcon, 40, "Preencher a tela", ToggleAspect), Round(_fullIcon, 40, "Tela cheia", ToggleFullScreen));
        Accessible.SetRole(_loop, TouchRole.Toggle);
        Accessible.SetRole(_aspect, TouchRole.Toggle);
        _top = new HorizontalStackLayout
        {
            Spacing = 2,
            Padding = new Thickness(8),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Children =
            {
                speedChip,
                _loop,
                _aspect,
                _full,
            },
        };

        // Barra de baixo: tocar, ±10 s, tempo, posição, som e volume.
        _back10 = Round(Icon(FluentIcons.SkipBack1024, 20), 40, "Voltar 10 segundos", () => Skip(-10));
        _forward10 = Round(Icon(FluentIcons.SkipForward1024, 20), 40, "Avançar 10 segundos", () => Skip(10));
        StyleSlider(_seek);
        StyleSlider(_volume);
        _seek.DragStarted += (_, _) => _seeking = true;
        _seek.DragCompleted += async (_, _) =>
        {
            _seeking = false;
            if (Player is { } player && player.Duration > TimeSpan.Zero) await player.SeekTo(player.Duration * _seek.Value);
            KeepVisible();
        };
        _volume.ValueChanged += (_, e) => { if (Player is { } player) player.Volume = e.NewValue; KeepVisible(); };
        Drag.SetAxis(_seek, DragAxis.Horizontal);
        Drag.SetAxis(_volume, DragAxis.Horizontal);

        _bar = new Grid
        {
            ColumnDefinitions =
            [
                new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto),
                new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto),
            ],
            ColumnSpacing = 4,
            Padding = new Thickness(6, 28, 8, 6),
            VerticalOptions = LayoutOptions.End,
            Background = new LinearGradientBrush(
                [new GradientStop(Colors.Black.WithAlpha(0), 0), new GradientStop(Colors.Black.WithAlpha(0.72f), 1)],
                new Point(0, 0), new Point(0, 1)),
        };
        (_play, _sound) = (Round(_playIcon, 40, "Tocar", TogglePlay), Round(_soundIcon, 40, "Som", ToggleMute));
        Accessible.SetRole(_sound, TouchRole.Toggle);
        SemanticProperties.SetDescription(_seek, "Posição no vídeo");
        SemanticProperties.SetDescription(_volume, "Volume");
        SemanticProperties.SetDescription(_loading, "Carregando o vídeo");
        _bar.Add(_play);
        _bar.Add(_back10, 1);
        _bar.Add(_forward10, 2);
        _bar.Add(_time, 3);
        _bar.Add(_seek, 4);
        _bar.Add(_sound, 5);
        _bar.Add(_volume, 6);

        Add(_loading);
        Add(_message);
        Add(_skipBadge);
        Add(_bigPlay);
        Add(_top);
        Add(_bar);

        Adaptive.Current.ClassChanged += OnWidthClassChanged;
        Unloaded += (_, _) => { Adaptive.Current.ClassChanged -= OnWidthClassChanged; _hideTimer?.Stop(); };
        Update();
    }

    public MediaElement? Player { get => (MediaElement?)GetValue(PlayerProperty); set => SetValue(PlayerProperty, value); }

    public bool IsFullScreen { get => (bool)GetValue(IsFullScreenProperty); set => SetValue(IsFullScreenProperty, value); }

    private void OnWidthClassChanged(object? sender, EventArgs e) => Update();

    private void Attach(MediaElement? old, MediaElement? player)
    {
        if (old is not null)
        {
            old.PropertyChanged -= OnPlayerChanged;
            old.MediaFailed -= OnFailed;
        }
        if (player is not null)
        {
            player.PropertyChanged += OnPlayerChanged;
            player.MediaFailed += OnFailed;
            player.ShouldKeepScreenOn = true; // a tela não apaga no meio do vídeo
        }
        Update();
    }

    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState)
            or nameof(MediaElement.ShouldMute) or nameof(MediaElement.ShouldLoopPlayback) or nameof(MediaElement.Aspect)
            or nameof(MediaElement.Speed) or nameof(MediaElement.Source))
        {
            Dispatcher.Dispatch(Update);
        }
    }

    private void OnFailed(object? sender, MediaFailedEventArgs e) => Dispatcher.Dispatch(() =>
    {
        _message.Text = "Não deu para tocar este vídeo.";
        Update();
    });

    private void Update()
    {
        var player = Player;
        var state = player?.CurrentState ?? MediaElementState.None;
        var playing = state == MediaElementState.Playing;
        var failed = state == MediaElementState.Failed;

        _playIcon.Icon = playing ? FluentIcons.Pause24 : FluentIcons.Play24;
        _soundIcon.Icon = player?.ShouldMute == true || _volume.Value == 0 ? FluentIcons.SpeakerMute24 : FluentIcons.Speaker224;
        _loopIcon.Icon = player?.ShouldLoopPlayback == true ? FluentIcons.ArrowRepeatAll24 : FluentIcons.ArrowRepeatAllOff24;
        _aspectIcon.Icon = player?.Aspect == Aspect.AspectFill ? FluentIcons.ScaleFit24 : FluentIcons.ScaleFill24;
        _fullIcon.Icon = IsFullScreen ? FluentIcons.FullScreenMinimize24 : FluentIcons.FullScreenMaximize24;
        _speed.Text = (player?.Speed ?? 1).ToString("0.##", PtBr) + "×";
        Describe(_play, playing ? "Pausar" : "Tocar");
        Describe(_full, IsFullScreen ? "Sair da tela cheia" : "Tela cheia");
        Accessible.SetIsOn(_sound, player?.ShouldMute != true && _volume.Value > 0);
        Accessible.SetIsOn(_loop, player?.ShouldLoopPlayback == true);
        Accessible.SetIsOn(_aspect, player?.Aspect == Aspect.AspectFill);
        Accessible.SetState(_speedChip, _speed.Text);

        // ±10 s e volume aparecem quando há espaço; no celular em pé, o toque duplo faz o ±10.
        var roomy = !Adaptive.Current.IsCompact || IsFullScreen;
        _back10.IsVisible = _forward10.IsVisible = roomy;
        _volume.IsVisible = roomy && DeviceInfo.Platform == DevicePlatform.WinUI;

        _loading.IsVisible = _loading.IsRunning = state is MediaElementState.Opening or MediaElementState.Buffering;
        _message.IsVisible = failed;
        _bigPlay.IsVisible = !playing && !_loading.IsVisible && !failed && player?.Source is not null;

        var duration = player?.Duration ?? TimeSpan.Zero;
        var position = player?.Position ?? TimeSpan.Zero;
        _time.Text = $"{Format(position)} / {Format(duration)}";
        if (!_seeking && duration > TimeSpan.Zero) _seek.Value = Math.Clamp(position / duration, 0, 1);
        if (!playing) ShowControls(true);
    }

    // A posição muda várias vezes por segundo: o nome só é trocado quando é outro.
    private static void Describe(View button, string name)
    {
        if (SemanticProperties.GetDescription(button) != name) SemanticProperties.SetDescription(button, name);
    }

    private void TogglePlay()
    {
        if (Player is not { } player) return;
        if (player.CurrentState == MediaElementState.Playing) player.Pause();
        else
        {
            // Terminou: começa de novo do início.
            if (player.Duration > TimeSpan.Zero && player.Position >= player.Duration - TimeSpan.FromMilliseconds(300)) _ = player.SeekTo(TimeSpan.Zero);
            player.Play();
        }
        KeepVisible();
    }

    private void Skip(double seconds)
    {
        if (Player is not { } player || player.Duration <= TimeSpan.Zero) return;
        var target = player.Position + TimeSpan.FromSeconds(seconds);
        _ = player.SeekTo(target < TimeSpan.Zero ? TimeSpan.Zero : target > player.Duration ? player.Duration : target);
        KeepVisible();
    }

    // Toque duplo no terço esquerdo volta 10 s; no terço direito, avança. O selo mostra o que houve.
    private async void OnDoubleTap(object? sender, TappedEventArgs e)
    {
        if (e.GetPosition(this) is not { } point || Width <= 0) return;
        var third = point.X / Width;
        if (third is > 1 / 3.0 and < 2 / 3.0) { TogglePlay(); return; }
        var back = third <= 1 / 3.0;
        Skip(back ? -10 : 10);
        _skipText.Text = back ? "« 10 s" : "10 s »";
        _skipBadge.HorizontalOptions = back ? LayoutOptions.Start : LayoutOptions.End;
        _skipBadge.Margin = new Thickness(back ? 24 : 0, 0, back ? 0 : 24, 0);
        this.AbortAnimation("SkipBadge");
        _skipBadge.Opacity = 1;
        await Task.Delay(500);
        await _skipBadge.FadeToAsync(0, 250);
    }

    private void CycleSpeed()
    {
        if (Player is not { } player) return;
        _speedIndex = (_speedIndex + 1) % Speeds.Length;
        player.Speed = Speeds[_speedIndex];
        KeepVisible();
    }

    private void ToggleLoop()
    {
        if (Player is { } player) player.ShouldLoopPlayback = !player.ShouldLoopPlayback;
        KeepVisible();
    }

    private void ToggleAspect()
    {
        if (Player is { } player) player.Aspect = player.Aspect == Aspect.AspectFill ? Aspect.AspectFit : Aspect.AspectFill;
        KeepVisible();
    }

    private void ToggleMute()
    {
        if (Player is { } player) player.ShouldMute = !player.ShouldMute;
        KeepVisible();
    }

    // Tela cheia: uma página por cima do app com outro player, que continua do mesmo ponto e devolve
    // a posição ao sair. Na própria tela cheia, o botão fecha.
    private async void ToggleFullScreen()
    {
        if (IsFullScreen)
        {
            FullScreenClosing?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (Player is not { Source: not null } player || Popups.PageLocator.FindPage(this) is not { } page) return;
        var wasPlaying = player.CurrentState == MediaElementState.Playing;
        player.Pause();
        var fullScreen = new VideoFullScreenPage(player.Source, player.Position, wasPlaying, player.Speed, player.ShouldMute, player.ShouldLoopPlayback, player.Aspect);
        fullScreen.Closed += async (_, result) =>
        {
            // No Android a página de baixo é descarregada enquanto a modal está aberta: espera o
            // player voltar à tela antes de pular (antes disso, o SeekTo não retorna).
            if (!player.IsLoaded)
            {
                var loaded = new TaskCompletionSource();
                void OnLoaded(object? s, EventArgs e) => loaded.TrySetResult();
                player.Loaded += OnLoaded;
                await Task.WhenAny(loaded.Task, Task.Delay(3000));
                player.Loaded -= OnLoaded;
            }
            await Task.WhenAny(player.SeekTo(result.Position), Task.Delay(1500));
            if (result.Playing) player.Play();
        };
        await Modal.PushAsync(page.Navigation, fullScreen);
    }

    /// <summary>Na tela cheia, pediram para sair.</summary>
    public event EventHandler? FullScreenClosing;

    private void KeepVisible()
    {
        ShowControls(true);
        _hideTimer ??= Dispatcher.CreateTimer();
        _hideTimer.Stop();
        _hideTimer.Interval = TimeSpan.FromSeconds(2.5);
        _hideTimer.IsRepeating = false;
        _hideTimer.Tick -= OnHideTick;
        _hideTimer.Tick += OnHideTick;
        _hideTimer.Start();
    }

    private void OnHideTick(object? sender, EventArgs e)
    {
        if (Player?.CurrentState == MediaElementState.Playing && !_seeking && !Accessible.IsReaderOn) ShowControls(false);
    }

    private void ShowControls(bool show)
    {
        if (_bar.IsVisible == show) return;
        _bar.IsVisible = _top.IsVisible = show;
        if (show && Player?.CurrentState == MediaElementState.Playing) Dispatcher.Dispatch(KeepVisible);
    }

    private static string Format(TimeSpan time) => $"{(int)time.TotalMinutes}:{time.Seconds:00}";

    private static void StyleSlider(Slider slider)
    {
        slider.SetThemeColor(Slider.MinimumTrackColorProperty, "Accent");
        slider.MaximumTrackColor = Colors.White.WithAlpha(0.6f);
        slider.ThumbColor = Colors.White;
    }

    private static MauiIcon Icon(FluentIcons glyph, double size) => new()
    {
        Icon = glyph,
        IconSize = size,
        IconColor = Colors.White,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    private static Border Round(View content, double size, string description, Action action)
    {
        var button = new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
            BackgroundColor = Colors.Transparent,
            VerticalOptions = LayoutOptions.Center,
            Content = content,
        };
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(action) });
        SemanticProperties.SetDescription(button, description);
        Motion.SetPress(button, true);
        return button;
    }
}
// /snippet:control.videocontrols
