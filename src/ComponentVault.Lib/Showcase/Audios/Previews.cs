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
        Unloaded += (_, _) => Player.Pause();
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
        Unloaded += (_, _) => Player.Pause();
    }

    // snippet:audio.styled.code
    // A tela acompanha o MediaElement: ícone de tocar/pausar, posição e tempos.
    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState))) return;
        Dispatcher.Dispatch(() =>
        {
            PlayIcon.Icon = Player.CurrentState == MediaElementState.Playing ? FluentIcons.Pause24 : FluentIcons.Play24;
            PositionLabel.Text = AudioTime.Format(Player.Position);
            DurationLabel.Text = AudioTime.Format(Player.Duration);
            if (!_seeking && Player.Duration > TimeSpan.Zero) Seek.Value = Math.Clamp(Player.Position / Player.Duration, 0, 1);
        });
    }

    private void OnPlayTapped(object? sender, TappedEventArgs e)
    {
        if (Player.CurrentState == MediaElementState.Playing) Player.Pause();
        else Player.Play();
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
        if (_speed == 0) SpeedLabel.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        else SpeedLabel.SetThemeColor(Label.TextColorProperty, "Accent");
    }

    private void OnLoopTapped(object? sender, TappedEventArgs e)
    {
        Player.ShouldLoopPlayback = !Player.ShouldLoopPlayback;
        LoopIcon.Icon = Player.ShouldLoopPlayback ? FluentIcons.ArrowRepeatAll24 : FluentIcons.ArrowRepeatAllOff24;
        LoopIcon.SetThemeColor(MauiIcons.Core.MauiIcon.IconColorProperty, Player.ShouldLoopPlayback ? "Accent" : "InkSecondary");
    }
    // /snippet:audio.styled.code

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
    private static readonly double[] Speeds = [1, 1.5, 2, 0.75];
    private int _speed;

    public AudioCustomPreview()
    {
        InitializeComponent();
        Player.PropertyChanged += OnPlayerChanged;
        Loaded += async (_, _) =>
        {
            // snippet:audio.custom.code
            await using var wav = await FileSystem.OpenAppPackageFileAsync("faixa_demonstracao.wav");
            await Wave.LoadWavAsync(wav);
            // /snippet:audio.custom.code
        };
        Unloaded += (_, _) => Player.Pause();
    }

    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MediaElement.Position) or nameof(MediaElement.Duration) or nameof(MediaElement.CurrentState))) return;
        Dispatcher.Dispatch(() =>
        {
            var playing = Player.CurrentState == MediaElementState.Playing;
            PlayIcon.Icon = playing ? FluentIcons.Pause24 : FluentIcons.Play24;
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
    }
}
