using Android.Content;
using Android.Graphics;
using ComponentVault.App.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using Paint = Android.Graphics.Paint;

namespace ComponentVault.App;

/// <summary>Handler da <see cref="EdgeFade"/> no Android.</summary>
internal sealed class EdgeFadeHandler : ContentViewHandler
{
    protected override ContentViewGroup CreatePlatformView() =>
        new FadingGroup(Context) { CrossPlatformLayout = VirtualView, Owner = () => VirtualView as EdgeFade };
}

/// <summary>Desenha os filhos numa camada e apaga as pontas dela com um degradê.</summary>
internal sealed class FadingGroup : ContentViewGroup
{
    private readonly Paint _eraser = new();
    private readonly float _density;

    public FadingGroup(Context context) : base(context)
    {
        _density = context.Resources?.DisplayMetrics?.Density ?? 1;
        _eraser.SetXfermode(new PorterDuffXfermode(PorterDuff.Mode.DstIn!));
    }

    public Func<EdgeFade?>? Owner { get; init; }

    protected override void DispatchDraw(Canvas canvas)
    {
        var (left, right, top, bottom) = Owner?.Invoke() is { } edges ? (edges.Left, edges.Right, edges.Top, edges.Bottom) : (0, 0, 0, 0);
        if (left <= 0 && right <= 0 && top <= 0 && bottom <= 0)
        {
            base.DispatchDraw(canvas);
            return;
        }

        var layer = canvas.SaveLayer(0, 0, Width, Height, null);
        base.DispatchDraw(canvas);
        if (left > 0) Erase(canvas, 0, 1, left);
        if (right > 0) Erase(canvas, Width, -1, right);
        if (top > 0) EraseTall(canvas, 0, 1, 0, top);
        if (bottom > 0) EraseTall(canvas, Height, -1, EdgeFade.HiddenBelow, bottom);
        canvas.RestoreToCount(layer);
    }

    private void Erase(Canvas canvas, float edge, int direction, double strength)
    {
        var hidden = (float)EdgeFade.Hidden * _density;
        var whole = hidden + (float)EdgeFade.Soft * _density;
        var gone = Android.Graphics.Color.Argb((int)Math.Round(255 * (1 - strength)), 0, 0, 0).ToArgb();
        using var fade = new LinearGradient(edge, 0, edge + direction * whole, 0,
            [gone, gone, Android.Graphics.Color.Black.ToArgb()], [0, hidden / whole, 1], Shader.TileMode.Clamp!);
        _eraser.SetShader(fade);
        canvas.DrawRect(Math.Min(edge, edge + direction * whole), 0, Math.Max(edge, edge + direction * whole), Height, _eraser);
    }

    private void EraseTall(Canvas canvas, float edge, int direction, double hiddenDp, double strength)
    {
        var hidden = (float)hiddenDp * _density;
        var whole = hidden + (float)EdgeFade.SoftTall * _density;
        var end = edge + direction * whole;
        var gone = Android.Graphics.Color.Argb((int)Math.Round(255 * (1 - strength)), 0, 0, 0).ToArgb();
        using var fade = new LinearGradient(0, edge, 0, end, [gone, gone, Android.Graphics.Color.Black.ToArgb()], [0, hidden / whole, 1], Shader.TileMode.Clamp!);
        _eraser.SetShader(fade);
        canvas.DrawRect(0, Math.Min(edge, end), Width, Math.Max(edge, end), _eraser);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _eraser.Dispose();
        base.Dispose(disposing);
    }
}
