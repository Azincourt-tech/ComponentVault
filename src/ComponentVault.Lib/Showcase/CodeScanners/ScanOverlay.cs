using ComponentVault.Lib.Showcase.Cameras;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.scanoverlay
/// <summary>
/// O que se desenha sobre a imagem: a guia com o resto escurecido, os cantos que correm até o código achado e,
/// quando há vários, um quadro numerado em cada um.
/// </summary>
public class ScanOverlay : GraphicsView, IDrawable
{
    private static readonly Color Found = Color.FromArgb("#FFBA08");
    private Rect? _snap;
    private double _progress;

    public ScanOverlay()
    {
        BackgroundColor = Colors.Transparent;
        Drawable = this;
    }

    /// <summary>Largura ÷ altura da guia. Zero lê a tela inteira, sem guia.</summary>
    public double Ratio { get; set { field = value; Invalidate(); } } = 1;

    /// <summary>O espaço dos botões e do painel: a guia fica no centro do que sobra.</summary>
    public Thickness Insets { get; set { field = value; Invalidate(); } }

    /// <summary>Os códigos à escolha, em medidas da tela.</summary>
    public IReadOnlyList<Rect> Targets { get; set { field = value; Invalidate(); } } = [];

    /// <summary>A guia, em medidas da tela.</summary>
    public Rect Guide
    {
        get
        {
            var free = new Rect(Insets.Left, Insets.Top, Math.Max(1, Width - Insets.HorizontalThickness), Math.Max(1, Height - Insets.VerticalThickness));
            if (Ratio <= 0) return free;
            var box = PhotoFrames.Guide(free.Width, free.Height, Ratio, 0.1);
            var (width, height) = (box.Width * free.Width, box.Height * free.Height);
            var shrink = Math.Min(1, 420 / Math.Min(width, height)); // numa janela grande, a guia não precisa crescer
            return new Rect(free.Center.X - width * shrink / 2, free.Center.Y - height * shrink / 2, width * shrink, height * shrink);
        }
    }

    /// <summary>Os cantos correm da guia até o código, e a espera termina quando chegam.</summary>
    public async Task SnapAsync(Rect code)
    {
        _snap = code.Inflate(8, 8);
        if (ReducedMotion.IsOn)
        {
            _progress = 1;
            Invalidate();
            await Task.Delay(250);
            return;
        }
        var done = new TaskCompletionSource();
        new Animation(v => { _progress = v; Invalidate(); }, 0, 1, Easing.CubicOut).Commit(this, "Snap", length: 200, finished: (_, _) => done.TrySetResult());
        await done.Task;
        await Task.Delay(180);
    }

    public void Release()
    {
        _snap = null;
        _progress = 0;
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        if (Ratio > 0)
        {
            var guide = Guide;
            if (_snap is { } snap)
            {
                double Mix(double from, double to) => from + (to - from) * _progress;
                guide = new Rect(Mix(guide.X, snap.X), Mix(guide.Y, snap.Y), Mix(guide.Width, snap.Width), Mix(guide.Height, snap.Height));
            }
            var frame = (RectF)guide;
            var hole = new PathF();
            hole.AppendRectangle(area);
            hole.AppendRoundedRectangle(frame, 22);
            canvas.FillColor = Color.FromArgb("#8C03071E");
            canvas.FillPath(hole, WindingMode.EvenOdd);
            DrawCorners(canvas, frame, _snap is null ? Colors.White : Found);
        }
        for (var i = 0; i < Targets.Count; i++)
        {
            var frame = (RectF)Targets[i].Inflate(6, 6);
            canvas.StrokeColor = Found;
            canvas.StrokeSize = 3;
            canvas.DrawRoundedRectangle(frame, 12);
            canvas.FillColor = Found;
            canvas.FillCircle(frame.Left + 4, frame.Top + 4, 14);
            canvas.FontColor = Color.FromArgb("#03071E");
            canvas.FontSize = 15;
            canvas.DrawString($"{i + 1}", frame.Left - 10, frame.Top - 10, 28, 28, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }

    private static void DrawCorners(ICanvas canvas, RectF frame, Color color)
    {
        const float round = 22;
        var arm = Math.Min(34, Math.Min(frame.Width, frame.Height) / 3);
        canvas.StrokeColor = color;
        canvas.StrokeSize = 4;
        canvas.StrokeLineCap = LineCap.Round;
        foreach (var (x, y, right, down) in new[] { (frame.Left, frame.Top, 1, 1), (frame.Right, frame.Top, -1, 1), (frame.Right, frame.Bottom, -1, -1), (frame.Left, frame.Bottom, 1, -1) })
        {
            var corner = new PathF();
            corner.MoveTo(x, y + down * Math.Max(arm, round));
            corner.LineTo(x, y + down * round);
            corner.QuadTo(x, y, x + right * round, y);
            corner.LineTo(x + right * Math.Max(arm, round), y);
            canvas.DrawPath(corner);
        }
    }
}
// /snippet:control.scanoverlay
