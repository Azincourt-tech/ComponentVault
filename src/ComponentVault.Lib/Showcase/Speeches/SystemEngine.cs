namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.systemengine
/// <summary>
/// O reconhecedor do próprio sistema, sem biblioteca no meio. É o que dá o volume da voz, os outros palpites para a
/// mesma frase e a lista de palavras esperadas, que o Toolkit não repassa.
/// </summary>
/// <param name="expected">Nomes que a pessoa deve dizer (do cardápio, da casa...). O Android 13 ou mais novo dá preferência a eles.</param>
/// <param name="recording">Uma gravação no lugar do microfone. Só onde <see cref="ReadsRecordings"/>.</param>
public sealed partial class SystemEngine(string language = "pt-BR", IReadOnlyList<string>? expected = null, WavFile? recording = null) : ISpeechEngine, IAsyncDisposable
{
    private const int MaxGuesses = 5;
    private readonly string _language = language;
    private readonly IReadOnlyList<string> _expected = expected ?? [];
    private readonly WavFile? _recording = recording;

    /// <summary>O Android 13 ou mais novo aceita uma gravação; o Windows, não.</summary>
    public static bool ReadsRecordings => OperatingSystem.IsAndroidVersionAtLeast(33);

    public event Action<string>? Partial;
    public event Action<IReadOnlyList<string>>? Final;
    public event Action<double>? Level;
    public event Action<EarTrouble>? Failed;

    public partial Task StartAsync(CancellationToken cancel);
    public partial Task StopAsync();
    public partial ValueTask DisposeAsync();
}
// /snippet:control.systemengine
