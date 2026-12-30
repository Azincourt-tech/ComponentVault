using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Images;

// snippet:control.zoomimage
/// <summary>
/// Imagem que amplia: pinça com dois dedos (o ponto entre eles fica parado), arrasta com um dedo
/// quando ampliada e volta com toque duplo, que também amplia 2,5× no ponto tocado. A imagem nunca
/// sai da moldura: o arrasto para nas bordas. Mouse e teclado usam <see cref="ZoomBy"/> e
/// <see cref="Reset"/> (botões no preview).
/// </summary>
public class ZoomImage : ContentView
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(
        nameof(Source), typeof(ImageSource), typeof(ZoomImage), null,
        propertyChanged: (b, _, n) => ((ZoomImage)b)._image.Source = (ImageSource?)n);

    private const double MaxScale = 4;
    private const string ZoomAnimation = "ZoomImage";

    private readonly Image _image = new() { Aspect = Aspect.AspectFill, AnchorX = 0, AnchorY = 0 };
    private double _scale = 1, _x, _y;
    private double _panStartX, _panStartY;

    public ZoomImage()
    {
        AutomationProperties.SetIsInAccessibleTree(_image, false); // o nome fica no ZoomImage, com as ações de ampliar
        Content = new Grid { IsClippedToBounds = true, Children = { _image } };
        Drag.SetAxis(this, DragAxis.Both); // a rolagem da página não toma a pinça nem o arrasto

        Drag.KeepPinch(this);
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinch;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += OnDoubleTap;
        GestureRecognizers.Add(pinch);
        GestureRecognizers.Add(pan);
        GestureRecognizers.Add(doubleTap);

        Accessible.SetRole(this, TouchRole.Image);
        Accessible.SetActions(this, new("Ampliar", () => ZoomBy(1.6)), new("Reduzir", () => ZoomBy(1 / 1.6)), new("Tamanho normal", Reset));
        SizeChanged += (_, _) => Apply(_scale, _x, _y);
    }

    /// <summary>A ampliação mudou (1 = tamanho normal).</summary>
    public event EventHandler<double>? ZoomChanged;

    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    public double Zoom => _scale;

    /// <summary>Amplia ou reduz em torno do centro (para botões e teclado).</summary>
    public void ZoomBy(double factor) => AnimateTo(_scale * factor, new Point(Width / 2, Height / 2));

    public void Reset() => AnimateTo(1, new Point(Width / 2, Height / 2));

    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status != GestureStatus.Running) return;
        this.AbortAnimation(ZoomAnimation);
        // e.Scale é o quanto a pinça mudou desde o último evento; ScaleOrigin vai de 0 a 1 na view.
        var origin = new Point(e.ScaleOrigin.X * Width, e.ScaleOrigin.Y * Height);
        var (scale, x, y) = ZoomAround(_scale * e.Scale, origin);
        Apply(scale, x, y);
    }

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (_scale <= 1.01) return;
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _panStartX = _x;
                _panStartY = _y;
                break;
            case GestureStatus.Running:
                Apply(_scale, _panStartX + e.TotalX, _panStartY + e.TotalY);
                break;
        }
    }

    private void OnDoubleTap(object? sender, TappedEventArgs e)
    {
        var point = e.GetPosition(this) ?? new Point(Width / 2, Height / 2);
        AnimateTo(_scale > 1.05 ? 1 : 2.5, point);
    }

    // O ponto da imagem que está embaixo de "origin" continua embaixo dele depois da nova escala.
    private (double Scale, double X, double Y) ZoomAround(double scale, Point origin)
    {
        scale = Math.Clamp(scale, 1, MaxScale);
        var contentX = (origin.X - _x) / _scale;
        var contentY = (origin.Y - _y) / _scale;
        return (scale, origin.X - contentX * scale, origin.Y - contentY * scale);
    }

    private void AnimateTo(double target, Point origin)
    {
        var (toScale, toX, toY) = ZoomAround(target, origin);
        var (fromScale, fromX, fromY) = (_scale, _x, _y);
        this.AbortAnimation(ZoomAnimation);
        if (ReducedMotion.IsOn) { Apply(toScale, toX, toY); return; }
        this.Animate(ZoomAnimation, t => Apply(
            fromScale + (toScale - fromScale) * t, fromX + (toX - fromX) * t, fromY + (toY - fromY) * t),
            length: 260, easing: Easing.CubicOut);
    }

    // Aplica a escala e o deslocamento, sem deixar aparecer fundo nas bordas.
    private void Apply(double scale, double x, double y)
    {
        _scale = scale;
        _x = Math.Clamp(x, Width - Width * scale, 0);
        _y = Math.Clamp(y, Height - Height * scale, 0);
        _image.Scale = _scale;
        _image.TranslationX = _x;
        _image.TranslationY = _y;
        ZoomChanged?.Invoke(this, _scale);
    }
}
// /snippet:control.zoomimage
