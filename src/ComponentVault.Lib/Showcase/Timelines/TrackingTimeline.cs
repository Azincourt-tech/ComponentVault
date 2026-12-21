using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Timelines;

/// <summary>Uma etapa da linha do tempo.</summary>
public sealed record TimelineStep(string Title, string Detail, string Time);

// snippet:control.trackingtimeline
/// <summary>
/// Linha do tempo de acompanhamento. Os textos são Labels comuns (leitor de tela, fonte grande); o
/// trilho é desenhado num GraphicsView ao lado, alinhado ao título de cada etapa. O progresso
/// percorre o trilho até a etapa atual (700 ms ao abrir, 420 ms a cada avanço), as feitas ganham um
/// check e a atual pulsa devagar, a não ser que o sistema peça menos movimento.
/// </summary>
public class TrackingTimeline : Grid, IDrawable
{
    public static readonly BindableProperty CurrentIndexProperty = BindableProperty.Create(
        nameof(CurrentIndex), typeof(int), typeof(TrackingTimeline), 0,
        propertyChanged: (b, _, n) => ((TrackingTimeline)b).AnimateTo((int)n, 420));

    private const string ProgressAnimation = "TimelineProgress";
    private const string PulseAnimation = "TimelinePulse";
    private const float DotRadius = 7f;

    private readonly GraphicsView _rail;
    private readonly VerticalStackLayout _rows = new() { Spacing = 0 };
    private readonly List<(Label Title, Label Detail, Label Time)> _labels = [];
    private float[] _centers = [];
    private double _progress;   // índice "contínuo" da etapa até onde o trilho está pintado
    private float _pulse;       // 0 a 1: anel em volta da etapa atual
    private bool _introPlayed;

    public TrackingTimeline()
    {
        ColumnDefinitions = [new(28), new(GridLength.Star)];
        ColumnSpacing = 12;
        _rail = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent, InputTransparent = true };
        Add(_rail);
        this.Add(_rows, 1);

