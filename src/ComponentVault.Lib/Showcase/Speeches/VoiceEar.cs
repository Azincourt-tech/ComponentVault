namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.voiceear
/// <summary>Quem entende a fala: o Toolkit, o serviço do sistema ou uma frase de exemplo. Os avisos podem vir de qualquer thread.</summary>
public interface ISpeechEngine
{
    /// <summary>A frase inteira até agora, ainda sujeita a mudar.</summary>
    event Action<string>? Partial;

    /// <summary>A frase pronta, com os palpites do mais provável para o menos.</summary>
    event Action<IReadOnlyList<string>>? Final;

    /// <summary>Volume da voz, de 0 a 1. Nem todo motor informa.</summary>
    event Action<double>? Level;

    event Action<EarTrouble>? Failed;

    Task StartAsync(CancellationToken cancel);

    /// <summary>Para de ouvir. A frase pronta ainda pode chegar depois.</summary>
    Task StopAsync();
}

public enum EarState { Idle, Starting, Listening, Hearing, Finishing }

public static class EarStates
{
    /// <summary>O que a tela diz em cada momento. Só "Pode falar" quando o microfone já está ligado: antes disso, o começo da frase se perde.</summary>
    public static string Say(this EarState state, string idle) => state switch
    {
        EarState.Starting => "Ligando o microfone…",
        EarState.Listening => "Pode falar",
        EarState.Hearing => "Ouvindo…",
        EarState.Finishing => "Só um instante…",
        _ => idle,
    };
}

/// <summary>
/// A escuta do começo ao fim, igual para qualquer motor. Cuida do que eles deixam solto: avisa se ninguém falou,
/// não espera para sempre pela frase pronta e, se ela não vier, fica com o que já tinha ouvido.
/// </summary>
public sealed class VoiceEar
{
    public static readonly TimeSpan PatienceForVoice = TimeSpan.FromSeconds(7);
    public static readonly TimeSpan PatienceForResult = TimeSpan.FromSeconds(2);
    private static VoiceEar? s_using; // o microfone é um só: começar a ouvir num lugar encerra o outro

    private readonly Func<ISpeechEngine> _choose;
    private readonly Func<Task<bool>> _allow;
    private readonly Action<Action> _onScreen;
    private readonly TimeProvider _clock;
    private ISpeechEngine? _engine;
    private CancellationTokenSource? _cancel;
    private ITimer? _patience;
    private bool _heardAny;
    private bool _goesOn;
    private int _turn; // aviso atrasado de uma escuta que já acabou é descartado

    public VoiceEar(Func<ISpeechEngine> choose, Func<Task<bool>> allow, Action<Action> onScreen, TimeProvider? clock = null)
    {
        (_choose, _allow, _onScreen, _clock) = (choose, allow, onScreen, clock ?? TimeProvider.System);
    }

    public EarState State { get; private set; }
    public bool IsOn => State != EarState.Idle;
    public string Phrase { get; private set; } = "";
    public EarTrouble Trouble { get; private set; }

    /// <summary>Para ditar: terminou uma frase, já ouve a próxima, até <see cref="StopAsync"/> ou um silêncio longo.</summary>
    public bool KeepsListening { get; set; }

    public event Action? Changed;
    public event Action<string>? Hearing;
    public event Action<IReadOnlyList<string>>? Heard;
    public event Action<double>? Level;

    public Task ToggleAsync() => State switch
    {
        EarState.Idle => StartAsync(),
        EarState.Finishing => Task.CompletedTask,
        _ => StopAsync(),
    };

