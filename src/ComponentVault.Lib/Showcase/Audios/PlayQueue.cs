namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.playqueue
/// <param name="From">Primeira cor da capa.</param>
/// <param name="To">Última cor da capa, que também tinge o player aberto.</param>
public sealed record Track(string Title, string Artist, string File, string From, string To, CoverPattern Pattern = CoverPattern.Sun);

/// <summary>O desenho por cima do degradê da capa.</summary>
public enum CoverPattern { Sun, Rain, Rails }

/// <summary>A fila: o que toca agora, o que vem depois e o que "anterior" quer dizer em cada momento.</summary>
public sealed class PlayQueue(IReadOnlyList<Track> tracks)
{
    /// <summary>Depois disto, "anterior" recomeça a faixa: é o que se espera de quem já está no meio dela.</summary>
    public static readonly TimeSpan RestartAfter = TimeSpan.FromSeconds(3);

    public IReadOnlyList<Track> Tracks { get; } = tracks;
    public int Index { get; private set; } = -1;
    public bool Loops { get; set; }
    public Track? Current => Index < 0 ? null : Tracks[Index];

    /// <summary>A próxima faixa; nula quando a de agora é a última e a fila não repete.</summary>
    public Track? Upcoming => After() is { } index ? Tracks[index] : null;

    public void Start(int index) => Index = Math.Clamp(index, 0, Tracks.Count - 1);

    public void Stop() => Index = -1;

    /// <summary>Falso no fim da fila: fica onde está.</summary>
    public bool Next()
    {
        if (After() is not { } index) return false;
        Index = index;
        return true;
    }

    /// <summary>Falso quando é a mesma faixa que recomeça.</summary>
    public bool Previous(TimeSpan position)
    {
        if (Index < 0 || position >= RestartAfter) return false;
        if (Index == 0 && !Loops) return false;
        Index = Index == 0 ? Tracks.Count - 1 : Index - 1;
        return true;
    }

    private int? After()
    {
        if (Index < 0) return null;
        if (Index + 1 < Tracks.Count) return Index + 1;
        return Loops ? 0 : null;
    }
}
// /snippet:control.playqueue

// snippet:control.playintent
/// <summary>
/// O que a pessoa quer, tocar ou pausar, separado do que o player está fazendo. Ao trocar de faixa ele passa por
/// "carregando" e "em pausa", e o botão não pode piscar por isso; mas uma pausa que veio de fora (tecla de mídia,
/// fone, uma ligação) precisa chegar até ele.
/// </summary>
public sealed class PlayIntent
{
    private bool _waiting; // pediu para tocar, e o player ainda não começou

    public bool IsPlaying { get; private set; }

    public void Play() => (IsPlaying, _waiting) = (true, true);

    public void Pause() => (IsPlaying, _waiting) = (false, false);

    /// <summary>O player avisou o estado dele. Verdadeiro quando isso muda o que a tela deve mostrar.</summary>
    public bool Report(bool plays, bool isPaused)
    {
        if (plays)
        {
            _waiting = false;
            if (IsPlaying) return false;
            IsPlaying = true; // retomaram de fora
            return true;
        }
        if (!isPaused || _waiting || !IsPlaying) return false;
        IsPlaying = false;
        return true;
    }
}
// /snippet:control.playintent
