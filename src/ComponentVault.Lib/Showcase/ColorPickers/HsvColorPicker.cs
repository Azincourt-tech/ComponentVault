using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.ColorPickers;

// snippet:control.hsvcolorpicker
/// <summary>
/// Seletor de cor como as pessoas pensam em cor: primeiro o tom (faixa de matiz embaixo), depois o
/// quanto ele é vivo e claro (quadrado de saturação e brilho em cima). Desenhado num GraphicsView só:
/// o toque decide se arrasta o quadrado ou a faixa pelo ponto onde começou, e cada marcador segue o
/// dedo. A cor sai em <see cref="Color"/> e no evento <see cref="ColorChanged"/>.
/// </summary>
public class HsvColorPicker : GraphicsView, IDrawable
{
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(HsvColorPicker), Color.FromArgb("#E85D04"), BindingMode.TwoWay,
        propertyChanged: (b, _, n) => ((HsvColorPicker)b).OnColorSet((Color)n));

    private const float StripHeight = 24;
    private const float Gap = 16;
    private const float Radius = 14;
    private const float Inset = 14; // folga para o marcador não ser cortado na borda

    private float _hue, _saturation, _value;
    private bool _draggingStrip;
    private bool _updating;

    public HsvColorPicker()
    {
        Drawable = this;
        HeightRequest = 240;
        BackgroundColor = Colors.Transparent;
        Drag.SetAxis(this, DragAxis.Both); // a rolagem da página não toma o arrasto
        OnColorSet(Color);
        SemanticProperties.SetDescription(this, "Seletor de cor");
        Accessible.SetRole(this, TouchRole.Slider);
        Accessible.SetActions(this,
            new("Mais viva", () => Tune(0, 0.1f, 0)), new("Mais apagada", () => Tune(0, -0.1f, 0)),
            new("Mais clara", () => Tune(0, 0, 0.1f)), new("Mais escura", () => Tune(0, 0, -0.1f)));

        StartInteraction += (_, e) =>
        {
            _draggingStrip = e.Touches[0].Y > Inset + SquareHeight + Gap / 2;
            Pick(e.Touches[0]);
        };
        DragInteraction += (_, e) => Pick(e.Touches[0]);
    }

    public event EventHandler<Color>? ColorChanged;

    public Color Color { get => (Color)GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    private float SquareHeight => (float)Math.Max(0, Height - StripHeight - Gap - Inset * 2);

    private float AreaWidth => (float)Math.Max(1, Width - Inset * 2);

    private void OnColorSet(Color color)
    {
        if (_updating) return;
        (_hue, _saturation, _value) = ToHsv(color);
        Describe();
        Invalidate();
    }

    // O ajuste do leitor de tela, e as setas do teclado, giram o matiz; a saturação e o brilho são ações.
    private void Describe() => Accessible.SetRange(this, new AccessibleRange(
        0, 1, _hue, $"{ColorWords.Name(_hue, _saturation, _value)}, {Color.ToHex()}", by => Tune(by / 24f, 0, 0)));

    private void Tune(float hue, float saturation, float value)
    {
        (_hue, _saturation, _value) = ((_hue + hue + 1) % 1, Math.Clamp(_saturation + saturation, 0, 1), Math.Clamp(_value + value, 0, 1));
        Publish();
    }

    /// <summary>Matiz, saturação e brilho de uma cor, cada um de 0 a 1.</summary>
    public static (float Hue, float Saturation, float Value) ToHsv(Color color)
    {
        var max = Math.Max(color.Red, Math.Max(color.Green, color.Blue));
        var min = Math.Min(color.Red, Math.Min(color.Green, color.Blue));
        var delta = max - min;
        float hue = 0;
        if (delta > 0)
        {
            if (max == color.Red) hue = (color.Green - color.Blue) / delta % 6;
            else if (max == color.Green) hue = (color.Blue - color.Red) / delta + 2;
            else hue = (color.Red - color.Green) / delta + 4;
            hue /= 6;
            if (hue < 0) hue += 1;
        }
        return (hue, max == 0 ? 0 : delta / max, max);
    }

    /// <summary>A cor de um matiz, saturação e brilho (cada um de 0 a 1).</summary>
    public static Color FromHsv(float hue, float saturation, float value)
    {
        var h = hue % 1 * 6;
        var c = value * saturation;
        var x = c * (1 - Math.Abs(h % 2 - 1));
        var (r, g, b) = (int)h switch
        {
            0 => (c, x, 0f),
            1 => (x, c, 0f),
            2 => (0f, c, x),
            3 => (0f, x, c),
            4 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        var m = value - c;
        return new Color(r + m, g + m, b + m);
    }

    private void Pick(PointF point)
    {
        var x = (point.X - Inset) / AreaWidth;
        if (_draggingStrip)
        {
            _hue = Math.Clamp(x, 0, 0.999f);
        }
        else
        {
            _saturation = Math.Clamp(x, 0, 1);
            _value = 1 - Math.Clamp((point.Y - Inset) / Math.Max(1, SquareHeight), 0, 1);
        }

        Publish();
    }

    private void Publish()
    {
        _updating = true;
        Color = FromHsv(_hue, _saturation, _value);
        _updating = false;
        Describe();
        ColorChanged?.Invoke(this, Color);
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var square = new RectF(rect.X + Inset, rect.Y + Inset, rect.Width - Inset * 2, SquareHeight);
        var strip = new RectF(square.X, square.Bottom + Gap, square.Width, StripHeight);

        // Quadrado: a cor pura do matiz, clareada para o branco à esquerda e escurecida para o preto embaixo.
        canvas.FillColor = FromHsv(_hue, 1, 1);
        canvas.FillRoundedRectangle(square, Radius);

        // Os degradês ficam entre SaveState e RestoreState: no Android, o FillColor depois de um
        // SetFillPaint não desliga o degradê, e os marcadores saíam com a cor da faixa.
        canvas.SaveState();
        canvas.SetFillPaint(new LinearGradientPaint([new PaintGradientStop(0, Colors.White), new PaintGradientStop(1, Colors.White.WithAlpha(0))],
            new Point(0, 0.5), new Point(1, 0.5)), square);
        canvas.FillRoundedRectangle(square, Radius);
        canvas.SetFillPaint(new LinearGradientPaint([new PaintGradientStop(0, Colors.Black.WithAlpha(0)), new PaintGradientStop(1, Colors.Black)],
            new Point(0.5, 0), new Point(0.5, 1)), square);
        canvas.FillRoundedRectangle(square, Radius);

        // Faixa de matiz: o círculo das cores aberto numa linha.
        var stops = Enumerable.Range(0, 7).Select(i => new PaintGradientStop(i / 6f, FromHsv(i / 6f % 1, 1, 1))).ToArray();
        canvas.SetFillPaint(new LinearGradientPaint(stops, new Point(0, 0.5), new Point(1, 0.5)), strip);
        canvas.FillRoundedRectangle(strip, StripHeight / 2);
        canvas.RestoreState();

        // Contorno fino nos dois, para separar do fundo em qualquer tema.
        canvas.StrokeColor = ThemeColors.Resolve("Hairline", Colors.LightGray);
        canvas.StrokeSize = 1;
        canvas.DrawRoundedRectangle(square, Radius);
        canvas.DrawRoundedRectangle(strip, StripHeight / 2);

        DrawThumb(canvas, square.X + _saturation * square.Width, square.Y + (1 - _value) * square.Height, Color);
        DrawThumb(canvas, strip.X + _hue * strip.Width, strip.Center.Y, FromHsv(_hue, 1, 1));
    }

    // Marcador com borda branca e um contorno escuro por fora: visível sobre cor clara e escura.
    private static void DrawThumb(ICanvas canvas, float x, float y, Color fill)
    {
        canvas.FillColor = fill;
        canvas.FillCircle(x, y, 11);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 3;
        canvas.DrawCircle(x, y, 11);
        canvas.StrokeColor = Colors.Black.WithAlpha(0.35f);
        canvas.StrokeSize = 1;
        canvas.DrawCircle(x, y, 13);
    }
}
// /snippet:control.hsvcolorpicker
