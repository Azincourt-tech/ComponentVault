namespace ComponentVault.Lib.Theming;

// snippet:theming.rowselection
/// <summary>
/// Marca de escolhida numa linha de <see cref="CollectionView"/>. O estilo <c>SelectableRow</c> liga o
/// <c>IsOn</c> no estado visual <c>Selected</c>, e a linha diz em <c>Mark</c> qual elemento aparece.
/// Assim o estilo não precisa conhecer os nomes de dentro do template.
/// </summary>
public static class RowSelection
{
    public static readonly BindableProperty IsOnProperty =
        BindableProperty.CreateAttached("IsOn", typeof(bool), typeof(RowSelection), false, propertyChanged: (row, _, _) => Show(row, animate: true));

    public static readonly BindableProperty MarkProperty =
        BindableProperty.CreateAttached("Mark", typeof(View), typeof(RowSelection), null, propertyChanged: (row, _, _) => Show(row, animate: false));

    public static bool GetIsOn(BindableObject row) => (bool)row.GetValue(IsOnProperty);

    public static void SetIsOn(BindableObject row, bool value) => row.SetValue(IsOnProperty, value);

    public static View? GetMark(BindableObject row) => (View?)row.GetValue(MarkProperty);

    public static void SetMark(BindableObject row, View? value) => row.SetValue(MarkProperty, value);

    /// <summary>
    /// Desliga, no Windows, a seleção que a lista desenha por conta própria: a barra azul à esquerda, o fundo
    /// e a segunda caixa de marcar do modo Multiple. No Android não há nada a desligar.
    /// </summary>
    public static readonly BindableProperty HidesNativeProperty =
        BindableProperty.CreateAttached("HidesNative", typeof(bool), typeof(RowSelection), false, propertyChanged: OnHidesNativeChanged);

    public static bool GetHidesNative(BindableObject list) => (bool)list.GetValue(HidesNativeProperty);

    public static void SetHidesNative(BindableObject list, bool value) => list.SetValue(HidesNativeProperty, value);

    private static void OnHidesNativeChanged(BindableObject list, object oldValue, object newValue)
    {
#if WINDOWS
        if (list is not CollectionView view) return;

        view.HandlerChanged -= OnHandlerChanged;
        if (newValue is not true) return;

        view.HandlerChanged += OnHandlerChanged;
        OnHandlerChanged(view, EventArgs.Empty);
#endif
    }

#if WINDOWS
    private static void OnHandlerChanged(object? sender, EventArgs e)
    {
        if ((sender as CollectionView)?.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.ListViewBase native) return;

        native.IsMultiSelectCheckBoxEnabled = false;
        native.Resources["ListViewItemSelectionIndicatorVisualEnabled"] = false;
        foreach (var state in new[] { "Selected", "SelectedPointerOver", "SelectedPressed" })
        {
            native.Resources["ListViewItemBackground" + state] = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }
    }
#endif

    private static void Show(BindableObject row, bool animate)
    {
        if (GetMark(row) is not { } mark) return;

        var isOn = GetIsOn(row);
        mark.CancelAnimations();
        mark.Scale = 1;
        mark.IsVisible = isOn;
        if (!isOn || !animate || !mark.IsLoaded || ReducedMotion.IsOn) return;

        mark.Scale = 0.6;
        _ = mark.ScaleToAsync(1, 140, Easing.CubicOut);
    }
}
// /snippet:theming.rowselection
