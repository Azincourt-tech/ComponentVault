using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.waveform
/// <summary>
/// Forma de onda do áudio em barras: a parte já tocada na cor de destaque e o resto apagado. As barras
/// saem do próprio arquivo (<see cref="LoadWavAsync"/> lê o PCM e guarda o pico de cada trecho), então o
/// desenho é o da faixa de verdade. Tocar ou arrastar sobre a onda pede para pular até ali.
/// </summary>
public class WaveformView : GraphicsView, IDrawable
{
    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress), typeof(double), typeof(WaveformView), 0d, propertyChanged: (b, o, n) => ((WaveformView)b).OnProgressChanged((double)o, (double)n));

    /// <summary>Cor do que falta tocar. Sem ela, a do tema.</summary>
    public static readonly BindableProperty RestColorProperty = BindableProperty.Create(
        nameof(RestColor), typeof(Color), typeof(WaveformView), null, propertyChanged: (b, _, _) => ((WaveformView)b).Invalidate());

    private const int Bars = 64;
    private float[] _peaks = [];

    public WaveformView()
    {
        Drawable = this;
        HeightRequest = 64;
        BackgroundColor = Colors.Transparent;
        Drag.SetAxis(this, DragAxis.Horizontal);
        StartInteraction += (_, e) => Seek(e.Touches[0].X);
        DragInteraction += (_, e) => Seek(e.Touches[0].X);
        SemanticProperties.SetDescription(this, "Posição na faixa");
        Accessible.SetRole(this, TouchRole.Slider);
        Describe();
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    private void OnProgressChanged(double from, double to)
    {
        Invalidate();
        if ((int)(from * 100) != (int)(to * 100)) Describe();
    }

    // Quieto: a posição anda sozinha enquanto toca, e o leitor de tela falaria por cima da música.
    private void Describe() => Accessible.SetRange(this, new AccessibleRange(
        0, 1, Progress, $"{Progress:P0}", by => SeekRequested?.Invoke(this, Math.Clamp(Progress + by * 0.05, 0, 1))) { IsQuiet = true });

    /// <summary>Pediram para pular até este ponto (0 a 1).</summary>
    public event EventHandler<double>? SeekRequested;

    /// <summary>Quanto já tocou, de 0 a 1.</summary>
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    public Color? RestColor { get => (Color?)GetValue(RestColorProperty); set => SetValue(RestColorProperty, value); }

    /// <summary>Lê um WAV PCM de 16 bits e guarda o pico de cada trecho, normalizado de 0 a 1.</summary>
    public async Task LoadWavAsync(Stream wav)
    {
        using var memory = new MemoryStream();
        await wav.CopyToAsync(memory);
        var bytes = memory.ToArray();
        _peaks = await Task.Run(() =>
        {
            const int header = 44;
            var samples = (bytes.Length - header) / 2;
            var peaks = new float[Bars];
            var perBar = Math.Max(1, samples / Bars);
            for (var bar = 0; bar < Bars; bar++)
            {
                var max = 0;
                for (var i = bar * perBar; i < Math.Min(samples, (bar + 1) * perBar); i++)
                {
                    var value = Math.Abs((int)BitConverter.ToInt16(bytes, header + i * 2));
                    if (value > max) max = value;
                }
                peaks[bar] = max;
            }
            var loudest = Math.Max(1, peaks.Max());
            return peaks.Select(p => p / loudest).ToArray();
        });
        Invalidate();
    }

    private void Seek(float x)
    {
        if (Width <= 0) return;
        SeekRequested?.Invoke(this, Math.Clamp(x / Width, 0, 1));
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (_peaks.Length == 0) return;
        var played = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        var rest = RestColor ?? ThemeColors.Resolve("HairlineStrong", Colors.LightGray);
        var slot = rect.Width / _peaks.Length;
        var barWidth = Math.Max(2, slot * 0.55f);

        for (var i = 0; i < _peaks.Length; i++)
        {
            // Barras centradas na altura, com um mínimo para os trechos quietos não sumirem.
            var height = Math.Max(4, _peaks[i] * rect.Height);
            var x = rect.X + i * slot + (slot - barWidth) / 2;
            canvas.FillColor = (i + 0.5f) / _peaks.Length <= Progress ? played : rest;
            canvas.FillRoundedRectangle(x, rect.Center.Y - height / 2, barWidth, height, barWidth / 2);
        }
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.waveform