    /// <param name="engine">Só para esta vez, no lugar do motor de costume (as frases de exemplo usam).</param>
    public async Task StartAsync(ISpeechEngine? engine = null)
    {
        if (IsOn) return;
        s_using?.Cancel();
        s_using = this;
        var turn = ++_turn;
        // Uma frase de exemplo acaba nela mesma: seguir para o microfone ligaria algo que ninguém pediu.
        _goesOn = KeepsListening && engine is null;
        (Phrase, Trouble, _heardAny) = ("", EarTrouble.None, false);
        Move(EarState.Starting);

        // A permissão só é pedida aqui, com a pessoa já tendo tocado no microfone. A frase de exemplo não precisa dela.
        if (engine is null && !await _allow())
        {
            if (turn == _turn) End(EarTrouble.MicrophoneDenied);
            return;
        }

        if (turn == _turn) await ListenAsync(engine ?? _choose());
    }

    private async Task ListenAsync(ISpeechEngine engine)
    {
        var turn = _turn;
        void Now(Action action) => _onScreen(() => { if (turn == _turn) action(); });
        _engine = engine;
        _cancel = new CancellationTokenSource();
        engine.Partial += text => Now(() => OnPartial(text));
        engine.Final += guesses => Now(() => OnFinal(guesses));
        engine.Level += level => Now(() => { if (State is EarState.Listening or EarState.Hearing) Level?.Invoke(Math.Clamp(level, 0, 1)); });
        engine.Failed += trouble => Now(() => OnFailed(trouble));
        try
        {
            await engine.StartAsync(_cancel.Token);
            Now(() =>
            {
                if (State != EarState.Starting) return;
                Move(EarState.Listening);
                Wait(PatienceForVoice, () => OnFailed(EarTrouble.NothingHeard));
            });
        }
        catch (Exception error)
        {
            Now(() => OnFailed(EarTroubles.From(error)));
        }
    }

    /// <summary>Terminou de falar: espera a frase pronta por um instante.</summary>
    public async Task StopAsync()
    {
        if (State is EarState.Idle or EarState.Finishing) return;
        if (State == EarState.Starting) { Cancel(); return; }
        var engine = _engine;
        Move(EarState.Finishing);
        Wait(PatienceForResult, Settle);
        try { if (engine is not null) await engine.StopAsync(); }
        catch (Exception) { /* Parar o que já parou não é problema: o prazo acima resolve. */ }
    }

    /// <summary>Desistiu: nada do que foi dito vale.</summary>
    public void Cancel()
    {
        if (!IsOn) return;
        Phrase = "";
        End(EarTrouble.None);
    }

    private void OnPartial(string text)
    {
        if (!IsOn || string.IsNullOrWhiteSpace(text)) return;
        Phrase = text.Trim();
        if (State != EarState.Finishing)
        {
            Move(EarState.Hearing);
            // Alguns motores não avisam que a frase terminou. Sem novidade por um tempo, ela é dada por pronta.
            Wait(PatienceForVoice, () => _ = StopAsync());
        }

        Hearing?.Invoke(Phrase);
    }

    private void OnFinal(IReadOnlyList<string> guesses)
    {
        if (!IsOn) return;
        string[] clean = [.. guesses.Select(guess => guess.Trim()).Where(guess => guess.Length > 0).Distinct()];
        if (clean.Length == 0) { Settle(); return; }
        var goOn = _goesOn && State != EarState.Finishing;
        Phrase = clean[0];
        if (!goOn)
        {
            End(EarTrouble.None);
            Heard?.Invoke(clean);
            return;
        }

        _heardAny = true;
        // Outra volta com o mesmo motor de costume, sem desligar a tela de escuta entre uma frase e outra.
        Release();
        _turn++;
        Heard?.Invoke(clean);
        if (!IsOn) return; // quem ouviu a frase mandou parar
        Phrase = "";
        Move(EarState.Starting);
        _ = ListenAsync(_choose());
    }

