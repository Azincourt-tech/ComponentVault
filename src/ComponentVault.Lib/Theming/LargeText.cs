namespace ComponentVault.Lib.Theming;

/// <summary>
/// A escala de letra que a pessoa escolheu no sistema. Com letra grande, dois campos lado a lado cortam o
/// que se digita: <c>LargeText.Stack="True"</c> num <see cref="Grid"/> põe um embaixo do outro.
/// </summary>
public static class LargeText
{
    private const double StackFrom = 1.3;

    /// <summary>1 é o tamanho normal; 2, o maior do Android.</summary>
    public static double Scale
    {
        get
        {
            try
            {
#if ANDROID
                return Android.App.Application.Context.Resources?.Configuration?.FontScale ?? 1;
#elif WINDOWS
                return new Windows.UI.ViewManagement.UISettings().TextScaleFactor;
#else
                return 1;
#endif
            }
            catch
            {
                return 1; // sem a opção do sistema, vale o tamanho normal
            }
        }
    }

    public static readonly BindableProperty StackProperty = BindableProperty.CreateAttached(
        "Stack", typeof(bool), typeof(LargeText), false, propertyChanged: OnStackChanged);

    public static bool GetStack(BindableObject view) => (bool)view.GetValue(StackProperty);
    public static void SetStack(BindableObject view, bool value) => view.SetValue(StackProperty, value);

    /// <summary>Espaço entre os empilhados. O padrão serve a campos; um título e o seu valor pedem menos.</summary>
    public static readonly BindableProperty StackSpacingProperty = BindableProperty.CreateAttached(
        "StackSpacing", typeof(double), typeof(LargeText), 16d);

    public static double GetStackSpacing(BindableObject view) => (double)view.GetValue(StackSpacingProperty);
    public static void SetStackSpacing(BindableObject view, double value) => view.SetValue(StackSpacingProperty, value);

    private static void OnStackChanged(BindableObject view, object oldValue, object newValue)
    {
        if (view is not Grid grid) return;
        grid.Loaded -= OnLoaded;
        if (newValue is true) grid.Loaded += OnLoaded;
    }

    private static void OnLoaded(object? sender, EventArgs e)
    {
        if (sender is not Grid grid || Scale < StackFrom || grid.ColumnDefinitions.Count < 2) return;

        // Quem divide a mesma célula (o campo e o indicador de espera dele) continua junto.
        var cells = grid.Children.OfType<View>().GroupBy(child => (Row: Grid.GetRow(child), Column: Grid.GetColumn(child)))
            .OrderBy(cell => cell.Key.Row).ThenBy(cell => cell.Key.Column).ToList();
        grid.RowDefinitions = [.. cells.Select(_ => new RowDefinition(GridLength.Auto))];
        for (var row = 0; row < cells.Count; row++)
            foreach (var child in cells[row].ToList())
            {
                Grid.SetColumn(child, 0);
                Grid.SetRow(child, row);
            }
        grid.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
        grid.RowSpacing = Math.Max(grid.RowSpacing, GetStackSpacing(grid));
    }
}
