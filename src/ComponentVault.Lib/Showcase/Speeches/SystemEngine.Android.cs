#if ANDROID
using Android.Content;
using Android.OS;
using Android.Speech;
using System.Runtime.Versioning;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.systemengine.android
public sealed partial class SystemEngine
{
    private SpeechRecognizer? _recognizer;

    // O SpeechRecognizer só aceita ordens da thread da tela.
    public partial Task StartAsync(CancellationToken cancel) => MainThread.InvokeOnMainThreadAsync(() =>
    {
        cancel.ThrowIfCancellationRequested();
        var context = Android.App.Application.Context;
        if (!SpeechRecognizer.IsRecognitionAvailable(context)) throw new FeatureNotSupportedException();

        var intent = new Intent(RecognizerIntent.ActionRecognizeSpeech)
            .PutExtra(RecognizerIntent.ExtraLanguageModel, RecognizerIntent.LanguageModelFreeForm)
            .PutExtra(RecognizerIntent.ExtraLanguage, _language)
            .PutExtra(RecognizerIntent.ExtraPartialResults, true)
            .PutExtra(RecognizerIntent.ExtraMaxResults, MaxGuesses);
        if (OperatingSystem.IsAndroidVersionAtLeast(33) && _expected.Count > 0) intent.PutStringArrayListExtra(RecognizerIntent.ExtraBiasingStrings, [.. _expected]);

        if (OperatingSystem.IsAndroidVersionAtLeast(33) && _recording is not null) Play(intent, _recording);

        _recognizer = SpeechRecognizer.CreateSpeechRecognizer(context) ?? throw new FeatureNotSupportedException();
        _recognizer.SetRecognitionListener(new Listener(this));
        _recognizer.StartListening(intent);
    });

    // O serviço de fala roda em outro processo: a gravação vai por um cano, no lugar do som do microfone.
    [SupportedOSPlatform("android33.0")]
    private static void Play(Intent intent, WavFile recording)
    {
        var pipe = ParcelFileDescriptor.CreatePipe()!;
        intent.PutExtra(RecognizerIntent.ExtraAudioSource, pipe[0])
            .PutExtra(RecognizerIntent.ExtraAudioSourceChannelCount, recording.Channels)
            .PutExtra(RecognizerIntent.ExtraAudioSourceEncoding, (int)Android.Media.Encoding.Pcm16bit)
            .PutExtra(RecognizerIntent.ExtraAudioSourceSamplingRate, recording.Rate);
        _ = Task.Run(() =>
        {
            try
            {
                using var output = new ParcelFileDescriptor.AutoCloseOutputStream(pipe[1]);
                output.Write(recording.Samples);
            }
            catch (Java.IO.IOException) { /* O serviço fechou o cano: desistiram no meio. */ }
        });
    }

    public partial Task StopAsync() => MainThread.InvokeOnMainThreadAsync(() => _recognizer?.StopListening());

    // Sem o Destroy, a ligação com o serviço fica aberta e a próxima escuta pode receber "ocupado".
    public partial ValueTask DisposeAsync() => new(MainThread.InvokeOnMainThreadAsync(() =>
    {
        _recognizer?.Destroy();
        _recognizer = null;
    }));

    private sealed class Listener(SystemEngine engine) : Java.Lang.Object, IRecognitionListener
    {
        public void OnPartialResults(Bundle? partialResults) { if (Read(partialResults) is [var best, ..]) engine.Partial?.Invoke(best); }
        public void OnResults(Bundle? results) => engine.Final?.Invoke(Read(results));
        public void OnError(SpeechRecognizerError error) => engine.Failed?.Invoke(EarTroubles.FromText(error.ToString()));

        // Vem em decibéis, de uns -2 (silêncio) a 10 (voz perto do microfone).
        public void OnRmsChanged(float rmsdB) => engine.Level?.Invoke((rmsdB + 2) / 12);

        public void OnReadyForSpeech(Bundle? @params) { }
        public void OnBeginningOfSpeech() { }
        public void OnEndOfSpeech() { }
        public void OnBufferReceived(byte[]? buffer) { }
        public void OnEvent(int eventType, Bundle? @params) { }

        private static IReadOnlyList<string> Read(Bundle? bundle) => [.. bundle?.GetStringArrayList(SpeechRecognizer.ResultsRecognition) ?? []];
    }
}
// /snippet:control.systemengine.android
#endif
