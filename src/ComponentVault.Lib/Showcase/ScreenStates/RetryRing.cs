using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.retryring
/// <summary>Anel que esvazia até a próxima tentativa, com os segundos no meio. Durante a tentativa, ele gira.</summary>
public class RetryRing : ContentView, IDrawable
{
    public static readonly BindableProperty SecondsProperty = BindableProperty.Create(
        nameof(Seconds), typeof(int), typeof(RetryRing), 0, propertyChanged: (view, _, _) => ((RetryRing)view).Count());

    public static readonly BindableProperty TotalProperty = BindableProperty.Create(nameof(Total), typeof(int), typeof(RetryRing), 1);

    public static readonly BindableProperty IsTryingProperty = BindableProperty.Create(
        nameof(IsTrying), typeof(bool), typeof(RetryRing), false, propertyChanged: (view, _, _) => ((RetryRing)view).Try());

    private const string CountAnimation = "RetryCount", SpinAnimation = "RetrySpin";
    private readonly GraphicsView _canvas;
    private readonly Label _number = new()
    {
        FontFamily = "JakartaSemiBold", FontSize = 17, FontAutoScalingEnabled = false,
        // Ocupa o anel inteiro e some por Opacity: centralizado e escondido por IsVisible, o número não aparecia no Windows.
        HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center,
    };
    private float _left = 1, _angle;

    public RetryRing()
    {
        _canvas = new GraphicsView { Drawable = this, InputTransparent = true, BackgroundColor = Colors.Transparent };
        _number.SetThemeColor(Label.TextColorProperty, "Ink");
        (WidthRequest, HeightRequest) = (56, 56);
        Content = new Grid { Children = { _canvas, _number } };
        AutomationProperties.SetExcludedWithChildren(this, true); // a frase ao lado já diz quanto falta
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(CountAnimation);
            this.AbortAnimation(SpinAnimation);
        };
    }

    public int Seconds { get => (int)GetValue(SecondsProperty); set => SetValue(SecondsProperty, value); }

    public int Total { get => (int)GetValue(TotalProperty); set => SetValue(TotalProperty, value); }

    public bool IsTrying { get => (bool)GetValue(IsTryingProperty); set => SetValue(IsTryingProperty, value); }

    private void Count()
    {
        _number.Text = Seconds > 0 ? $"{Seconds}" : "";
        this.AbortAnimation(CountAnimation);
        var (from, to) = ((float)Seconds / Math.Max(1, Total), (float)Math.Max(0, Seconds - 1) / Math.Max(1, Total));
        if (ReducedMotion.IsOn || Seconds == 0) { _left = from; _canvas.Invalidate(); return; }
        this.Animate(CountAnimation, t => { _left = from + (to - from) * (float)t; _canvas.Invalidate(); }, length: 1000, easing: Easing.Linear);
    }

    private void Try()
    {
        this.AbortAnimation(SpinAnimation);
        _number.Opacity = IsTrying ? 0 : 1;
        if (IsTrying && !ReducedMotion.IsOn)
            this.Animate(SpinAnimation, t => { _angle = (float)t * 360; _canvas.Invalidate(); }, length: 900, easing: Easing.Linear, repeat: () => IsTrying);
        _canvas.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var ring = rect.Inflate(-3, -3);
        (canvas.StrokeSize, canvas.StrokeLineCap) = (4, LineCap.Round);
        canvas.StrokeColor = ThemeColors.Resolve("HairlineStrong", Colors.LightGray);
        canvas.DrawEllipse(ring);
        canvas.StrokeColor = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        if (IsTrying) canvas.DrawArc(ring, 90 - _angle, 90 - _angle - 100, true, false);
        else if (_left >= 0.999f) canvas.DrawEllipse(ring);
        else if (_left > 0.005f) canvas.DrawArc(ring, 90, 90 - 360 * _left, true, false);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => _canvas.Invalidate();
}
// /snippet:control.retryring
