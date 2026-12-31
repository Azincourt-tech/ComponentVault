using System.Diagnostics;
using System.Globalization;
using System.Text;
using ComponentVault.Lib.Theming;
using SkiaSharp;
using SkiaSharp.Skottie;
using SkiaSharp.Views.Maui;
using Animation = SkiaSharp.Skottie.Animation;

namespace ComponentVault.Lib.Showcase.Lotties;

[ShowcasePreview("lottie.skottie")]
public partial class LottieSkottiePreview : ContentView
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    // snippet:lottie.skottie.code
    private readonly Stopwatch _sinceFrame = new();
    private readonly IDispatcherTimer _timer;
    private Animation? _animation;
    private double _seconds;
    private bool _moving; // quem mexe no controle deslizante é o relógio, não a pessoa
    private int _opening;

    public LottieSkottiePreview()
    {
        InitializeComponent();
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(16);
        _timer.Tick += (_, _) => Tick();
        Samples.Items = ["Um dia", "Enviar", "Ondas"];
        Loaded += (_, _) => { if (_animation is null) OnSampleChanged(this, Samples.SelectedIndex); };
        Unloaded += (_, _) => Play(false);
    }

    private async void OnSampleChanged(object? sender, int index)
    {
        var file = new[] { "lottie_dia.json", "lottie_enviar.json", "lottie_ondas.json" }[index];
        await OpenAsync(() => FileSystem.OpenAppPackageFileAsync(file));
    }

    private async void OnPickClicked(object? sender, EventArgs e)
    {
        if (await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Animação .json ou .lottie" }) is { } file)
            await OpenAsync(file.OpenReadAsync);
    }

    private async Task OpenAsync(Func<Task<Stream>> open)
    {
        var opening = ++_opening;
        Problem.IsVisible = false;
        try
        {
            await using var stream = await open();
            var file = await LottieFile.ReadAsync(stream);
            if (opening != _opening) return;

            var (animation, stats) = LottieReader.Read(file.Json);
            _animation?.Dispose();
            _animation = animation;
            Facts.Text = Describe(file, stats);
            Seek(0);
            Play(!ReducedMotion.IsOn);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Problem.Text = e.Message;
            Problem.IsVisible = true;
        }
    }

    private void Tick()
    {
        if (_animation is not { } animation) return;
        var next = _seconds + _sinceFrame.Elapsed.TotalSeconds;
        _sinceFrame.Restart();
        Seek(next % animation.Duration.TotalSeconds);
    }

    private void Seek(double seconds)
    {
        if (_animation is not { } animation) return;
        _seconds = seconds;
        _moving = true;
        Position.Value = seconds / animation.Duration.TotalSeconds;
        _moving = false;
        TimeLabel.Text = string.Format(Portuguese, "{0:0.0} de {1:0.0} s", seconds, animation.Duration.TotalSeconds);
        Canvas.InvalidateSurface();
    }

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        e.Surface.Canvas.Clear();
        if (_animation is not { } animation) return;

        // O Render estica até o retângulo: a proporção é conta de quem chama.
        var scale = Math.Min(e.Info.Width / animation.Size.Width, e.Info.Height / animation.Size.Height);
        var (width, height) = (animation.Size.Width * scale, animation.Size.Height * scale);
        animation.SeekFrameTime(_seconds);
        animation.Render(e.Surface.Canvas, SKRect.Create((e.Info.Width - width) / 2, (e.Info.Height - height) / 2, width, height));
    }

    private void OnPositionChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_moving || _animation is not { } animation) return;
        Play(false);
        Seek(e.NewValue * animation.Duration.TotalSeconds);
    }

    private void OnPlayClicked(object? sender, EventArgs e) => Play(!_timer.IsRunning);

    private void Play(bool on)
    {
        _sinceFrame.Restart();
        if (on) _timer.Start();
        else _timer.Stop();
        PlayButton.Text = on ? "Pausar" : "Tocar";
    }
    // /snippet:lottie.skottie.code

    private static string Describe(LottieFile file, AnimationBuilderStats stats)
    {
        var text = new StringBuilder();
        text.AppendLine(Portuguese, $"{file.Width:0} × {file.Height:0}, {file.Fps:0.#} quadros por segundo, {file.Duration:0.0} s");
        text.AppendLine(Portuguese, $"{file.Json.Length / 1024.0:0.0} KB, {file.Layers} camadas, {stats.AnimatorCount} propriedades animadas");
        text.Append(Portuguese, $"Lida em {stats.TotalLoadTime.TotalMilliseconds:0.0} ms");
        if (file.Markers.Count > 0) text.AppendLine().Append("Trechos: ").AppendJoin(", ", file.Markers.Select(m => m.Name));
        return text.ToString();
    }
}

