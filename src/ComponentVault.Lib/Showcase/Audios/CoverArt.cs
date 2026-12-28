using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.coverart
/// <summary>Capa desenhada: o degradê da faixa e um motivo por cima.</summary>
public class CoverArt : GraphicsView, IDrawable
{
    private Track? _track;

    public CoverArt()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
    }

    public Track? Track
    {
        get => _track;
        set { _track = value; Invalidate(); }
    }

    /// <summary>Raio do canto, em relação ao lado.</summary>
    public double Roundness { get; set; } = 0.12;

    public void Draw(ICanvas canvas, RectF area)
    {
        if (_track is null || area.Width <= 0) return;
        var side = Math.Min(area.Width, area.Height);
        var box = new RectF(area.X, area.Y, side, side);
        var shape = new PathF();
        shape.AppendRoundedRectangle(box, (float)(side * Roundness));
        canvas.SaveState();
        canvas.ClipPath(shape);
        canvas.SetFillPaint(new LinearGradientPaint([new PaintGradientStop(0, Color.FromArgb(_track.From)), new PaintGradientStop(1, Color.FromArgb(_track.To))], new Point(0, 0), new Point(1, 1)), box);
        canvas.FillRectangle(box);
        canvas.RestoreState();

        // O motivo num estado à parte: no Android, uma cor posta depois do degradê ainda sairia com ele.
        canvas.SaveState();
        canvas.ClipPath(shape);
        canvas.Translate(box.X, box.Y);
        switch (_track.Pattern)
        {
            case CoverPattern.Rain: Rain(canvas, side); break;
            case CoverPattern.Rails: Rails(canvas, side); break;
            default: Sun(canvas, side); break;
        }
        canvas.RestoreState();
    }

    private static void Sun(ICanvas canvas, float side)
    {
        for (var ring = 5; ring >= 1; ring--)
        {
            canvas.FillColor = Colors.White.WithAlpha(0.07f);
            canvas.FillCircle(side * 0.5f, side * 0.92f, side * 0.14f * ring);
        }
        canvas.FillColor = Colors.White.WithAlpha(0.75f);
        canvas.FillCircle(side * 0.5f, side * 0.92f, side * 0.16f);
    }

    private static void Rain(ICanvas canvas, float side)
    {
        canvas.StrokeLineCap = LineCap.Round;
        for (var i = 0; i < 26; i++)
        {
            // Posições espalhadas por igual, e sempre as mesmas: a capa não muda a cada desenho.
            var x = i * 0.754878f % 1 * side * 1.15f;
            var y = ((i * 0.56984f % 1 * 1.15f) - 0.1f) * side;
            canvas.StrokeSize = side * (i % 3 == 0 ? 0.016f : 0.009f);
            canvas.StrokeColor = Colors.White.WithAlpha(i % 3 == 0 ? 0.55f : 0.25f);
            canvas.DrawLine(x, y, x - (side * 0.045f), y + (side * 0.15f));
        }
    }

    private static void Rails(ICanvas canvas, float side)
    {
        var (far, near) = (side * 0.34f, side * 1.02f);
        float Edge(float y, int direction) => (side * 0.5f) + (direction * (side * 0.02f + ((y - far) / (near - far) * side * 0.34f)));
        for (var i = 0; i < 9; i++)
        {
            var t = i / 8f;
            var y = far + ((near - far) * t * t);
            canvas.StrokeColor = Colors.White.WithAlpha(0.18f + (0.3f * t));
            canvas.StrokeSize = side * (0.004f + (0.03f * t));
            canvas.DrawLine(Edge(y, -1) - (side * 0.07f * t), y, Edge(y, 1) + (side * 0.07f * t), y);
        }
        canvas.StrokeColor = Colors.White.WithAlpha(0.85f);
        canvas.StrokeSize = side * 0.014f;
        canvas.DrawLine(Edge(far, -1), far, Edge(near, -1), near);
        canvas.DrawLine(Edge(far, 1), far, Edge(near, 1), near);
        canvas.FillColor = Colors.White.WithAlpha(0.9f);
        canvas.FillCircle(side * 0.72f, side * 0.18f, side * 0.06f);
    }
}
// /snippet:control.coverart

// snippet:control.playingbars
/// <summary>Três barras que se mexem enquanto toca, no lugar da duração da faixa. Em pausa, ou com menos movimento, ficam paradas.</summary>
public class PlayingBars : GraphicsView, IDrawable
{
    public static readonly BindableProperty IsPlayingProperty = BindableProperty.Create(
        nameof(IsPlaying), typeof(bool), typeof(PlayingBars), false, propertyChanged: (b, _, _) => ((PlayingBars)b).Run());

    private const string Dance = "Dance";
    private double _time = 0.2;

    public PlayingBars()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        (WidthRequest, HeightRequest) = (18, 18);
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; Run(); };
        Unloaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; this.AbortAnimation(Dance); };
    }

    public bool IsPlaying { get => (bool)GetValue(IsPlayingProperty); set => SetValue(IsPlayingProperty, value); }

    private void Run()
    {
        this.AbortAnimation(Dance);
        Invalidate();
        if (!IsPlaying || !IsLoaded || ReducedMotion.IsOn) return;
        new Animation(t => { _time = t; Invalidate(); }).Commit(this, Dance, rate: 40, length: 1400, repeat: () => IsPlaying && IsLoaded);
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        canvas.FillColor = ThemeColors.Resolve("AccentText", Colors.OrangeRed);
        for (var i = 0; i < 3; i++)
        {
            // Voltas inteiras por ciclo: a repetição não dá tranco.
            var wave = 0.5 + (0.5 * Math.Sin((_time * Math.PI * 2 * (i + 2)) + (i * 1.7)));
            var height = (float)(area.Height * (IsPlaying ? 0.3 + (0.7 * wave) : 0.3));
            canvas.FillRoundedRectangle((i * 7) + 0.5f, area.Bottom - height, 4, height, 2);
        }
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.playingbars
