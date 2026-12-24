#if WINDOWS
using Windows.Globalization;
using Windows.Media.SpeechRecognition;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.systemengine.windows
public sealed partial class SystemEngine
{
    private SpeechRecognizer? _recognizer;
    private bool _running;

    public partial async Task StartAsync(CancellationToken cancel)
    {
        var recognizer = _recognizer = new SpeechRecognizer(new Language(_language));
        recognizer.Constraints.Add(new SpeechRecognitionTopicConstraint(SpeechRecognitionScenario.Dictation, "ditado"));
        recognizer.HypothesisGenerated += (_, e) => Partial?.Invoke(e.Hypothesis.Text);
        // O Windows não diz o volume, só quando percebe voz: serve para a onda não ficar parada.
        recognizer.StateChanged += (_, e) => Level?.Invoke(e.State == SpeechRecognizerState.SpeechDetected ? 0.6 : 0);
        recognizer.ContinuousRecognitionSession.ResultGenerated += (_, e) =>
        {
            if (e.Result.Status == SpeechRecognitionResultStatus.Success) Final?.Invoke([.. e.Result.GetAlternates(MaxGuesses).Select(guess => guess.Text)]);
        };
        recognizer.ContinuousRecognitionSession.Completed += (_, e) =>
        {
            _running = false;
            Failed?.Invoke(e.Status == SpeechRecognitionResultStatus.Success ? EarTrouble.NothingHeard : EarTroubles.FromText(e.Status.ToString()));
        };

        var ready = await recognizer.CompileConstraintsAsync().AsTask(cancel);
        if (ready.Status != SpeechRecognitionResultStatus.Success) throw new InvalidOperationException(ready.Status.ToString());
        await recognizer.ContinuousRecognitionSession.StartAsync().AsTask(cancel);
        _running = true;
    }

    public partial async Task StopAsync()
    {
        if (!_running) return;
        _running = false;
        await _recognizer!.ContinuousRecognitionSession.StopAsync();
    }

    public partial ValueTask DisposeAsync()
    {
        _recognizer?.Dispose();
        _recognizer = null;
        return ValueTask.CompletedTask;
    }
}
// /snippet:control.systemengine.windows
#endif
