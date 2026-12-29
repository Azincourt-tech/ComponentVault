using System.Diagnostics;
using ComponentVault.Lib.Theming;
using SkiaSharp;
using SkiaSharp.Skottie;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;
using Animation = SkiaSharp.Skottie.Animation;

namespace ComponentVault.Lib.Showcase.Lotties;

// snippet:control.lottie
/// <summary>
/// Animação Lottie desenhada pelo Skottie. Toca a animação inteira ou um trecho com nome (<see cref="PlayAsync"/>),
/// em qualquer velocidade, e deixa o dedo levar a posição (<see cref="Progress"/>). Com "reduzir movimento" ligado,
/// mostra direto o quadro final do que tocaria. Fora da tela, para.
/// </summary>
public class LottieView : SKCanvasView
{
    private const string Ticking = "Lottie";

    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source), typeof(string), typeof(LottieView), null, propertyChanged: (b, _, _) => _ = ((LottieView)b).OpenAsync());

    public static readonly BindableProperty UsesThemeColorsProperty = BindableProperty.Create(
        nameof(UsesThemeColors), typeof(bool), typeof(LottieView), false, propertyChanged: (b, _, _) => ((LottieView)b).Rebuild());

    public static readonly BindableProperty AutoPlayProperty = BindableProperty.Create(nameof(AutoPlay), typeof(bool), typeof(LottieView), true);

    public static readonly BindableProperty RepeatProperty = BindableProperty.Create(
        nameof(Repeat), typeof(LottieRepeat), typeof(LottieView), LottieRepeat.Loop, propertyChanged: (b, _, v) => ((LottieView)b)._clock.Repeat = (LottieRepeat)v);

    public static readonly BindableProperty SpeedProperty = BindableProperty.Create(
        nameof(Speed), typeof(double), typeof(LottieView), 1d, propertyChanged: (b, _, v) => ((LottieView)b)._clock.Speed = (double)v);

    private readonly LottieClock _clock = new();
    private readonly Stopwatch _sinceFrame = new();
    private Animation? _animation;
    private LottieFile? _file;
    private TaskCompletionSource<bool>? _playing;
    private int _opening;
    private bool _wasPlaying;

    public LottieView()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Arquivo de Resources/Raw.</summary>
    public string? Source { get => (string?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>Usa as cores do tema no que o arquivo marcou com "tema:" (veja <see cref="LottieTint"/>).</summary>
    public bool UsesThemeColors { get => (bool)GetValue(UsesThemeColorsProperty); set => SetValue(UsesThemeColorsProperty, value); }

    /// <summary>Começa sozinha ao abrir.</summary>
    public bool AutoPlay { get => (bool)GetValue(AutoPlayProperty); set => SetValue(AutoPlayProperty, value); }

    public LottieRepeat Repeat { get => (LottieRepeat)GetValue(RepeatProperty); set => SetValue(RepeatProperty, value); }

    /// <summary>1 é a velocidade do arquivo; negativa toca de trás para a frente.</summary>
    public double Speed { get => (double)GetValue(SpeedProperty); set => SetValue(SpeedProperty, value); }

    public bool IsPlaying { get; private set; }

    /// <summary>De 0 a 1, dentro do trecho. Mudar por fora não toca nem pausa.</summary>
    public double Progress
    {
        get => _clock.Progress;
        set
        {
            _clock.Progress = value;
            Moved?.Invoke(this, EventArgs.Empty);
            InvalidateSurface();
        }
    }

    /// <summary>O arquivo abriu. É a hora de escolher um ponto de partida que não seja o começo.</summary>
    public event EventHandler? Opened;

    /// <summary>A posição mudou, tocando ou pelo <see cref="Progress"/>.</summary>
    public event EventHandler? Moved;

    /// <summary>Começou a tocar ou parou.</summary>
    public event EventHandler? PlayingChanged;

    /// <summary>Continua de onde está; se já acabou, recomeça.</summary>
    public void Play()
    {
        if (_animation is null) return;
        if (_clock.IsEnded) _clock.Restart();
        Start();
    }

    public void Pause() => Stop(finished: false);

    /// <summary>
    /// Toca um trecho com nome (ou tudo, com nulo). Termina quando ele acaba, com verdadeiro, ou quando outra
    /// coisa o interrompe, com falso. Um trecho que se repete só termina interrompido.
    /// </summary>
    public Task<bool> PlayAsync(string? marker, LottieRepeat repeat = LottieRepeat.Once)
    {
        if (_file is null) return Task.FromResult(false);

        Stop(finished: false);
        var part = marker is null ? null : _file.Find(marker) ?? throw new ArgumentException($"O arquivo não tem o trecho \"{marker}\".", nameof(marker));
        Repeat = repeat;
        _clock.Play(part?.Start ?? 0, part?.End ?? _file.Duration);
        var playing = _playing = new TaskCompletionSource<bool>();
        Start();
        return playing.Task;
    }

    private async Task OpenAsync()
    {
        var opening = ++_opening;
        Stop(finished: false);
        if (Source is not { Length: > 0 } source) return;

        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(source);
            var file = await LottieFile.ReadAsync(stream);
            if (opening != _opening) return; // pediram outra enquanto esta abria

            _file = file;
            _clock.Play(0, file.Duration);
            Rebuild();
            Opened?.Invoke(this, EventArgs.Empty);
            if (AutoPlay) { if (IsLoaded) Start(); else _wasPlaying = true; }
        }
        catch (Exception e) when (e is IOException or InvalidDataException)
        {
            Debug.WriteLine($"[ComponentVault] Lottie {source}: {e.Message}");
        }
    }

    // A cor entra no arquivo antes da leitura: para trocar de tema, a animação é lida de novo, na mesma posição.
    private void Rebuild()
    {
        if (_file is null) return;

        var json = UsesThemeColors ? LottieTint.Apply(_file.Json, ThemeColor) : _file.Json;
        var (animation, _) = LottieReader.Read(json);
        _animation?.Dispose();
        _animation = animation;
        InvalidateSurface();
    }

    private (double, double, double)? ThemeColor(string key)
    {
        var color = ThemeColors.ResolveFrom(this, key, Colors.Transparent);
        return color.Alpha == 0 ? null : (color.Red, color.Green, color.Blue);
    }

    private void Start()
    {
        if (ReducedMotion.IsOn)
        {
            // Sem movimento: o que toca uma vez mostra o fim; o que se repete, o quadro em que está.
            if (_clock.Repeat == LottieRepeat.Once) Progress = _clock.Speed < 0 ? 0 : 1;
            else Progress = _clock.Progress;
            if (_clock.Repeat == LottieRepeat.Once) Stop(finished: true);
            return;
        }
        if (IsPlaying) return;

        _sinceFrame.Restart();
        SetPlaying(true);
        new Microsoft.Maui.Controls.Animation(_ => Tick()).Commit(this, Ticking, length: 1000, repeat: () => IsPlaying);
    }

    private void Tick()
    {
        if (!IsPlaying) return;

        _clock.Advance(_sinceFrame.Elapsed.TotalSeconds);
        _sinceFrame.Restart();
        InvalidateSurface();
        Moved?.Invoke(this, EventArgs.Empty);
        if (_clock.IsEnded) Stop(finished: true);
    }

    private void Stop(bool finished)
    {
        SetPlaying(false);
        this.AbortAnimation(Ticking);
        var playing = _playing;
        _playing = null;
        playing?.TrySetResult(finished);
    }

    private void SetPlaying(bool value)
    {
        if (IsPlaying == value) return;
        IsPlaying = value;
        PlayingChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        ThemeColors.PaletteChanged += OnPaletteChanged;
        if (UsesThemeColors && _animation is not null) Rebuild(); // o tema pode ter mudado enquanto estava fora
        if (_wasPlaying && _animation is not null) Start();
        _wasPlaying = false;
    }

    // Só pausa o quadro a quadro: quem espera o fim do trecho continua esperando se a página voltar.
    private void OnUnloaded(object? sender, EventArgs e)
    {
        ThemeColors.PaletteChanged -= OnPaletteChanged;
        _wasPlaying = IsPlaying;
        SetPlaying(false);
        this.AbortAnimation(Ticking);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (UsesThemeColors) Rebuild();
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        base.OnPaintSurface(e);
        var canvas = e.Surface.Canvas;
        canvas.Clear();
        if (_animation is not { } animation) return;

        animation.SeekFrameTime(_clock.Position);
        var scale = Math.Min(e.Info.Width / animation.Size.Width, e.Info.Height / animation.Size.Height);
        var (width, height) = (animation.Size.Width * scale, animation.Size.Height * scale);
        animation.Render(canvas, SKRect.Create((e.Info.Width - width) / 2, (e.Info.Height - height) / 2, width, height));
    }
}
// /snippet:control.lottie
