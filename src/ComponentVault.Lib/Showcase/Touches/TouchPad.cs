using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.touchpad
/// <summary>
/// Área que desenha o caminho do dedo e diz que gesto foi: toque, toque duplo, segurar, deslizar, arrastar ou pinça.
/// Quem decide é o <see cref="TouchReader"/>; aqui ficam o desenho e o relógio do toque longo.
/// </summary>
public class TouchPad : ContentView, IDrawable
{
    private const string FadeAnimation = "PadFade";
    private readonly TouchReader _reader = new();
    private readonly GraphicsView _canvas;
    private readonly IDispatcherTimer _clock;
    private readonly List<PointF> _trail = [];
    private PointF[] _fingers = [];
    private long _pressedAt;
    private float _strength; // 1 enquanto o dedo está na tela; ao soltar, o traço some aos poucos

    public event EventHandler<TouchReading>? Read;

    public TouchPad()
    {
        _canvas = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent };
        _canvas.StartInteraction += (_, e) => Press(e.Touches);
        _canvas.DragInteraction += (_, e) => Follow(e.Touches);
        _canvas.EndInteraction += (_, e) => Release(e.Touches);
        _canvas.CancelInteraction += (_, _) => Forget();

        _clock = Dispatcher.CreateTimer();
        _clock.Interval = TimeSpan.FromMilliseconds(16);
        _clock.Tick += (_, _) => OnClock();

        // Aqui o dedo pode ir para qualquer lado: a página não rola a partir desta área.
        Drag.SetAxis(this, DragAxis.Both);
        HeightRequest = 220;
        Content = _canvas;
        SemanticProperties.SetDescription(this, "Área de gestos");
        SemanticProperties.SetHint(this, "Diz o nome de cada gesto feito aqui. Com o leitor de tela, toque duas vezes e segure antes de mover");
        Accessible.SetRole(this, TouchRole.Image);

        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(FadeAnimation);
            Forget();
        };
    }

    private static long Now => Environment.TickCount64;

    private void Press(PointF[] touches)
    {
        if (touches.Length == 0) return;
        this.AbortAnimation(FadeAnimation);
        _trail.Clear();
        _strength = 1;
        _pressedAt = Now;
        _reader.Down(touches[0].X, touches[0].Y, _pressedAt);
        _clock.Start();
        Follow(touches);
    }

    private void Follow(PointF[] touches)
    {
        if (touches.Length == 0) return;
        _fingers = touches;
        if (touches.Length > 1) _reader.SecondFinger();
        _reader.Move(touches[0].X, touches[0].Y, Now);
        _trail.Add(touches[0]);
        _canvas.Invalidate();
    }

    // Parado, o dedo não manda evento nenhum: sem um relógio, o toque longo só apareceria ao soltar.
    private void OnClock()
    {
        if (_reader.Tick(Now)) Haptics.Confirm();
        _canvas.Invalidate();
    }

    private void Release(PointF[] touches)
    {
        var last = touches.Length > 0 ? touches[0] : _trail.LastOrDefault();
        _clock.Stop();
        var reading = _reader.Up(last.X, last.Y, Now);
        if (reading.Kind != TouchKind.None) Read?.Invoke(this, reading);
        if (ReducedMotion.IsOn) Clear();
        else this.Animate(FadeAnimation, v => { _strength = (float)v; _canvas.Invalidate(); }, 1, 0, length: 700, easing: Easing.CubicIn, finished: (_, cancelled) => { if (!cancelled) Clear(); });
    }

    private void Forget()
    {
        _clock.Stop();
        _reader.Cancel();
        Clear();
    }

    private void Clear()
    {
        _trail.Clear();
        (_fingers, _strength) = ([], 0);
        _canvas.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (_strength <= 0) return;
        var accent = ThemeColors.Resolve("Accent", Colors.OrangeRed);

        // O traço nasce fino e transparente e engrossa até o dedo: dá para ver de onde ele veio.
        canvas.StrokeLineCap = LineCap.Round;
        for (var i = 1; i < _trail.Count; i++)
        {
            var part = (float)i / _trail.Count;
            canvas.StrokeColor = accent.WithAlpha(_strength * part * 0.8f);
            canvas.StrokeSize = 2 + 8 * part;
            canvas.DrawLine(_trail[i - 1], _trail[i]);
        }

        foreach (var finger in _fingers)
        {
            canvas.FillColor = accent.WithAlpha(0.22f * _strength);
            canvas.FillCircle(finger, 30);
            canvas.FillColor = accent.WithAlpha(_strength);
            canvas.FillCircle(finger, 7);
        }

        // Segurando parado, um anel se fecha em volta do dedo até virar toque longo.
        if (_fingers.Length != 1 || !_clock.IsRunning || _reader.Current is not (TouchKind.None or TouchKind.LongPress)) return;
        var held = Math.Clamp((Now - _pressedAt) / (float)TouchReader.LongPressAfter, 0, 1);
        var ring = new RectF(_fingers[0].X - 38, _fingers[0].Y - 38, 76, 76);
        canvas.StrokeColor = accent;
        canvas.StrokeSize = 4;
        if (held >= 1) canvas.DrawEllipse(ring);
        else if (held > 0.15f) canvas.DrawArc(ring, 90, 90 - 360 * held, true, false);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => _canvas.Invalidate();
}
// /snippet:control.touchpad
