using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Videos;

/// <summary>Onde o vídeo estava ao sair da tela cheia, para o player de origem continuar dali.</summary>
public sealed record FullScreenResult(TimeSpan Position, bool Playing);

/// <summary>
/// Vídeo em tela cheia: página modal preta com outro MediaElement que começa do ponto em que o
/// vídeo estava, com as mesmas opções (velocidade, som, repetir, encaixe). No Android a tela deita e
/// as barras do sistema somem; ao sair, tudo volta e a posição é devolvida.
/// </summary>
public class VideoFullScreenPage : ContentPage
{
    private readonly MediaElement _player;
    private readonly TimeSpan _start;
    private readonly bool _play;
    private bool _closing;

    public VideoFullScreenPage(MediaSource source, TimeSpan start, bool play, double speed, bool mute, bool loop, Aspect aspect)
    {
        _start = start;
        _play = play;
        BackgroundColor = Colors.Black;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None);
        _player = new MediaElement
        {
            Source = source,
            ShouldShowPlaybackControls = false,
            Speed = speed,
            ShouldMute = mute,
            ShouldLoopPlayback = loop,
            Aspect = aspect,
        };
        var controls = new VideoControls { Player = _player, IsFullScreen = true };
        controls.FullScreenClosing += async (_, _) => await Close();
        Content = new Grid { Children = { _player, controls } };
        SoundOff.WhenAway(this, _player.Pause);
        // Girar a tela traz as barras do sistema de volta: esconde de novo depois de cada giro.
        SizeChanged += (_, _) => { if (!_closing) SetImmersive(true); };
    }

    /// <summary>A página fechou: onde o vídeo parou e se estava tocando.</summary>
    public event EventHandler<FullScreenResult>? Closed;

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SetImmersive(true);
        await Task.Delay(250); // o player precisa abrir o arquivo antes de pular para o ponto
        await _player.SeekTo(_start);
        if (_play) _player.Play();
    }

    protected override bool OnBackButtonPressed()
    {
        _ = Close();
        return true;
    }

    private async Task Close()
    {
        if (_closing) return;
        _closing = true;
        var result = new FullScreenResult(_player.Position, _player.CurrentState == CommunityToolkit.Maui.Core.MediaElementState.Playing);
        _player.Stop();
        SetImmersive(false);
        await Navigation.PopModalAsync(false);
        Closed?.Invoke(this, result);
    }

    // Android: deita a tela e esconde as barras do sistema enquanto a página está aberta.
    private static void SetImmersive(bool on) => Immersive.Set(on, landscape: true);
}
