namespace ComponentVault.Lib.Theming;

/// <summary>
/// Tela imersiva numa página modal, no Android: esconde as barras do sistema (voltam com um deslize da borda) e, se
/// pedido, deita a tela. No Android uma página modal fica numa janela própria (um diálogo por cima
/// da atividade), então as barras precisam ser escondidas nessa janela, não na da atividade. Nas
/// outras plataformas não faz nada.
/// </summary>
public static class Immersive
{
    public static void Set(bool on, bool landscape = false) => Set(on, landscape, attempts: 10);

    private static void Set(bool on, bool landscape, int attempts)
    {
#if ANDROID
        if (Platform.CurrentActivity is not { } activity) return;
        if (landscape || !on)
        {
            activity.RequestedOrientation = on
                ? Android.Content.PM.ScreenOrientation.SensorLandscape
                : Android.Content.PM.ScreenOrientation.Unspecified;
        }

        // O OnAppearing da página chega antes de o diálogo aparecer. Nesse instante a janela de cima ainda é a
        // da atividade: esconder as barras nela as deixaria sumidas depois de fechar a página. Espera a certa.
        if (DialogWindow(activity) is not { } window)
        {
            if (on && attempts > 0) activity.Window?.DecorView.PostDelayed(() => Set(on, landscape, attempts - 1), 50);
            return;
        }
        if (AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is not { } controller) return;
        var bars = AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars();
        if (on)
        {
            controller.SystemBarsBehavior = AndroidX.Core.View.WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            controller.Hide(bars);
        }
        else
        {
            controller.Show(bars);
        }
#endif
    }

    /// <summary>
    /// Hora, bateria e barra de gestos na cor que contrasta com a paleta, numa página modal que as deixa à vista. O
    /// app já faz isso na janela da atividade, mas a modal tem a própria, e nela os ícones nasciam brancos também no Claro.
    /// </summary>
    public static void MatchBars() => MatchBars(attempts: 10);

    private static void MatchBars(int attempts)
    {
#if ANDROID
        if (Platform.CurrentActivity is not { } activity) return;
        if (DialogWindow(activity) is not { } window)
        {
            if (attempts > 0) activity.Window?.DecorView.PostDelayed(() => MatchBars(attempts - 1), 50);
            return;
        }
        if (AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is not { } bars) return;
        bars.AppearanceLightStatusBars = bars.AppearanceLightNavigationBars = VaultThemeManager.Current == VaultPalette.Light;
#endif
    }

#if ANDROID
    // A janela do último diálogo aberto (a página modal).
    private static Android.Views.Window? DialogWindow(Android.App.Activity activity) =>
        (activity as AndroidX.Fragment.App.FragmentActivity)?.SupportFragmentManager.Fragments
            .OfType<AndroidX.Fragment.App.DialogFragment>()
            .LastOrDefault(f => f.Dialog is { IsShowing: true })?.Dialog?.Window;
#endif
}
