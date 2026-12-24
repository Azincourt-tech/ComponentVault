using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.statescene
/// <summary>
/// Um traço só que conta o estado: o anel que gira se fecha e ganha a marca de pronto, vira bandeja vazia,
/// triângulo de atenção ou nuvem cortada. Nada some para outra coisa aparecer: os pontos andam.
/// </summary>
public class StateScene : GraphicsView, IDrawable
{
    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(ScreenState), typeof(StateScene), ScreenState.Waiting,
        propertyChanged: (view, before, _) => ((StateScene)view).Change((ScreenState)before));

    private const string MorphAnimation = "StateMorph", SpinAnimation = "StateSpin";
    private StateFigure _from = StateFigures.Loading, _figure = StateFigures.Loading;
    private string _fromColor = "Accent", _color = "Accent";
    private float _progress = 1, _angle, _scale = 1, _shift;

    public StateScene()
    {
        Drawable = this;
        (WidthRequest, HeightRequest) = (120, 120);
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; if (IsBusy) Spin(); };
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(MorphAnimation);
            this.AbortAnimation(SpinAnimation);
        };
    }

    public ScreenState State { get => (ScreenState)GetValue(StateProperty); set => SetValue(StateProperty, value); }

    private bool IsBusy => State is ScreenState.Waiting or ScreenState.Loading;

    private void Change(ScreenState before)
    {
        // Parte do desenho como ele está agora, mesmo no meio de outra transformação.
        (_from, _fromColor) = (_figure, _progress < 0.5f ? _fromColor : _color);
        var target = StateFigures.For(State);
        _color = State switch
        {
            ScreenState.Ready => "SuccessText",
            ScreenState.Failed => "DangerText",
            ScreenState.Offline => "WarningText",
            ScreenState.Empty or ScreenState.NoMatch or ScreenState.Stopped => "InkSecondary",
            _ => "Accent",
        };
        if (State == ScreenState.Ready) Haptics.Confirm();

        this.AbortAnimation(MorphAnimation);
        this.AbortAnimation(SpinAnimation);
        if (ReducedMotion.IsOn || !IsLoaded)
        {
            (_figure, _progress, _angle, _scale, _shift) = (target, 1, 0, 1, 0);
            Invalidate();
            return;
        }

        var angle = _angle;
        this.Animate(MorphAnimation, t =>
        {
            _progress = (float)Easing.CubicInOut.Ease(t);
            _figure = StateFigures.Blend(_from, target, _progress);
            if (!IsBusy) _angle = angle + (360 - angle) * _progress; // completa a volta, para o desenho chegar em pé
            // Pronto dá um salto curto; erro balança. O resto só se transforma.
            _scale = State == ScreenState.Ready ? 1 + 0.08f * (float)Math.Sin(Math.PI * Math.Clamp((t - 0.6) / 0.4, 0, 1)) : 1;
            _shift = State == ScreenState.Failed ? 0.09f * (float)(Math.Sin(t * Math.PI * 7) * t * (1 - t) * 4) : 0;
            Invalidate();
        }, length: 620, easing: Easing.Linear, finished: (_, _) => { if (!IsBusy) _angle = 0; });
        if (IsBusy) Spin();
    }

    private void Spin()
    {
        if (ReducedMotion.IsOn) return; // o anel fica parado e aberto: ainda parece "em andamento"
        var start = _angle;
        this.Animate(SpinAnimation, t => { _angle = (start + (float)t * 360) % 360; Invalidate(); }, length: 1200, easing: Easing.Linear, repeat: () => IsBusy);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var size = Math.Min(rect.Width, rect.Height) / 2 * 0.86f * _scale;
        var (from, to) = (ThemeColors.Resolve(_fromColor, Colors.Gray), ThemeColors.Resolve(_color, Colors.Gray));
        canvas.StrokeColor = new Color(
            from.Red + (to.Red - from.Red) * _progress, from.Green + (to.Green - from.Green) * _progress, from.Blue + (to.Blue - from.Blue) * _progress);
        canvas.StrokeSize = size * 0.095f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.Translate(rect.Center.X + _shift * size, rect.Center.Y);

        canvas.SaveState();
        canvas.Rotate(_angle);
        Stroke(_figure.Outline, 1);
        canvas.RestoreState();
        Stroke(_figure.MarkLine, _figure.Mark);
        Stroke(_figure.DotLine, _figure.Dot);

        void Stroke(System.Numerics.Vector2[] line, float shown)
        {
            if (shown < 0.02f) return;
            var path = new PathF(line[0].X * size, line[0].Y * size);
            for (var i = 1; i < line.Length; i++) path.LineTo(line[i].X * size, line[i].Y * size);
            canvas.Alpha = shown;
            canvas.DrawPath(path);
        }
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.statescene
