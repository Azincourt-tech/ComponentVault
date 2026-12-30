using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Signatures;

// snippet:control.signaturepad
/// <summary>
/// Campo de assinatura desenhado com Microsoft.Maui.Graphics. O traço passa por curvas entre os
/// pontos (sem os "degraus" de ligar ponto a ponto) e afina quando o dedo corre, como uma caneta de
/// verdade. Uma linha de base com "×" diz onde assinar e some no primeiro traço. Desfazer tira o
/// último traço; limpar recomeça.
/// </summary>
public class SignaturePad : GraphicsView, IDrawable
{
    private const float MaxWidth = 3.6f;
    private const float MinWidth = 1.4f;

    private readonly List<List<(PointF Point, float Width)>> _strokes = [];
    private List<(PointF Point, float Width)>? _current;
    private DateTime _lastTime;

    public SignaturePad()
    {
        Drawable = this;
        HeightRequest = 180;
        BackgroundColor = Colors.Transparent;
        Drag.SetAxis(this, DragAxis.Both); // a rolagem da página não toma o traço
        SemanticProperties.SetDescription(this, "Campo de assinatura");
        SemanticProperties.SetHint(this, "Desenhe com o dedo ou o mouse. Com o leitor de tela, toque duas vezes e segure antes de mover");
        Accessible.SetRole(this, TouchRole.Image);
        Accessible.SetState(this, "em branco");
        Changed += (_, _) => Accessible.SetState(this, IsEmpty ? "em branco" : "assinado");

        StartInteraction += (_, e) => Begin(e.Touches[0]);
        DragInteraction += (_, e) => Extend(e.Touches[0]);
        EndInteraction += (_, _) => Finish();
        CancelInteraction += (_, _) => Finish();

        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>Mudou o desenho: traço novo, desfazer ou limpar.</summary>
    public event EventHandler? Changed;

    public bool IsEmpty => _strokes.Count == 0;

    public void Undo()
    {
        if (_strokes.Count == 0) return;
        _strokes.RemoveAt(_strokes.Count - 1);
        Redraw();
    }

    public void Clear()
    {
        _strokes.Clear();
        Redraw();
    }

    private void Begin(PointF point)
    {
        _current = [(point, MaxWidth * 0.8f)];
        _strokes.Add(_current);
        _lastTime = DateTime.UtcNow;
        Invalidate();
    }

    // Quanto mais rápido o dedo, mais fino o traço; a largura muda aos poucos, sem saltos.
    private void Extend(PointF point)
    {
        if (_current is null) return;
        var (last, lastWidth) = _current[^1];
        var distance = last.Distance(point);
        if (distance < 1.5f) return;

        var now = DateTime.UtcNow;
        var ms = Math.Max(1, (now - _lastTime).TotalMilliseconds);
        _lastTime = now;
        var speed = (float)(distance / ms); // px por ms
        var target = Math.Clamp(MaxWidth - speed * 1.1f, MinWidth, MaxWidth);
        _current.Add((point, lastWidth + (target - lastWidth) * 0.35f));
        Invalidate();
    }

    private void Finish()
    {
        if (_current is null) return;
        _current = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Redraw()
    {
        Invalidate();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var ink = ThemeColors.Resolve("Ink", Colors.Black);
        var hint = ThemeColors.Resolve("InkTertiary", Colors.Gray);

        // Linha de base e "×": onde assinar. Some quando já há assinatura.
        var baseline = rect.Bottom - 40;
        canvas.StrokeColor = hint.WithAlpha(0.6f);
        canvas.StrokeSize = 1;
        canvas.DrawLine(rect.Left + 24, baseline, rect.Right - 24, baseline);
        if (IsEmpty)
        {
            canvas.FontColor = hint;
            canvas.FontSize = 18;
            canvas.DrawString("×", rect.Left + 24, baseline - 30, 20, 24, HorizontalAlignment.Left, VerticalAlignment.Bottom);
            canvas.FontSize = 13;
            canvas.DrawString("Assine aqui", rect.Left, baseline + 8, rect.Width, 20, HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        canvas.StrokeColor = ink;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        foreach (var stroke in _strokes) DrawStroke(canvas, stroke, ink);
    }

    // Cada trecho vai do meio de um segmento ao meio do seguinte, com o ponto do meio como controle:
    // as curvas emendam sem quinas, e cada trecho usa a largura do seu ponto.
    private static void DrawStroke(ICanvas canvas, List<(PointF Point, float Width)> stroke, Color ink)
    {
        if (stroke.Count == 1)
        {
            canvas.FillColor = ink;
            canvas.FillCircle(stroke[0].Point, stroke[0].Width / 2);
            return;
        }

        var from = stroke[0].Point;
        for (var i = 1; i < stroke.Count - 1; i++)
        {
            var control = stroke[i].Point;
            var to = Mid(control, stroke[i + 1].Point);
            var path = new PathF(from);
            path.QuadTo(control, to);
            canvas.StrokeSize = stroke[i].Width;
            canvas.DrawPath(path);
            from = to;
        }

        canvas.StrokeSize = stroke[^1].Width;
        canvas.DrawLine(from, stroke[^1].Point);
    }

    private static PointF Mid(PointF a, PointF b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.signaturepad
