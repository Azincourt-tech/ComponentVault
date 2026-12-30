using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.tiltcard
/// <summary>
/// Cartão que inclina para o ponto tocado, com um reflexo que anda junto. No Windows basta passar o mouse.
/// <para>
/// Quem recebe o toque é uma camada parada por cima. Se fosse o próprio cartão, a posição do dedo seria medida
/// dentro de algo que está girando, e ele tremeria.
/// </para>
/// </summary>
[ContentProperty(nameof(Face))]
public class TiltCard : ContentView, IDrawable
{
    public static readonly BindableProperty FaceProperty = BindableProperty.Create(
        nameof(Face), typeof(View), typeof(TiltCard), null, propertyChanged: (b, _, face) => ((TiltCard)b)._face.Content = (View?)face);

    public static readonly BindableProperty MaxTiltProperty = BindableProperty.Create(nameof(MaxTilt), typeof(double), typeof(TiltCard), 12.0);

    public static readonly BindableProperty CornerRadiusProperty = BindableProperty.Create(
        nameof(CornerRadius), typeof(double), typeof(TiltCard), 20.0, propertyChanged: (b, _, radius) => ((TiltCard)b)._shape.CornerRadius = (double)radius);

    private const string TiltAnimation = "Tilt";
    private readonly RoundRectangle _shape = new() { CornerRadius = 20 };
    private readonly ContentView _face = new();
    private readonly GraphicsView _glare;
    private readonly Border _card;
    private PointF _light;
    private double _shine; // 0 em repouso, 1 com o dedo no cartão

    public TiltCard()
    {
        _glare = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent, InputTransparent = true };
        _card = new Border { StrokeThickness = 0, StrokeShape = _shape, Content = new Grid { Children = { _face, _glare } } };

        var touch = new GraphicsView { BackgroundColor = Colors.Transparent };
        touch.StartInteraction += (_, e) => Lean(e.Touches, entering: true);
        touch.DragInteraction += (_, e) => Lean(e.Touches, entering: false);
        touch.EndInteraction += (_, _) => Rest();
        touch.CancelInteraction += (_, _) => Rest();
        touch.StartHoverInteraction += (_, e) => Lean(e.Touches, entering: true);
        touch.MoveHoverInteraction += (_, e) => Lean(e.Touches, entering: false);
        touch.EndHoverInteraction += (_, _) => Rest();

#if ANDROID
        // De perto demais, o Android deforma o cartão e a borda passa do espaço dele, onde é cortada.
        _card.HandlerChanged += (_, _) =>
        {
            if (_card.Handler?.PlatformView is Android.Views.View native) native.SetCameraDistance(8000 * (native.Resources?.DisplayMetrics?.Density ?? 1));
        };
#endif
        Accessible.Hide(touch); // a inclinação é só para os olhos: o que há no cartão continua sendo lido
        Drag.SetAxis(this, DragAxis.Both);
        Content = new Grid { Children = { _card, touch } };
        Unloaded += (_, _) => this.AbortAnimation(TiltAnimation);
    }

    public View? Face { get => (View?)GetValue(FaceProperty); set => SetValue(FaceProperty, value); }

    /// <summary>Inclinação na borda, em graus.</summary>
    public double MaxTilt { get => (double)GetValue(MaxTiltProperty); set => SetValue(MaxTiltProperty, value); }

    public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }

    private void Lean(PointF[] touches, bool entering)
    {
        if (touches.Length == 0) return;
        _light = touches[0];
        // Com menos movimento, fica só o reflexo.
        var (x, y) = ReducedMotion.IsOn ? (0, 0) : TouchMath.Tilt(_light.X, _light.Y, Width, Height, MaxTilt);

        // Ao encostar, o cartão vai até a inclinação; daí em diante acompanha o dedo sem atraso.
        if (entering) MoveTo(x, y, 1, 140, Easing.CubicOut);
        else if (!this.AnimationIsRunning(TiltAnimation)) Apply(x, y, 1);
    }

    private void Rest() => MoveTo(0, 0, 0, 420, ReducedMotion.IsOn ? Easing.CubicOut : Easing.SpringOut);

    private void MoveTo(double x, double y, double shine, uint length, Easing easing)
    {
        var (fromX, fromY, fromShine) = (_card.RotationX, _card.RotationY, _shine);
        this.AbortAnimation(TiltAnimation);
        this.Animate(TiltAnimation, v => Apply(fromX + (x - fromX) * v, fromY + (y - fromY) * v, fromShine + (shine - fromShine) * v), 0, 1, length: length, easing: easing);
    }

    private void Apply(double x, double y, double shine)
    {
        (_card.RotationX, _card.RotationY, _shine) = (x, y, Math.Clamp(shine, 0, 1));
        _card.Scale = ReducedMotion.IsOn ? 1 : 1 - 0.03 * _shine;
        _glare.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (_shine <= 0.01 || rect.Width <= 0) return;
        var reach = (float)TouchMath.Reach(_light.X, _light.Y, rect.Width, rect.Height);
        canvas.SaveState();
        canvas.Alpha = (float)_shine;
        // Quadrado em volta do dedo: o degradê radial é medido pelo lado maior.
        var area = new RectF(_light.X - reach, _light.Y - reach, reach * 2, reach * 2);
        canvas.SetFillPaint(new RadialGradientPaint(
            [new PaintGradientStop(0, Colors.White.WithAlpha(0.42f)), new PaintGradientStop(0.45f, Colors.White.WithAlpha(0.08f)), new PaintGradientStop(1, Colors.White.WithAlpha(0))],
            new Point(0.5, 0.5), 0.5), area);
        canvas.FillRectangle(area);
        canvas.RestoreState();
    }
}
// /snippet:control.tiltcard
