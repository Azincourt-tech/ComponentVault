namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.cameraoverlay
/// <summary>A moldura que ajuda a enquadrar: nada, um documento (cartão) ou um rosto (círculo).</summary>
public enum CameraGuide { None, Document, Portrait }

/// <summary>
/// O que se desenha sobre a imagem ao vivo: grade de terços, linha do horizonte que acende quando o aparelho
/// está reto, a guia com o resto escurecido e o ponto de foco.
/// </summary>
public class CameraOverlay : GraphicsView, IDrawable
{
    private static readonly Color Accent = Color.FromArgb("#FFBA08");
    private double? _tilt;
    private Point? _focus;
    private double _focusSize = 1;

    public CameraOverlay()
    {
        BackgroundColor = Colors.Transparent;
        Drawable = this;
    }

    public bool ShowGrid { get; set { field = value; Invalidate(); } }

    public CameraGuide Guide { get; set { field = value; Invalidate(); } }

    /// <summary>A guia, em frações da moldura. Vazia sem guia.</summary>
    public PhotoBox? GuideBox => Guide switch
    {
        CameraGuide.Document when Width > 0 => PhotoFrames.Guide(Width, Height, 85.6 / 54, 0.06), // cartão e documento de identidade
        CameraGuide.Portrait when Width > 0 => PhotoFrames.Guide(Width, Height, 1, 0.1),
        _ => null,
    };

    /// <summary>Inclinação em graus; nulo esconde a linha. Só redesenha quando muda o bastante para se ver.</summary>
    public void SetTilt(double? tilt)
    {
        if (tilt is null == _tilt is null && Math.Abs((tilt ?? 0) - (_tilt ?? 0)) < 0.4) return;
        _tilt = tilt;
        Invalidate();
    }

    /// <summary>Mostra o quadrado de foco no ponto tocado; ele encolhe e some sozinho.</summary>
    public async void ShowFocus(Point point)
    {
        _focus = point;
        if (Theming.ReducedMotion.IsOn) { _focusSize = 1; Invalidate(); }
        else new Animation(v => { _focusSize = v; Invalidate(); }, 1.5, 1, Easing.CubicOut).Commit(this, "Focus", length: 220);
        await Task.Delay(1600);
        if (_focus != point) return;
        _focus = null;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        if (GuideBox is { } box) DrawGuide(canvas, area, box);
        if (ShowGrid)
        {
            canvas.StrokeColor = Colors.White.WithAlpha(0.45f);
            canvas.StrokeSize = 1;
            for (var i = 1; i <= 2; i++)
            {
                canvas.DrawLine(area.Width * i / 3, 0, area.Width * i / 3, area.Height);
                canvas.DrawLine(0, area.Height * i / 3, area.Width, area.Height * i / 3);
            }
            if (_tilt is { } tilt) DrawHorizon(canvas, area, tilt);
        }
        if (_focus is { } focus)
        {
            var side = (float)(64 * _focusSize);
            canvas.StrokeColor = Accent;
            canvas.StrokeSize = 2;
            canvas.DrawRoundedRectangle((float)focus.X - side / 2, (float)focus.Y - side / 2, side, side, 8);
        }
    }

    private void DrawGuide(ICanvas canvas, RectF area, PhotoBox box)
    {
        var frame = new RectF((float)box.X * area.Width, (float)box.Y * area.Height, (float)box.Width * area.Width, (float)box.Height * area.Height);
        var hole = new PathF();
        hole.AppendRectangle(area);
        if (Guide == CameraGuide.Portrait) hole.AppendEllipse(frame);
        else hole.AppendRoundedRectangle(frame, 14);
        canvas.FillColor = Color.FromArgb("#A803071E");
        canvas.FillPath(hole, WindingMode.EvenOdd);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 2;
        if (Guide == CameraGuide.Portrait) canvas.DrawEllipse(frame);
        else canvas.DrawRoundedRectangle(frame, 14);
    }

    private static void DrawHorizon(ICanvas canvas, RectF area, double tilt)
    {
        var level = Math.Abs(tilt) < 1.2;
        canvas.SaveState();
        canvas.Translate(area.Center.X, area.Center.Y);
        canvas.Rotate(level ? 0 : (float)tilt);
        canvas.StrokeColor = level ? Accent : Colors.White;
        canvas.StrokeSize = 2;
        canvas.DrawLine(-46, 0, 46, 0);
        canvas.RestoreState();
    }
}
// /snippet:control.cameraoverlay
