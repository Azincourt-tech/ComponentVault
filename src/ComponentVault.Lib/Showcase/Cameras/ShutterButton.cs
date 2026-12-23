using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.shutter
/// <summary>
/// O disparador: círculo branco para foto, vermelho para vídeo. Gravando, o miolo vira um quadrado (parar)
/// e o anel enche até o limite de tempo.
/// </summary>
public class ShutterButton : GraphicsView, IDrawable
{
    private bool _video;
    private bool _recording;
    private double _progress;
    private double _shape; // 0 = círculo, 1 = quadrado

    public ShutterButton()
    {
        WidthRequest = HeightRequest = 80;
        HorizontalOptions = VerticalOptions = LayoutOptions.Center;
        Drawable = this;
        Motion.SetPress(this, true);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Pressed?.Invoke(this, EventArgs.Empty);
        GestureRecognizers.Add(tap);
        Describe();
    }

    public event EventHandler? Pressed;

    public bool Video
    {
        get => _video;
        set { _video = value; Describe(); Invalidate(); }
    }

    /// <summary>De 0 a 1: quanto do tempo máximo já foi gravado.</summary>
    public double Progress
    {
        get => _progress;
        set { _progress = value; Invalidate(); }
    }

    public bool Recording
    {
        get => _recording;
        set
        {
            if (_recording == value) return;
            _recording = value;
            Describe();
            if (ReducedMotion.IsOn) { _shape = value ? 1 : 0; Invalidate(); return; }
            new Animation(v => { _shape = v; Invalidate(); }, _shape, value ? 1 : 0, Easing.CubicOut).Commit(this, "Shape", length: 180);
        }
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        var center = area.Center;
        var radius = Math.Min(area.Width, area.Height) / 2 - 3;
        canvas.StrokeSize = 4;
        canvas.StrokeColor = Colors.White.WithAlpha(_recording ? 0.35f : 1);
        canvas.DrawCircle(center, radius);
        if (_recording && _progress > 0)
        {
            canvas.StrokeColor = Color.FromArgb("#E85D04");
            canvas.StrokeLineCap = LineCap.Round;
            if (_progress >= 0.999) canvas.DrawCircle(center, radius);
            else canvas.DrawArc(center.X - radius, center.Y - radius, radius * 2, radius * 2, 90, (float)(90 - 360 * _progress), true, false);
        }
        var side = (float)(((radius - 6) * 2) * (1 - _shape) + 30 * _shape);
        var corner = (float)(side / 2 * (1 - _shape) + 7 * _shape);
        canvas.FillColor = _video ? Color.FromArgb("#D00000") : Colors.White;
        canvas.FillRoundedRectangle(center.X - side / 2, center.Y - side / 2, side, side, corner);
    }

    private void Describe() => SemanticProperties.SetDescription(this, _recording ? "Parar a gravação" : _video ? "Gravar vídeo" : "Tirar foto");
}
// /snippet:control.shutter
