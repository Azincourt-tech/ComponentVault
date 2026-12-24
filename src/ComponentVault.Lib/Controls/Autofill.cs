namespace ComponentVault.Lib.Controls;

// snippet:control.autofill
/// <summary>
/// Diz ao Android o que o campo pede ("name", "emailAddress", "phone", "postalCode", "creditCardNumber"...),
/// para o preenchimento automático oferecer o que a pessoa já guardou. O MAUI não expõe isso. No
/// Windows não existe serviço igual, e nada acontece.
/// </summary>
public static class Autofill
{
    public static readonly BindableProperty HintProperty = BindableProperty.CreateAttached(
        "Hint", typeof(string), typeof(Autofill), null, propertyChanged: (view, _, _) =>
        {
            if (view is not InputView field) return;
            field.HandlerChanged -= Apply;
            field.HandlerChanged += Apply;
            Apply(field, EventArgs.Empty);
        });

    public static string? GetHint(BindableObject view) => (string?)view.GetValue(HintProperty);

    public static void SetHint(BindableObject view, string? value) => view.SetValue(HintProperty, value);

    private static void Apply(object? sender, EventArgs e)
    {
#if ANDROID
        if (sender is not InputView field || field.Handler?.PlatformView is not Android.Views.View native) return;
        if (GetHint(field) is { Length: > 0 } hint)
        {
            native.SetAutofillHints(hint);
            native.ImportantForAutofill = Android.Views.ImportantForAutofill.Yes;
        }
#endif
    }
}
// /snippet:control.autofill
