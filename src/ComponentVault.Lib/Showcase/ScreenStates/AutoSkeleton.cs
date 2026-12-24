using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.autoskeleton
/// <summary>
/// Esqueleto tirado do próprio conteúdo: mede onde cada texto e cada imagem ficam e desenha o lugar deles.
/// Mudou o layout, o esqueleto muda junto, sem uma segunda versão da tela para manter. Quando os dados
/// chegam, a luz atravessa e deixa o conteúdo pronto atrás dela.
/// <para>
/// Enquanto carrega, os rótulos precisam de um texto qualquer para ter tamanho: use <c>FallbackValue</c> ou
/// <c>TargetNullValue</c> na ligação. Um contêiner que deve virar um bloco só recebe <c>AutoSkeleton.IsBlock</c>.
/// </para>
/// </summary>
[ContentProperty(nameof(Body))]
public class AutoSkeleton : ContentView, IDrawable
{
    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading), typeof(bool), typeof(AutoSkeleton), true, propertyChanged: (view, _, _) => ((AutoSkeleton)view).Change());

    public static readonly BindableProperty BodyProperty = BindableProperty.Create(
        nameof(Body), typeof(View), typeof(AutoSkeleton), null, propertyChanged: (view, before, body) => ((AutoSkeleton)view).SetBody((View?)before, (View?)body));

    public static readonly BindableProperty IsBlockProperty = BindableProperty.CreateAttached("IsBlock", typeof(bool), typeof(AutoSkeleton), false);

    private const string SweepAnimation = "SkeletonSweep", RevealAnimation = "SkeletonReveal";
    private const float Edge = 90; // largura da faixa em que o osso some e o texto aparece
    private readonly List<(View View, Rect Frame, List<RectF> Bones, float Radius)> _parts = [];
    private readonly Grid _stage = [];
    private readonly GraphicsView _canvas;
    private float _sweep = -0.3f, _reveal;

    public AutoSkeleton()
    {
        _canvas = new GraphicsView { Drawable = this, InputTransparent = true, BackgroundColor = Colors.Transparent };
        SemanticProperties.SetDescription(_canvas, "Carregando");
        _stage.Add(_canvas);
        Content = _stage;
        Loaded += (_, _) => Dispatcher.Dispatch(Change);
        Unloaded += (_, _) => { this.AbortAnimation(SweepAnimation); this.AbortAnimation(RevealAnimation); };
        // O tamanho chega antes de os filhos serem posicionados: mede no próximo passo.
        SizeChanged += (_, _) => Dispatcher.Dispatch(() => { if (IsLoading) { FindBones(); _canvas.Invalidate(); } });
    }

    public bool IsLoading { get => (bool)GetValue(IsLoadingProperty); set => SetValue(IsLoadingProperty, value); }

    public View? Body { get => (View?)GetValue(BodyProperty); set => SetValue(BodyProperty, value); }

    public static bool GetIsBlock(BindableObject view) => (bool)view.GetValue(IsBlockProperty);

    public static void SetIsBlock(BindableObject view, bool value) => view.SetValue(IsBlockProperty, value);

    private void SetBody(View? before, View? body)
    {
        if (before is not null) _stage.Remove(before);
        if (body is null) return;
        body.Opacity = 0; // até medir, nada aparece
        _stage.Insert(0, body);
    }

    private void Change()
    {
        if (!IsLoaded || Body is null) return;
        AutomationProperties.SetExcludedWithChildren(Body, IsLoading);
        this.AbortAnimation(RevealAnimation);
        if (IsLoading)
        {
            FindBones();
            _reveal = 0;
            Paint();
            Body.Opacity = 1;
            _canvas.IsVisible = true;
            if (!ReducedMotion.IsOn)
                this.Animate(SweepAnimation, t => { _sweep = -0.3f + (float)t * 1.6f; _canvas.Invalidate(); }, length: 1500, easing: Easing.Linear, repeat: () => IsLoading);
            return;
        }

        if (_parts.Count == 0) FindBones();
        Body.Opacity = 1;
        if (ReducedMotion.IsOn) { Finish(); return; }
        this.Animate(RevealAnimation, t => { _reveal = (float)t; Paint(); }, length: 700, easing: Easing.CubicInOut, finished: (_, cancelled) => { if (!cancelled) Finish(); });

        void Finish()
        {
            this.AbortAnimation(SweepAnimation);
            _reveal = 1;
            Paint();
            _canvas.IsVisible = false;
        }
    }

    // ----- Medir -----

    private void FindBones()
    {
        foreach (var part in _parts) part.View.Opacity = 1;
        _parts.Clear();
        if (Body is not null) Visit(Body, Body.X, Body.Y);
        foreach (var part in _parts) part.View.Opacity = 0;
    }

    private void Visit(View view, double x, double y)
    {
        if (!view.IsVisible) return;
        if (!GetIsBlock(view))
        {
            if (view is Layout layout)
            {
                foreach (var child in layout.OfType<View>()) Visit(child, x + child.X, y + child.Y);
                return;
            }

            if (view is IContentView { Content: View inner } && view is Border or ContentView)
            {
                Visit(inner, x + inner.X, y + inner.Y);
                return;
            }
        }

        var frame = new Rect(x, y, view.Width, view.Height);
        if (frame.Width <= 0 || frame.Height <= 0) return;
        _parts.Add(view is Label label ? (view, frame, Lines(label, frame), 5) : (view, frame, [frame], Radius(view)));
    }

    /// <summary>Uma barra por linha de texto, na largura do texto e não na da coluna. A última linha é mais curta.</summary>
    private static List<RectF> Lines(Label label, Rect frame)
    {
        var natural = label.Measure(double.PositiveInfinity, double.PositiveInfinity);
        // No Android, medir sem limite deixa o texto nativo montado numa linha só: pede um layout para desfazer.
        label.InvalidateMeasure();
        // Pela altura sobra uma linha quando a entrelinha é larga; pela largura falta quando o texto tem quebras.
        var count = Math.Max(1, (int)Math.Round(frame.Height / Math.Max(1, natural.Height)));
        if (label.Text?.Contains('\n') != true) count = Math.Min(count, (int)Math.Ceiling(natural.Width / frame.Width * 1.06));
        count = Math.Max(1, count);
        var (line, bar) = (frame.Height / count, label.FontSize * (label.FontAutoScalingEnabled ? LargeText.Scale : 1) * 0.72);
        List<RectF> bones = [];
        for (var i = 0; i < count; i++)
        {
            var width = count == 1 ? Math.Min(natural.Width, frame.Width) : i == count - 1 ? frame.Width * 0.6 : frame.Width;
            var left = label.HorizontalTextAlignment switch { TextAlignment.Center => (frame.Width - width) / 2, TextAlignment.End => frame.Width - width, _ => 0 };
            bones.Add(new Rect(frame.X + left, frame.Y + line * i + (line - bar) / 2, width, bar));
        }

        return bones;
    }

    private static float Radius(View view) => view switch
    {
        Border { StrokeShape: RoundRectangle shape } => (float)shape.CornerRadius.TopLeft,
        Button button => Math.Max(0, button.CornerRadius),
        _ => 8,
    };

    // ----- Desenhar -----

    /// <summary>Quanto do lugar já foi atravessado pela luz, de 0 a 1.</summary>
    private float Passed(double x) => Math.Clamp((_reveal * ((float)Width + Edge) - (float)x) / Edge, 0, 1);

    private void Paint()
    {
        foreach (var part in _parts) part.View.Opacity = _reveal >= 1 ? 1 : Passed(part.Frame.X);
        _canvas.Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var bone = ThemeColors.Resolve("SurfaceHover", Colors.LightGray);
        var light = ThemeColors.Resolve("HairlineStrong", Colors.White);
        // A mesma luz para todos os ossos: o degradê é do quadro inteiro, e não de cada barra.
        var paint = new LinearGradientPaint { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0.12) };
        paint.GradientStops =
        [
            new(0, bone), new(Math.Clamp(_sweep - 0.18f, 0, 1), bone), new(Math.Clamp(_sweep, 0, 1), _sweep is > 0 and < 1 ? light : bone),
            new(Math.Clamp(_sweep + 0.18f, 0, 1), bone), new(1, bone),
        ];

        foreach (var (_, frame, bones, radius) in _parts)
        {
            var alpha = 1 - Passed(frame.X);
            if (alpha <= 0) continue;
            // SaveState: no Android, o degradê continuaria valendo para o que vem depois.
            canvas.SaveState();
            canvas.Alpha = alpha;
            canvas.SetFillPaint(paint, rect);
            foreach (var box in bones) canvas.FillRoundedRectangle(box, Math.Min(radius, box.Height / 2));
            canvas.RestoreState();
        }
    }
}
// /snippet:control.autoskeleton
