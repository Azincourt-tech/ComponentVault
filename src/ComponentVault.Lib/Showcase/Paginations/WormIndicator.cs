using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Paginations;

// snippet:control.wormindicator
/// <summary>
/// Indicador de páginas que acompanha o dedo. <see cref="Position"/> aceita frações (2,4 = 40% do
/// caminho da página 3 para a 4): enquanto se arrasta, o ponto ativo estica até o próximo e depois
/// recolhe a cauda, como uma lagarta. Tocar num ponto avisa qual página foi pedida.
/// </summary>
public class WormIndicator : GraphicsView, IDrawable
{
    public static readonly BindableProperty CountProperty = BindableProperty.Create(
        nameof(Count), typeof(int), typeof(WormIndicator), 5, propertyChanged: (b, _, _) => ((WormIndicator)b).Resize());

    public static readonly BindableProperty PositionProperty = BindableProperty.Create(
        nameof(Position), typeof(double), typeof(WormIndicator), 0d, propertyChanged: (b, _, _) => ((WormIndicator)b).Resize());

    private const float Dot = 8;
    private const float Spacing = 12;

    public WormIndicator()
    {
        Drawable = this;
        HeightRequest = 24;
        BackgroundColor = Colors.Transparent;
        HorizontalOptions = LayoutOptions.Center;
        SemanticProperties.SetDescription(this, "Página");
        Accessible.SetRole(this, TouchRole.Slider);
        Resize();
        EndInteraction += (_, e) =>
        {
            var index = (int)Math.Round((e.Touches[0].X - Start) / (Dot + Spacing));
            if (index >= 0 && index < Count) PageRequested?.Invoke(this, index);
        };
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>Um ponto foi tocado: o número da página (a partir de 0).</summary>
    public event EventHandler<int>? PageRequested;

    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }

    public double Position { get => (double)GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    // Uma folga de 8px em cada ponta: o toque no primeiro e no último ponto também conta.
    private const float Start = 8 + Dot / 2;

    private void Resize()
    {
        WidthRequest = Count * Dot + (Count - 1) * Spacing + 16;
        var page = (int)Math.Round(Position);
        Accessible.SetRange(this, new AccessibleRange(1, Math.Max(1, Count), page + 1, $"{page + 1} de {Count}", by => PageRequested?.Invoke(this, Math.Clamp(page + by, 0, Count - 1))));
        Invalidate();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var y = rect.Center.Y;
        canvas.FillColor = ThemeColors.Resolve("HairlineStrong", Colors.LightGray);
        for (var i = 0; i < Count; i++) canvas.FillCircle(DotX(i), y, Dot / 2);

        // Na primeira metade do caminho a cabeça avança até o próximo ponto; na segunda, a cauda alcança.
        var position = Math.Clamp(Position, 0, Math.Max(0, Count - 1));
        var from = (int)Math.Floor(position);
        var t = (float)(position - from);
        var head = DotX(from) + Math.Min(1, t * 2) * (Dot + Spacing);
        var tail = DotX(from) + Math.Max(0, t * 2 - 1) * (Dot + Spacing);
        if (from >= Count - 1) head = tail = DotX(Count - 1);

        canvas.FillColor = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        canvas.FillRoundedRectangle(tail - Dot / 2, y - Dot / 2, head - tail + Dot, Dot, Dot / 2);
    }

    private static float DotX(int index) => Start + index * (Dot + Spacing);

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.wormindicator
