using System.Globalization;
using CommunityToolkit.Maui.Media;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.toolkitengine
/// <summary>
/// O SpeechToText do CommunityToolkit.Maui atrás da mesma interface dos outros motores. A diferença que ele não
/// esconde: no Android cada aviso traz a frase inteira; no Windows, só o pedaço novo, e o fim vem sem espaço entre eles.
/// </summary>
public sealed class ToolkitEngine(string language = "pt-BR", TimeSpan? silence = null, bool offline = false) : ISpeechEngine, IAsyncDisposable
{
    private readonly ISpeechToText _speech = offline ? OfflineSpeechToText.Default : SpeechToText.Default;
    private readonly List<string> _pieces = [];

    public event Action<string>? Partial;
    public event Action<IReadOnlyList<string>>? Final;
    public event Action<double>? Level { add { } remove { } } // o Toolkit não informa o volume
    public event Action<EarTrouble>? Failed;

    public Task StartAsync(CancellationToken cancel)
    {
        _speech.RecognitionResultUpdated += OnUpdated;
        _speech.RecognitionResultCompleted += OnCompleted;
        var options = new SpeechToTextOptions
        {
            Culture = CultureInfo.GetCultureInfo(language),
            ShouldReportPartialResults = true,
            AutoStopSilenceTimeout = silence ?? TimeSpan.MaxValue, // o padrão do Toolkit: só para quando mandam
        };
        // No Android, a fala só pode ser ligada pela thread da tela.
        return MainThread.IsMainThread ? _speech.StartListenAsync(options, cancel) : MainThread.InvokeOnMainThreadAsync(() => _speech.StartListenAsync(options, cancel));
    }

    public Task StopAsync() => MainThread.IsMainThread ? _speech.StopListenAsync() : MainThread.InvokeOnMainThreadAsync(() => _speech.StopListenAsync());

    // O SpeechToText é um só para o app inteiro: sem se desligar, este motor ouviria a próxima escuta.
    public ValueTask DisposeAsync()
    {
        _speech.RecognitionResultUpdated -= OnUpdated;
        _speech.RecognitionResultCompleted -= OnCompleted;
        return ValueTask.CompletedTask;
    }

    private void OnUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e)
    {
        if (!OperatingSystem.IsWindows())
        {
            Partial?.Invoke(e.RecognitionResult);
            return;
        }

        _pieces.Add(e.RecognitionResult.Trim());
        Partial?.Invoke(string.Join(' ', _pieces));
    }

    private void OnCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e)
    {
        var result = e.RecognitionResult;
        if (_pieces.Count > 0) Final?.Invoke([string.Join(' ', _pieces)]);
        else if (result is { IsSuccessful: true, Text.Length: > 0 }) Final?.Invoke([result.Text]);
        else if (EarTroubles.From(result.Exception) is var trouble and not EarTrouble.None) Failed?.Invoke(trouble);
        else Failed?.Invoke(EarTrouble.NothingHeard);
    }
}
// /snippet:control.toolkitengine
