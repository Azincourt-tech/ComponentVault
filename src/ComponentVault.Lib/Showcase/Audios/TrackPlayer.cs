using System.ComponentModel;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;

namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.trackplayer
/// <summary>
/// Liga a fila, o som e o player da tela. Um MediaElement só, que troca de Source: o som não depende da lista nem da
/// tela em que a pessoa está, e por isso continua quando ela muda de lugar.
/// </summary>
public sealed class TrackPlayer
{
    private readonly MediaElement _media;
    private readonly NowPlaying _view;
    private readonly PlayIntent _intent = new();

    public TrackPlayer(MediaElement media, NowPlaying view, PlayQueue queue)
    {
        (_media, _view, Queue) = (media, view, queue);
        _media.PropertyChanged += OnMediaChanged;
        _media.MediaEnded += (_, _) => _view.Dispatcher.Dispatch(OnEnded);
        _view.PlayTapped += (_, _) => Toggle();
        _view.SeekRequested += (_, at) => { if (_media.Duration > TimeSpan.Zero) _ = _media.SeekTo(_media.Duration * at); };
        _view.Dismissed += (_, _) => Stop();
        _view.Moves = direction =>
        {
            if (direction > 0 ? Queue.Next() : Queue.Previous(_media.Position)) { Open(); return true; }
            if (direction < 0) _ = _media.SeekTo(TimeSpan.Zero); // no meio da faixa, "anterior" recomeça a mesma
            return false;
        };
    }

    /// <summary>Mudou a faixa ou o tocar e pausar: a lista marca onde está.</summary>
    public event EventHandler? Changed;

    public PlayQueue Queue { get; }
    public bool IsPlaying => _intent.IsPlaying && Queue.Current is not null;

    /// <summary>Tocar na faixa que já está tocando pausa.</summary>
    public void Pick(int index)
    {
        if (Queue.Index == index) { Toggle(); return; }
        Queue.Start(index);
        Open();
    }

    public void Pause()
    {
        _intent.Pause();
        _media.Pause();
        Tell();
    }

    private void Toggle()
    {
        if (Queue.Current is null) return;
        if (_intent.IsPlaying) { Pause(); return; }
        _intent.Play();
        _media.Play();
        Tell();
    }

    private void Open()
    {
        if (Queue.Current is not { } track) return;
        _intent.Play();
        // O título e o artista aparecem nos controles de mídia do sistema. A Source vai por último, como a lib pede.
        (_media.MetadataTitle, _media.MetadataArtist) = (track.Title, track.Artist);
        _media.ShouldAutoPlay = true;
        _media.Source = MediaSource.FromResource(track.File);
        _view.ShowPosition(TimeSpan.Zero, TimeSpan.Zero);
        _view.Show(track);
        Tell();
        _ = LoadWaveAsync(track);
    }

    private async Task LoadWaveAsync(Track track)
    {
        await using var wav = await FileSystem.OpenAppPackageFileAsync(track.File);
        if (Queue.Current == track) await _view.LoadWaveAsync(wav);
    }

    private void OnEnded()
    {
        if (Queue.Next()) { Open(); return; }
        // Fim da fila: para no começo da última, pronta para tocar de novo.
        _intent.Pause();
        _ = _media.SeekTo(TimeSpan.Zero);
        _media.Pause();
        Tell();
    }

    private void Stop()
    {
        _intent.Pause();
        _media.Pause();
        Queue.Stop();
        Tell();
    }

    private void OnMediaChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MediaElement.Position) or nameof(MediaElement.Duration))
            _view.Dispatcher.Dispatch(() => _view.ShowPosition(_media.Position, _media.Duration));
        else if (e.PropertyName is nameof(MediaElement.CurrentState))
            _view.Dispatcher.Dispatch(() =>
            {
                if (Queue.Current is null) return;
                if (_intent.Report(_media.CurrentState == MediaElementState.Playing, _media.CurrentState == MediaElementState.Paused)) Tell();
            });
    }

    private void Tell()
    {
        _view.IsPlaying = IsPlaying;
        _view.HasNext = Queue.Upcoming is not null;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
// /snippet:control.trackplayer
