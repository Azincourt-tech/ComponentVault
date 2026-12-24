using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.voiceorb
/// <summary>
/// Esfera de voz: três contornos líquidos em volta do microfone, que se agitam com o volume. Parada, é um círculo
/// quieto; ligando, um arco gira; ouvindo, os contornos respiram; terminando, eles se recolhem.
/// </summary>
public class VoiceOrb : GraphicsView, IDrawable
{
    private const int Points = 48;
    private readonly IDispatcherTimer _clock;
    private VoiceEar? _ear;
    private double _target;      // o último volume informado
    private double _energy;      // o que está desenhado: sobe rápido e desce devagar, como um medidor de som
    private double _time;

    public VoiceOrb()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        HeightRequest = 220;
        _clock = Dispatcher.CreateTimer();
        _clock.Interval = TimeSpan.FromMilliseconds(33);
        _clock.Tick += (_, _) => OnClock();
        // Um toque simples: a página continua rolando por cima da esfera.
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => { if (_ear is not null) await _ear.ToggleAsync(); };
        GestureRecognizers.Add(tap);
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; _clock.Stop(); };
        Describe();
    }

    public VoiceEar? Ear
    {
        get => _ear;
        set
        {
            _ear = value;
            if (value is null) return;
            value.Changed += OnStateChanged;
            value.Level += level => _target = level;
        }
    }

    private EarState State => _ear?.State ?? EarState.Idle;

    private void OnStateChanged()
    {
        if (State is EarState.Idle or EarState.Finishing) _target = 0;
        Describe();
        Invalidate();
        if (State != EarState.Idle) _clock.Start();
    }

    private void Describe() => SemanticProperties.SetDescription(this, State switch
    {
        EarState.Idle => "Falar",
        EarState.Starting => "Ligando o microfone",
        EarState.Finishing => "Terminando de ouvir",
        _ => "Ouvindo. Toque para terminar",
    });

    private void OnClock()
    {
        _time += 0.033;
        _energy += (_target - _energy) * (_target > _energy ? 0.45 : 0.12);
        // O relógio só anda enquanto há o que mostrar: parada, a esfera não gasta bateria.
        if (State == EarState.Idle && _energy < 0.01) { _energy = 0; _clock.Stop(); }
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var center = rect.Center;
        var radius = Math.Min(rect.Width, rect.Height) * 0.2f;
        var on = State is EarState.Listening or EarState.Hearing;
        var energy = (float)_energy;
        // Com movimento reduzido, o volume muda só o tamanho, sem ondular.
        var time = ReducedMotion.IsOn ? 0 : _time;
        var breath = on && !ReducedMotion.IsOn ? 0.03f * MathF.Sin((float)time * 2.4f) : 0;

        if (on || energy > 0)
        {
            Blob(canvas, center, radius * (1.72f + breath + energy * 0.55f), energy, time, 0, ThemeColors.Resolve("AmbientRose", Colors.OrangeRed).WithAlpha(0.20f));
            Blob(canvas, center, radius * (1.44f + breath + energy * 0.40f), energy, time, 2, ThemeColors.Resolve("Accent", Colors.OrangeRed).WithAlpha(0.28f));
            Blob(canvas, center, radius * (1.20f + breath + energy * 0.22f), energy, time, 4, Color.FromArgb("#FAA307").WithAlpha(0.42f));
        }

        canvas.FillColor = on ? ThemeColors.Resolve("Accent", Colors.OrangeRed) : ThemeColors.Resolve("AccentTint", Colors.MistyRose);
        canvas.FillCircle(center, radius);
        Microphone(canvas, center, radius * 0.5f, on ? Colors.White : ThemeColors.Resolve("AccentText", Colors.OrangeRed));

        if (State is not (EarState.Starting or EarState.Finishing)) return;
        canvas.StrokeColor = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        canvas.StrokeSize = 3;
        canvas.StrokeLineCap = LineCap.Round;
        var ring = radius * 1.2f;
        var start = (float)(-time * 320 % 360);
        canvas.DrawArc(center.X - ring, center.Y - ring, ring * 2, ring * 2, start, start + 100, false, false);
    }

    // Um círculo cujo raio varia em três ondas de frequências inteiras: assim o começo encontra o fim sem quina.
    private static void Blob(ICanvas canvas, PointF center, float radius, float energy, double time, int seed, Color color)
    {
        var path = new PathF();
        var ripple = 0.015f + energy * 0.11f;
        for (var i = 0; i < Points; i++)
        {
            var angle = MathF.Tau * i / Points;
            var wave = MathF.Sin(angle * 3 + (float)time * 2.1f + seed) * 0.5f + MathF.Sin(angle * 5 - (float)time * 3.3f + seed * 2) * 0.3f + MathF.Sin(angle * 2 + (float)time * 1.3f) * 0.2f;
            var far = radius * (1 + ripple * wave);
            var point = new PointF(center.X + far * MathF.Cos(angle), center.Y + far * MathF.Sin(angle));
            if (i == 0) path.MoveTo(point);
            else path.LineTo(point);
        }

        path.Close();
        canvas.FillColor = color;
        canvas.FillPath(path);
    }

    internal static void Microphone(ICanvas canvas, PointF center, float size, Color color)
    {
        canvas.StrokeColor = canvas.FillColor = color;
        canvas.StrokeSize = size * 0.17f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.FillRoundedRectangle(center.X - size * 0.32f, center.Y - size * 0.95f, size * 0.64f, size * 1.15f, size * 0.32f);
        canvas.DrawArc(center.X - size * 0.62f, center.Y - size * 0.72f, size * 1.24f, size * 1.24f, 180, 360, false, false);
        canvas.DrawLine(center.X, center.Y + size * 0.52f, center.X, center.Y + size * 0.9f);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.voiceorb
