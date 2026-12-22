namespace ComponentVault.Lib.Theming;

/// <summary>
/// Tela imersiva no Android: esconde as barras do sistema (voltam com um deslize da borda) e, se
/// pedido, deita a tela. No Android uma página modal fica numa janela própria (um diálogo por cima
/// da atividade), então as barras precisam ser escondidas nessa janela, não na da atividade. Nas
/// outras plataformas não faz nada.
/// </summary>
public static class Immersive
{
    public static void Set(bool on, bool landscape = false)
    {
#if ANDROID
        if (Platform.CurrentActivity is not { } activity) return;
        if (landscape || !on)
        {
            activity.RequestedOrientation = on
                ? Android.Content.PM.ScreenOrientation.SensorLandscape
                : Android.Content.PM.ScreenOrientation.Unspecified;
        }

        var window = TopWindow(activity);
        if (window is null || AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is not { } controller) return;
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

#if ANDROID
    // A janela de cima: a do último diálogo aberto (página modal) ou, sem nenhum, a da atividade.
    private static Android.Views.Window? TopWindow(Android.App.Activity activity)
    {
        if (activity is AndroidX.Fragment.App.FragmentActivity fragments)
        {
            var dialog = fragments.SupportFragmentManager.Fragments
                .OfType<AndroidX.Fragment.App.DialogFragment>()
                .LastOrDefault(f => f.Dialog is { IsShowing: true })?.Dialog;
            if (dialog?.Window is { } dialogWindow) return dialogWindow;
        }
        return activity.Window;
    }
#endif
}
