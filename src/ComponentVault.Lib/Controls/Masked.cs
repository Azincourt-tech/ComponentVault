namespace ComponentVault.Lib.Controls;

// snippet:control.masked
/// <summary>
/// Põe uma <see cref="TextMask"/> em qualquer campo: <c>controls:Masked.Mask="Cpf"</c> num <c>Entry</c>
/// comum. O texto que chega pela ligação de dados também sai formatado.
/// </summary>
public static class Masked
{
    public static readonly BindableProperty MaskProperty = BindableProperty.CreateAttached(
        "Mask", typeof(TextMask), typeof(Masked), null, propertyChanged: OnMaskChanged);

    public static TextMask? GetMask(BindableObject view) => (TextMask?)view.GetValue(MaskProperty);

    public static void SetMask(BindableObject view, TextMask? value) => view.SetValue(MaskProperty, value);

    private static void OnMaskChanged(BindableObject view, object? before, object? after)
    {
        if (view is not InputView field) return;
        field.TextChanged -= OnTextChanged;
        if (after is not TextMask mask) return;
        field.TextChanged += OnTextChanged;
        if (!string.IsNullOrEmpty(field.Text)) field.Text = mask.Apply(field.Text);
    }

    private static void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not InputView field || GetMask(field) is not { } mask) return;
        var (text, cursor) = mask.Edit(e.OldTextValue, e.NewTextValue);
        if (text == e.NewTextValue) return;

        // Depois da tecla, e não no meio dela: o Android ainda vai mexer no cursor deste mesmo toque.
        field.Dispatcher.Dispatch(() =>
        {
            if (field.Text != e.NewTextValue) return; // outra tecla chegou antes e já se formata sozinha
            field.Text = text;
            field.CursorPosition = Math.Min(cursor, text.Length);
        });
    }
}
// /snippet:control.masked
