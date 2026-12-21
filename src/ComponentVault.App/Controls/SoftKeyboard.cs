namespace ComponentVault.App.Controls;

/// <summary>
/// Se o teclado virtual está aberto. O Android avisa pela <c>MainActivity</c>; nas outras plataformas
/// ele fica sempre fechado. A barra inferior do celular some enquanto o teclado está aberto: com a
/// janela encolhida, ela subia junto e cobria o campo em que se digitava.
/// </summary>
public static class SoftKeyboard
{
    public static bool IsVisible { get; private set; }

    public static event EventHandler? VisibilityChanged;

    internal static void Report(bool visible)
    {
        if (visible == IsVisible) return;
        IsVisible = visible;
        VisibilityChanged?.Invoke(null, EventArgs.Empty);
    }
}
