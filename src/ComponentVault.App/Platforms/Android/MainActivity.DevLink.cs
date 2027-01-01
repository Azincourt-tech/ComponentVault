#if DEBUG || MEMORY_PROBE
using Android.Content;
using ComponentVault.Core.Models;
using ComponentVault.Core.Services.Theming;

namespace ComponentVault.App;

/// <summary>
/// Link direto para desenvolvimento e capturas, só no Debug: o COMPONENTVAULT_START do Windows, com
/// o app já aberto. Cada comando volta para a Home e abre a rota pedida, sem reiniciar o processo:
/// adb shell "am start -n &lt;pacote&gt;/&lt;activity&gt; --es theme Dark --es start 'component?id=switch&amp;present=true'"
/// </summary>
public partial class MainActivity
{
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent is null) return;

        var theme = intent.GetStringExtra("theme");
        var route = intent.GetStringExtra("start");
        if (intent.GetStringExtra("leak") is { } leak)
        {
            if (int.TryParse(intent.GetStringExtra("enough"), out var enough)) MemoryCare.Enough = enough;
            LeakHunt.Start(leak, intent.GetStringExtra("times"));
            return;
        }
        if (Microsoft.Maui.Controls.Application.Current is not { } app) return;

        app.Dispatcher.Dispatch(async () =>
        {
            if (Enum.TryParse<AppThemePreference>(theme, ignoreCase: true, out var preference))
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                IPlatformApplication.Current?.Services.GetService<IThemeService>()?.Preview(preference);
                Android.Util.Log.Info("CVDEV", $"theme {preference} {clock.ElapsedMilliseconds}ms gref={Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount}");
            }

            if (route is null || Shell.Current is not { } shell) return;
            // "." fica na tela atual (para trocar só o tema).
            if (route != ".") await shell.Navigation.PopToRootAsync(animated: false);
            if (route is not ("" or ".")) await shell.GoToAsync(route, animate: false);

            // Avisa quem captura que a tela abriu e as entradas terminaram: adb logcat -s CVDEV
            if (shell.CurrentPage is { IsLoaded: false } page)
            {
                var loaded = new TaskCompletionSource();
                page.Loaded += (_, _) => loaded.TrySetResult();
                await Task.WhenAny(loaded.Task, Task.Delay(8000));
            }
            await Task.Delay(1300);
            Android.Util.Log.Info("CVDEV", $"ready {route} gref={Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount} heap={GC.GetTotalMemory(false) / 1048576}MB");
        });
    }
}
#endif