    private void OnFailed(EarTrouble trouble)
    {
        if (!IsOn) return;
        // O motor desistiu, mas já havia texto: melhor entregar o que se ouviu do que perder a frase.
        if (Phrase.Length > 0) Settle();
        // Encerrou sem nenhuma palavra: para o Android é "não entendi", mas quem não falou espera ouvir outra coisa.
        else if (State == EarState.Finishing && trouble == EarTrouble.NotUnderstood) End(_heardAny ? EarTrouble.None : EarTrouble.NothingHeard);
        // No ditado, o silêncio depois da última frase é só o fim.
        else End(_heardAny && trouble is (EarTrouble.NothingHeard or EarTrouble.NotUnderstood) ? EarTrouble.None : trouble);
    }

    private void Settle()
    {
        var phrase = Phrase;
        End(phrase.Length == 0 && !_heardAny ? EarTrouble.NothingHeard : EarTrouble.None);
        if (phrase.Length > 0) Heard?.Invoke([phrase]);
    }

    private void End(EarTrouble trouble)
    {
        _turn++;
        Release();
        if (s_using == this) s_using = null;
        Trouble = trouble;
        Move(EarState.Idle);
    }

    private void Release()
    {
        _patience?.Dispose();
        _patience = null;
        _cancel?.Cancel();
        _cancel = null;
        var engine = _engine;
        _engine = null;
        if (engine is not null) _ = CloseAsync(engine);
    }

    private static async Task CloseAsync(ISpeechEngine engine)
    {
        // A escuta já acabou para a tela: uma falha aqui não tem o que avisar, e o motor é solto mesmo que parar falhe.
        try { await engine.StopAsync(); }
        catch (Exception) { }

        try { if (engine is IAsyncDisposable disposable) await disposable.DisposeAsync(); }
        catch (Exception) { }
    }

    private void Wait(TimeSpan time, Action then)
    {
        var turn = _turn;
        _patience?.Dispose();
        _patience = _clock.CreateTimer(_ => _onScreen(() => { if (turn == _turn) then(); }), null, time, Timeout.InfiniteTimeSpan);
    }

    private void Move(EarState state)
    {
        if (State == state && state == EarState.Hearing) return;
        State = state;
        Changed?.Invoke();
    }
}
// /snippet:control.voiceear

// snippet:control.sampleengine
/// <summary>Uma frase pronta, "falada" palavra por palavra: mostra o componente a quem está sem microfone, e serve nos testes.</summary>
public sealed class SampleEngine(string phrase, TimeProvider? clock = null, params string[] otherGuesses) : ISpeechEngine
{
    private readonly CancellationTokenSource _stop = new();

    public event Action<string>? Partial;
    public event Action<IReadOnlyList<string>>? Final;
    public event Action<double>? Level;
    public event Action<EarTrouble>? Failed { add { } remove { } }

    public Task StartAsync(CancellationToken cancel)
    {
        _ = SpeakAsync(cancel);
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        _stop.Cancel();
        return Task.CompletedTask;
    }

    private async Task SpeakAsync(CancellationToken cancel)
    {
        var words = phrase.Split(' ');
        using var both = CancellationTokenSource.CreateLinkedTokenSource(cancel, _stop.Token);
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500), clock ?? TimeProvider.System, both.Token);
            for (var i = 0; i < words.Length; i++)
            {
                Partial?.Invoke(string.Join(' ', words[..(i + 1)]));
                for (var beat = 0; beat < 3; beat++)
                {
                    // Volume de mentira, com a sílaba do meio mais forte.
                    Level?.Invoke(beat == 1 ? 0.55 + words[i].Length % 5 * 0.1 : 0.3);
                    await Task.Delay(TimeSpan.FromMilliseconds(90), clock ?? TimeProvider.System, both.Token);
                }
            }

            Level?.Invoke(0);
            await Task.Delay(TimeSpan.FromMilliseconds(350), clock ?? TimeProvider.System, both.Token);
            Final?.Invoke([phrase, .. otherGuesses]);
        }
        catch (OperationCanceledException) { /* Pararam no meio: quem ouve fica com o que já chegou. */ }
    }
}
// /snippet:control.sampleengine