[ShowcasePreview("lottie.custom")]
public partial class LottieCustomPreview : ContentView
{
    private bool _liked;
    private bool _resume;
    private double _grabbedAt;

    public LottieCustomPreview()
    {
        InitializeComponent();
        PlayButton.IsVisible = PlayOptions.IsVisible = !ReducedMotion.IsOn; // sem movimento, tocar não faria nada: fica o arrasto
        Speeds.Items = ["0,5×", "1×", "2×", "−1×"];
        Speeds.SelectedIndex = 1;
        Repeats.Items = ["Uma vez", "Sem parar", "Vai e volta"];
        Repeats.SelectedIndex = 1;
    }

    // snippet:lottie.scene.code
    private void OnSceneOpened(object? sender, EventArgs e) => Scene.Progress = 0.29; // o sol acabou de nascer

    private void OnSceneTapped(object? sender, TappedEventArgs e)
    {
        if (Scene.IsPlaying) Scene.Pause();
        else Scene.Play();
    }

    // O ícone é uma animação só: para a frente vira pausa, para trás volta a ser o triângulo.
    private void OnScenePlayingChanged(object? sender, EventArgs e)
    {
        PlayIcon.Speed = Scene.IsPlaying ? 1 : -1;
        PlayIcon.Play();
        SemanticProperties.SetDescription(PlayButton, Scene.IsPlaying ? "Pausar" : "Tocar");
    }

    private void OnSceneMoved(object? sender, EventArgs e)
    {
        var minutes = (int)Math.Round(Scene.Progress * 24 * 60) % (24 * 60);
        Clock.Text = $"{minutes / 60:00}:{minutes % 60:00}";
        // Sem arrastar: cada passo anda uma hora. Quieto, porque a hora também anda sozinha.
        Accessible.SetRange(SceneArea, new AccessibleRange(0, 1, Scene.Progress, Clock.Text, by =>
        {
            Scene.Pause();
            Scene.Progress = Math.Clamp(Scene.Progress + by / 24.0, 0, 1);
            SemanticScreenReader.Announce(Clock.Text);
        }) { IsQuiet = true });
    }

    private void OnScenePan(object? sender, PanUpdatedEventArgs e)
    {
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                (_resume, _grabbedAt) = (Scene.IsPlaying, Scene.Progress);
                Scene.Pause();
                break;
            case GestureStatus.Running:
                Scene.Progress = _grabbedAt + e.TotalX / SceneFrame.Width;
                break;
            default:
                if (_resume) Scene.Play();
                break;
        }
    }

    private void OnSpeedChanged(object? sender, int index) => Scene.Speed = new[] { 0.5, 1, 2, -1 }[index];

    private void OnRepeatChanged(object? sender, int index) => Scene.Repeat = (LottieRepeat)index;

    // A altura acompanha a largura, na proporção do arquivo (400 × 240).
    private void OnSceneSizeChanged(object? sender, EventArgs e)
    {
        var height = SceneFrame.Width * 0.6;
        if (height > 0 && Math.Abs(SceneFrame.HeightRequest - height) > 1) Dispatcher.Dispatch(() => SceneFrame.HeightRequest = height);
    }
    // /snippet:lottie.scene.code

    // snippet:lottie.send.code
    private async void OnSendClicked(object? sender, EventArgs e) => await SendAsync(works: true);

    private async void OnFailClicked(object? sender, EventArgs e) => await SendAsync(works: false);

    private async Task SendAsync(bool works)
    {
        SendButton.IsEnabled = FailButton.IsEnabled = false;
        (SendIcon.Opacity, Sending.Opacity) = (0, 1);
        SendStatus.Text = "Enviando…";
        _ = Sending.PlayAsync("carregando", LottieRepeat.Loop); // sem esperar: só acaba quando outro trecho entra
        await Task.Delay(1900); // aqui entra o envio de verdade

        SendStatus.Text = works ? "Enviado" : "Não deu para enviar. Tente de novo.";
        await Sending.PlayAsync(works ? "certo" : "errado");
        SendButton.IsEnabled = FailButton.IsEnabled = true;
    }
    // /snippet:lottie.send.code

    // snippet:lottie.like.code
    private async void OnLikeTapped(object? sender, TappedEventArgs e)
    {
        _liked = !_liked;
        LikeLabel.Text = _liked ? "Você curtiu" : TapWord.Say("Toque para curtir");
        Accessible.SetIsOn(LikeButton, _liked);
        await Like.PlayAsync(_liked ? "ligar" : "desligar"); // um toque novo interrompe o trecho anterior
    }
    // /snippet:lottie.like.code
}
