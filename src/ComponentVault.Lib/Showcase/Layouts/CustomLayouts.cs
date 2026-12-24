namespace ComponentVault.Lib.Showcase.Layouts;

// snippet:control.masonry
/// <summary>Mural de colunas iguais e alturas livres: cada item entra na coluna mais curta.</summary>
public class MasonryLayout : GlidingLayout
{
    public static readonly BindableProperty MinColumnWidthProperty = BindableProperty.Create(nameof(MinColumnWidth), typeof(double), typeof(MasonryLayout), 140.0, propertyChanged: OnPlanChanged);
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(nameof(Spacing), typeof(double), typeof(MasonryLayout), 12.0, propertyChanged: OnPlanChanged);
    public static readonly BindableProperty MaxColumnsProperty = BindableProperty.Create(nameof(MaxColumns), typeof(int), typeof(MasonryLayout), 6, propertyChanged: OnPlanChanged);

    /// <summary>A largura que uma coluna precisa ter: o número de colunas sai dela.</summary>
    public double MinColumnWidth { get => (double)GetValue(MinColumnWidthProperty); set => SetValue(MinColumnWidthProperty, value); }
    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }
    public int MaxColumns { get => (int)GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }

    protected override LayoutPlan Plan(IReadOnlyList<IView> items, double width)
    {
        if (double.IsInfinity(width)) width = MinColumnWidth * 2 + Spacing; // numa rolagem para os lados não há largura para dividir
        return LayoutPlans.Masonry(items.Count, width, LayoutPlans.Columns(width, MinColumnWidth, Spacing, MaxColumns), Spacing,
            (i, column) => items[i].Measure(column, double.PositiveInfinity).Height);
    }
}
// /snippet:control.masonry

// snippet:control.flow
/// <summary>
/// Fila que quebra de linha com um vão só, igual nas duas direções. No FlexLayout o vão é a margem de cada item,
/// que sobra no fim da linha e não entra na conta da altura. Também limita as linhas e diz quantos ficaram de fora.
/// </summary>
public class FlowLayout : GlidingLayout
{
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(nameof(Spacing), typeof(double), typeof(FlowLayout), 8.0, propertyChanged: OnPlanChanged);
    public static readonly BindableProperty AlignProperty = BindableProperty.Create(nameof(Align), typeof(double), typeof(FlowLayout), 0.0, propertyChanged: OnPlanChanged);
    public static readonly BindableProperty MaxLinesProperty = BindableProperty.Create(nameof(MaxLines), typeof(int), typeof(FlowLayout), int.MaxValue, propertyChanged: OnPlanChanged);
    private int _hidden;

    public event EventHandler? HiddenChanged;

    public double Spacing { get => (double)GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

    /// <summary>0 no começo da linha, 0,5 no meio, 1 no fim.</summary>
    public double Align { get => (double)GetValue(AlignProperty); set => SetValue(AlignProperty, value); }
    public int MaxLines { get => (int)GetValue(MaxLinesProperty); set => SetValue(MaxLinesProperty, value); }

    /// <summary>Quantos itens não couberam em <see cref="MaxLines"/>.</summary>
    public int Hidden => _hidden;

    protected override LayoutPlan Plan(IReadOnlyList<IView> items, double width)
    {
        var sizes = items.Select(item => item.Measure(width, double.PositiveInfinity)).Select(size => (size.Width, size.Height)).ToList();
        var plan = LayoutPlans.Flow(sizes, width, Spacing, Align, MaxLines, out var hidden);
        if (hidden != _hidden)
        {
            _hidden = hidden;
            Dispatcher.Dispatch(() => HiddenChanged?.Invoke(this, EventArgs.Empty)); // mudar a tela no meio da medição não vale
        }
        return plan;
    }
}
// /snippet:control.flow

// snippet:control.radial
/// <summary>Itens em volta de um centro. Girar (<see cref="Turn"/>) só desloca os itens, sem refazer o layout.</summary>
public class RadialLayout : GlidingLayout
{
    public static readonly BindableProperty TurnProperty = BindableProperty.Create(nameof(Turn), typeof(double), typeof(RadialLayout), 0.0, propertyChanged: (b, _, _) => ((RadialLayout)b).Rotate());
    public static readonly BindableProperty SideProperty = BindableProperty.Create(nameof(Side), typeof(double), typeof(RadialLayout), 260.0, propertyChanged: OnPlanChanged);
    private IReadOnlyList<(double Width, double Height)> _sizes = [];

    /// <summary>Graus, no sentido do relógio.</summary>
    public double Turn { get => (double)GetValue(TurnProperty); set => SetValue(TurnProperty, value); }

    /// <summary>O lado do quadrado; em telas estreitas, vale a largura que houver.</summary>
    public double Side { get => (double)GetValue(SideProperty); set => SetValue(SideProperty, value); }

    protected override LayoutPlan Plan(IReadOnlyList<IView> items, double width)
    {
        _sizes = [.. items.Select(item => item.Measure(double.PositiveInfinity, double.PositiveInfinity)).Select(size => (size.Width, size.Height))];
        return LayoutPlans.Radial(_sizes, Math.Min(width, Side), 0);
    }

    private void Rotate()
    {
        if (Width <= 0 || _sizes.Count != Children.Count) return;
        var side = Math.Min(Width, Side);
        var (start, now) = (LayoutPlans.Radial(_sizes, side, 0).Slots, LayoutPlans.Radial(_sizes, side, Turn).Slots);
        for (var i = 0; i < Children.Count; i++)
            if (Children[i] is VisualElement view) (view.TranslationX, view.TranslationY) = (now[i].X - start[i].X, now[i].Y - start[i].Y);
    }
}
// /snippet:control.radial
