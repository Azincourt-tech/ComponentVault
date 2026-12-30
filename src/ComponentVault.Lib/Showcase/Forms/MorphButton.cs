using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

public enum MorphState
{
    Ready,
    Busy,
    Done,
}

// snippet:control.morphbutton
/// <summary>
/// Botão que conta o que está acontecendo no próprio lugar: ao enviar, encolhe até virar um anel que
/// gira com o X de cancelar; ao terminar, abre de novo com a marca de pronto. Nada na tela pula.
/// </summary>
public class MorphButton : ContentView, IDrawable
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(MorphButton), "", propertyChanged: (b, _, _) => ((MorphButton)b).UpdateLabel());

    public static readonly BindableProperty DoneTextProperty = BindableProperty.Create(
        nameof(DoneText), typeof(string), typeof(MorphButton), "Pronto", propertyChanged: (b, _, _) => ((MorphButton)b).UpdateLabel());

    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(MorphState), typeof(MorphButton), MorphState.Ready, propertyChanged: (b, _, _) => ((MorphButton)b).Morph());

    private const string ShapeAnimation = "MorphShape", SpinAnimation = "MorphSpin";
    private const float Size = 54;
    private readonly GraphicsView _canvas;
    private readonly Label _label = new()
    {
        FontFamily = "JakartaSemiBold", FontSize = 16, InputTransparent = true,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, HorizontalTextAlignment = TextAlignment.Center,
    };
    private double _open = 1; // 1: botão inteiro; 0: só o círculo
    private double _check; // quanto do traço de pronto já foi desenhado
    private double _angle;

    public MorphButton()
    {
        _canvas = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent, InputTransparent = true };
        Content = new Grid { Children = { _canvas, _label } };
        HeightRequest = Size;
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        GestureRecognizers.Add(tap);
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; if (State == MorphState.Busy) Spin(); };
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(ShapeAnimation);
            this.AbortAnimation(SpinAnimation);
        };
        UpdateLabel();
    }

    /// <summary>Tocaram no botão pronto para enviar.</summary>
    public event EventHandler? Clicked;

    /// <summary>Tocaram no X durante o envio.</summary>
    public event EventHandler? Cancelled;

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public string DoneText { get => (string)GetValue(DoneTextProperty); set => SetValue(DoneTextProperty, value); }

    public MorphState State { get => (MorphState)GetValue(StateProperty); set => SetValue(StateProperty, value); }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (State == MorphState.Ready) Clicked?.Invoke(this, EventArgs.Empty);
        else if (State == MorphState.Busy) Cancelled?.Invoke(this, EventArgs.Empty);
    }

    private void Morph()
    {
        UpdateLabel();
        this.AbortAnimation(SpinAnimation);
        if (State == MorphState.Busy) Spin();
        if (State == MorphState.Done) { Haptics.Confirm(); SemanticScreenReader.Announce(DoneText); }

        var (open, check) = (State == MorphState.Busy ? 0d : 1, State == MorphState.Done ? 1d : 0);
        this.AbortAnimation(ShapeAnimation);
        if (ReducedMotion.IsOn || Handler is null) { (_open, _check) = (open, check); _label.Opacity = open; _canvas.Invalidate(); return; }

        var (fromOpen, fromCheck) = (_open, _check);
        this.Animate(ShapeAnimation, t =>
        {
            _open = fromOpen + (open - fromOpen) * t;
            _check = fromCheck + (check - fromCheck) * t;
            _label.Opacity = Math.Clamp(_open * 2 - 1, 0, 1); // o texto some antes de não caber
            _canvas.Invalidate();
        }, length: 320, easing: Easing.CubicInOut);
    }

    private void Spin()
    {
        // Sem movimento, o anel fica parado, com um pedaço aberto: ainda parece "em andamento".
        if (ReducedMotion.IsOn) { _angle = 0; return; }
        this.Animate(SpinAnimation, t => { _angle = t * 360; _canvas.Invalidate(); }, length: 1000, easing: Easing.Linear, repeat: () => State == MorphState.Busy);
    }

    private void UpdateLabel()
    {
        _label.Text = State == MorphState.Done ? DoneText : Text;
        // Tinta sobre o laranja, branco sobre o verde: é o que dá para ler em cada um.
        if (State == MorphState.Done) _label.TextColor = Colors.White;
        else _label.SetThemeColor(Label.TextColorProperty, "OnAccent");
        _label.Margin = State == MorphState.Done ? new Thickness(23, 0, 0, 0) : 0; // o lugar da marca: 15 dela e 8 de folga
        SemanticProperties.SetDescription(this, State switch { MorphState.Busy => "Enviando, cancelar", MorphState.Done => DoneText, _ => Text });
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var width = Size + (rect.Width - Size) * (float)_open;
        var box = new RectF(rect.Center.X - width / 2, rect.Center.Y - Size / 2, width, Size);
        var accent = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        var busy = 1 - (float)_open;

        canvas.FillColor = State == MorphState.Done ? ThemeColors.Resolve("Success", Colors.Green) : accent.WithAlpha(1 - busy * 0.86f);
        canvas.FillRoundedRectangle(box, Size / 2);

        canvas.StrokeLineCap = LineCap.Round;
        if (busy > 0.6f)
        {
            canvas.Alpha = (busy - 0.6f) / 0.4f;
            canvas.StrokeColor = accent;
            canvas.StrokeSize = 3;
            var ring = box.Inflate(-3, -3);
            canvas.DrawArc(ring, -(float)_angle, -(float)_angle - 250, true, false);
            canvas.StrokeColor = ThemeColors.Resolve("AccentText", accent);
            canvas.StrokeSize = 2.2f;
            canvas.DrawLine(box.Center.X - 6, box.Center.Y - 6, box.Center.X + 6, box.Center.Y + 6);
            canvas.DrawLine(box.Center.X + 6, box.Center.Y - 6, box.Center.X - 6, box.Center.Y + 6);
            canvas.Alpha = 1;
        }

        if (_check <= 0.5) return;
        // A marca fica à esquerda do texto e é desenhada de ponta a ponta.
        var left = rect.Center.X - (float)_label.Width / 2 - 11.5f;
        PointF a = new(left, rect.Center.Y), b = new(left + 5, rect.Center.Y + 5), c = new(left + 15, rect.Center.Y - 6);
        var done = (float)(_check - 0.5) * 2;
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 2.6f;
        var first = Math.Min(1, done * 3);
        canvas.DrawLine(a, new PointF(a.X + (b.X - a.X) * first, a.Y + (b.Y - a.Y) * first));
        if (done <= 1 / 3f) return;
        var second = (done - 1 / 3f) * 1.5f;
        canvas.DrawLine(b, new PointF(b.X + (c.X - b.X) * second, b.Y + (c.Y - b.Y) * second));
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => _canvas.Invalidate();
}
// /snippet:control.morphbutton
