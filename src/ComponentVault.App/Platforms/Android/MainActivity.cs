using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using ComponentVault.Lib.Controls;

namespace ComponentVault.App;

// O Label é só o texto embaixo do ícone, onde "Component Gallery" era cortado. O nome do app vem do ApplicationTitle.
[Activity(
    Label = "Components",
    Theme = "@style/AppSplash",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
                           | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public partial class MainActivity : MauiAppCompatActivity
{
    private SystemBars? _systemBars;

    // O MAUI troca o tema ao abrir (sai o da splash): a cor da marca entra de novo a cada troca.
    protected override void OnApplyThemeResource(Android.Content.Res.Resources.Theme? theme, int resid, bool first)
    {
        base.OnApplyThemeResource(theme, resid, first);
        theme?.ApplyStyle(Resource.Style.BrandColors, true);
    }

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

    // Todo toque da janela passa por aqui antes de ir para a tela: a luz do fundo pende para o dedo. Só olha, não toma.
    public override bool DispatchTouchEvent(MotionEvent? ev)
    {
        MemoryCare.Touched();
        switch (ev?.ActionMasked)
        {
            case MotionEventActions.Down or MotionEventActions.Move:
                var density = Resources?.DisplayMetrics?.Density ?? 1;
                AmbientPointer.MoveTo(ev.GetX() / density, ev.GetY() / density);
                break;
            case MotionEventActions.Up or MotionEventActions.Cancel:
                AmbientPointer.Leave();
                break;
        }
        return base.DispatchTouchEvent(ev);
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