        // As posições dos títulos só existem depois do layout dos Labels.
        _rows.SizeChanged += (_, _) => Dispatcher.Dispatch(MeasureCenters);
        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged += OnPaletteChanged;
            StartPulse();
        };
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(PulseAnimation);
            this.AbortAnimation(ProgressAnimation);
        };
    }

    /// <summary>Etapa atual. Igual ao número de etapas, todas aparecem concluídas.</summary>
    public int CurrentIndex { get => (int)GetValue(CurrentIndexProperty); set => SetValue(CurrentIndexProperty, value); }

    private IReadOnlyList<TimelineStep> _steps = [];

    public IReadOnlyList<TimelineStep> Steps
    {
        get => _steps;
        set
        {
            _steps = value;
            BuildRows();
        }
    }

    private void BuildRows()
    {
        _rows.Clear();
        _labels.Clear();
        for (var i = 0; i < Steps.Count; i++)
        {
            var step = Steps[i];
            var title = new Label { Text = step.Title, FontFamily = "JakartaRegular", FontSize = 16, LineHeight = 1.2 };
            var detail = new Label { Text = step.Detail, FontFamily = "JakartaRegular", FontSize = 14 };
            var time = new Label { Text = step.Time, FontFamily = "JakartaMedium", FontSize = 13, HorizontalOptions = LayoutOptions.End };
            var row = new Grid
            {
                ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
                ColumnSpacing = 12,
                Padding = new Thickness(0, 0, 0, i == Steps.Count - 1 ? 0 : 20),
                Children = { new VerticalStackLayout { Spacing = 2, Children = { title, detail } } },
            };
            row.Add(time, 1);
            _rows.Add(row);
            _labels.Add((title, detail, time));
        }
        ApplyTextColors();
    }

    // O centro do ponto fica na altura da primeira linha do título de cada etapa.
    private void MeasureCenters()
    {
        _centers = _rows.Children.OfType<View>().Select(row => (float)(row.Y + 10)).ToArray();
        if (!_introPlayed && _centers.Length > 0 && Width > 0)
        {
            _introPlayed = true;
            AnimateTo(CurrentIndex, 700);
        }
        _rail.Invalidate();
    }

    private void AnimateTo(int index, uint length)
    {
        index = Math.Clamp(index, 0, Steps.Count); // igual a Steps.Count: todas concluídas
        ApplyTextColors();
        this.AbortAnimation(ProgressAnimation);
        if (ReducedMotion.IsOn || _centers.Length == 0)
        {
            _progress = index;
            _rail.Invalidate();
            return;
        }
        this.Animate(ProgressAnimation, v => { _progress = v; _rail.Invalidate(); }, _progress, index, length: length, easing: Easing.CubicInOut);
        SemanticProperties.SetDescription(this, index < Steps.Count ? $"Etapa {index + 1} de {Steps.Count}: {Steps[index].Title}" : "Todas as etapas concluídas");
    }

    private void StartPulse()
    {
        if (ReducedMotion.IsOn) return;
        new Animation(v => { _pulse = (float)v; _rail.Invalidate(); }, 0, 1)
            .Commit(this, PulseAnimation, length: 1600, easing: Easing.SinOut, repeat: () => true);
    }

    // Feitas em tinta normal, a atual em negrito, as que faltam apagadas.
    private void ApplyTextColors()
    {
        for (var i = 0; i < _labels.Count; i++)
        {
            var (title, detail, time) = _labels[i];
            var pending = i > CurrentIndex;
            title.FontFamily = i == CurrentIndex ? "JakartaSemiBold" : "JakartaRegular";
            title.SetThemeColor(Label.TextColorProperty, pending ? "InkTertiary" : "Ink");
            detail.SetThemeColor(Label.TextColorProperty, pending ? "InkTertiary" : "InkSecondary");
            time.SetThemeColor(Label.TextColorProperty, i == CurrentIndex ? "AccentText" : "InkTertiary");
            if (i == CurrentIndex) time.Text = "Agora";
            else if (i < Steps.Count) time.Text = Steps[i].Time;
        }
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (_centers.Length == 0) return;
        var x = rect.Center.X;
        var accent = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        var track = ThemeColors.Resolve("HairlineStrong", Colors.LightGray);

        // Trilho em trechos entre os pontos (sem atravessar os pontos vazios): a parte já percorrida
        // na cor de destaque, o resto apagado.
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeSize = 2;
        var reached = YAt(_progress);
        for (var i = 0; i < _centers.Length - 1; i++)
        {
            var start = _centers[i] + DotRadius + 2;
            var end = _centers[i + 1] - DotRadius - 2;
            if (end <= start) continue;
            var split = Math.Clamp(reached, start, end);
            canvas.StrokeColor = accent;
            if (split > start) canvas.DrawLine(x, start, x, split);
            canvas.StrokeColor = track;
            if (split < end) canvas.DrawLine(x, split, x, end);
        }

        for (var i = 0; i < _centers.Length; i++)
        {
            var y = _centers[i];
            if (i <= _progress + 0.001 && i != CurrentIndex)
            {
                canvas.FillColor = accent;
                canvas.FillCircle(x, y, DotRadius);
                DrawCheck(canvas, x, y);
            }
            else if (i == CurrentIndex && _progress >= i - 0.01)
            {
                // Anel que cresce e some, ao redor da etapa atual.
                canvas.FillColor = accent.WithAlpha(0.28f * (1 - _pulse));
                canvas.FillCircle(x, y, DotRadius + 3 + 7 * _pulse);
                canvas.FillColor = accent;
                canvas.FillCircle(x, y, DotRadius);
            }
            else
            {
                canvas.StrokeColor = track;
                canvas.StrokeSize = 2;
                canvas.DrawCircle(x, y, DotRadius - 1);
            }
        }
    }

    private float YAt(double index)
    {
        var low = (int)Math.Floor(index);
        if (low >= _centers.Length - 1) return _centers[^1];
        return _centers[low] + (float)((index - low) * (_centers[low + 1] - _centers[low]));
    }

    private static void DrawCheck(ICanvas canvas, float x, float y)
    {
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 1.8f;
        var path = new PathF(x - 3.2f, y + 0.2f);
        path.LineTo(x - 0.8f, y + 2.6f);
        path.LineTo(x + 3.4f, y - 2.4f);
        canvas.DrawPath(path);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ApplyTextColors();
        _rail.Invalidate();
    }
}
// /snippet:control.trackingtimeline
