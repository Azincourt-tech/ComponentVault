using ComponentVault.Lib.Showcase.Layouts;

namespace ComponentVault.Lib.Theming;

// snippet:control.autocolumns
/// <summary>
/// Quantas colunas couberem: <c>AutoColumns.MinWidth="150"</c> num <see cref="Grid"/> divide a largura dele em
/// colunas iguais de pelo menos 150 e põe os filhos em ordem. É o <c>auto-fit</c> do CSS.
/// <para>
/// O <c>OnWidth</c> olha a janela; isto olha o próprio Grid. O mesmo painel serve na tela inteira, num card
/// estreito e numa janela dividida.
/// </para>
/// </summary>
public static class AutoColumns
{
    public static readonly BindableProperty MinWidthProperty = BindableProperty.CreateAttached("MinWidth", typeof(double), typeof(AutoColumns), 0.0, propertyChanged: OnMinWidthChanged);
    public static readonly BindableProperty MaxProperty = BindableProperty.CreateAttached("Max", typeof(int), typeof(AutoColumns), int.MaxValue);

    public static double GetMinWidth(BindableObject view) => (double)view.GetValue(MinWidthProperty);
    public static void SetMinWidth(BindableObject view, double value) => view.SetValue(MinWidthProperty, value);
    public static int GetMax(BindableObject view) => (int)view.GetValue(MaxProperty);
    public static void SetMax(BindableObject view, int value) => view.SetValue(MaxProperty, value);

    private static void OnMinWidthChanged(BindableObject view, object oldValue, object newValue)
    {
        if (view is not Grid grid) return;
        grid.SizeChanged -= OnSizeChanged;
        if ((double)newValue > 0) grid.SizeChanged += OnSizeChanged;
    }

    private static void OnSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not Grid { Width: > 0 } grid) return;
        var children = grid.Children.OfType<View>().Where(child => child.IsVisible).ToList();
        // Letra grande pede coluna mais larga: a conta acompanha a escala do sistema.
        var min = GetMinWidth(grid) * Math.Max(1, LargeText.Scale);
        var columns = Math.Min(LayoutPlans.Columns(grid.Width - grid.Padding.HorizontalThickness, min, grid.ColumnSpacing, GetMax(grid)), Math.Max(1, children.Count));
        if (grid.ColumnDefinitions.Count == columns) return;

        grid.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        grid.RowDefinitions = [.. Enumerable.Range(0, (children.Count + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var i = 0; i < children.Count; i++)
        {
            Grid.SetColumn(children[i], i % columns);
            Grid.SetRow(children[i], i / columns);
        }
    }
}
// /snippet:control.autocolumns
