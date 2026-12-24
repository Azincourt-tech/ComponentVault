namespace ComponentVault.App.Controls;

/// <summary>
/// Se o teclado virtual está aberto. O Android avisa pela <c>MainActivity</c>; nas outras plataformas
/// ele fica sempre fechado. A barra inferior do celular some enquanto o teclado está aberto: com a
/// janela encolhida, ela subia junto e cobria o campo em que se digitava.
/// </summary>
public static class SoftKeyboard
{
    public static bool IsVisible { get; private set; }

    /// <summary>Celular deitado com o teclado aberto: sobram uns 170 px, e o campo precisa de todos.</summary>
    public static bool CrowdsScreen(VisualElement view) => IsVisible && view.Window is { Height: > 0 and < ShortHeight };

    /// <summary>Abaixo disto, a tela é baixa: celular deitado ou janela achatada.</summary>
    public const double ShortHeight = 520;

    public static event EventHandler? VisibilityChanged;

    internal static void Report(bool visible)
    {
        if (visible == IsVisible) return;
        IsVisible = visible;
        VisibilityChanged?.Invoke(null, EventArgs.Empty);
    }
}
