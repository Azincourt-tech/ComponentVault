using Android.App;
using Android.Content.PM;
using Android.OS;

namespace ComponentVault.App;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
                           | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public partial class MainActivity : MauiAppCompatActivity
{
    private SystemBars? _systemBars;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _systemBars = new SystemBars(this);

        // O teclado muda as margens da janela e dispara um novo layout: é aí que se vê se ele abriu.
        if (Window?.DecorView is { } decor && decor.ViewTreeObserver is { } observer)
        {
            observer.GlobalLayout += (_, _) =>
                Controls.SoftKeyboard.Report(
                    AndroidX.Core.View.ViewCompat.GetRootWindowInsets(decor)?.IsVisible(AndroidX.Core.View.WindowInsetsCompat.Type.Ime()) == true);
        }
    }

    protected override void OnResume()
    {
        base.OnResume();
        _systemBars?.Apply();
    }

    protected override void OnDestroy()
    {
        _systemBars?.Dispose();
        _systemBars = null;
        base.OnDestroy();
    }
}
