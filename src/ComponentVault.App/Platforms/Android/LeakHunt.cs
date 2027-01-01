#if DEBUG || MEMORY_PROBE
using ComponentVault.App.Controls;
using ComponentVault.Core.Services.Metadata;

namespace ComponentVault.App;

/// <summary>
/// Procura o que fica preso na memória, só no Debug. Abre cada exemplo algumas vezes, sai dele, coleta e diz quantas
/// das páginas abertas continuam vivas:
/// adb shell "am start -n &lt;pacote&gt;/&lt;activity&gt; --es leak 'button.custom,chips.styled' --es times 3"
/// Com "*" vão todas as variantes, e com "component?id=switch", a rota de verdade. Com "times" em 0, abre cada um uma vez, sem
/// forçar a coleta, e diz quanto cada tela demorou: é o uso de verdade. O resultado sai no log: adb logcat -s CVLEAK
/// </summary>
internal static class LeakHunt
{
    public static void Start(string what, string? times) =>
        Microsoft.Maui.Controls.Application.Current?.Dispatcher.Dispatch(() => _ = RunAsync(what, int.TryParse(times, out var n) ? n : 3));

    private static async Task RunAsync(string what, int times)
    {
        var shell = Shell.Current;
        var catalog = IPlatformApplication.Current!.Services.GetRequiredService<IComponentMetadataService>();
        string[] targets = what == "*" ? [.. catalog.GetAll().SelectMany(c => c.Variants).Select(v => v.Id)] : what.Split(',');
        var seen = new List<(string Target, List<WeakReference> Pages, int Grefs)>();
        await shell.Navigation.PopToRootAsync(false);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        s_natural = times == 0;
        s_views.Clear();
        foreach (var target in targets)
        {
            try
            {
                if (times == 0)
                {
                    var page = await VisitAsync(shell, target);
                    seen.Add((target, [page], 0));
                    Log($"{seen.Count} {target} {s_opening}ms gref={Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount} heap={GC.GetTotalMemory(false) / 1048576}MB");
                    continue;
                }
                await CollectAsync();
                var before = Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount;
                var pages = new List<WeakReference>();
                for (var i = 0; i < times; i++) pages.Add(await VisitAsync(shell, target));
                await CollectAsync();
                var grefs = Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount - before;
                seen.Add((target, pages, grefs));
                Log($"{target} vivas={pages.Count(p => p.IsAlive)}/{times} gref={grefs:+0;-0;0}");
            }
            catch (Exception e)
            {
                Log($"{target} ERRO {e.GetType().Name}: {e.Message}");
            }
        }
        await Task.Delay(1500);
        Log($"ANTES DA COLETA gref={Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount} heap={GC.GetTotalMemory(false) / 1048576}MB");
        await CollectAsync();
        // A última página às vezes só é solta na navegação seguinte: o que vale é o que continua vivo no fim.
        foreach (var (target, pages, grefs) in seen.Where(s => s.Pages.Any(p => p.IsAlive)))
        {
            Log($"PRESO {target} {pages.Count(p => p.IsAlive)}/{pages.Count} gref={grefs:+0;-0;0}");
            if (pages.First(p => p.IsAlive).Target is { } page) Log($"    {LeakPath.Find(page)}");
        }
        foreach (var views in s_views.Where(v => v.View.IsAlive).GroupBy(v => v.Target).Where(v => seen.Any(s => s.Target == v.Key && !s.Pages.Any(p => p.IsAlive))))
        {
            Log($"VIEWS {views.Key} {views.Count()}: {string.Join(", ", views.Select(v => v.View.Target?.GetType().Name).GroupBy(n => n).OrderByDescending(n => n.Count()).Take(4).Select(n => $"{n.Count()} {n.Key}"))}");
            if (views.First().View.Target is { } view) Log($"    {LeakPath.Find(view)}");
        }
        Log($"FIM {seen.Count} em {clock.Elapsed.TotalSeconds:0}s gref={Java.Interop.JniEnvironment.Runtime.GlobalReferenceCount} heap={GC.GetTotalMemory(true) / 1048576}MB");
    }

    private static long s_opening;
    private static bool s_natural;

    // As views nativas de cada tela: às vezes a página se solta e elas não.
    private static readonly List<(string Target, WeakReference View)> s_views = [];

    private static async Task<WeakReference> VisitAsync(Shell shell, string target)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (target.Contains('?')) await shell.GoToAsync(target, false);
        else await shell.Navigation.PushAsync(new ContentPage { Content = new GestureScrollView { Content = new PreviewHost { VariantId = target } } }, false);
        var page = new WeakReference(shell.CurrentPage);
        while (shell.CurrentPage is { IsLoaded: false } && clock.ElapsedMilliseconds < 20000) await Task.Delay(10);
        s_opening = clock.ElapsedMilliseconds;
        await Task.Delay(target.Contains('?') ? 1200 : 550);
        if (!s_natural && shell.CurrentPage is IVisualTreeElement tree)
            s_views.AddRange(tree.GetVisualTreeDescendants().OfType<VisualElement>().Select(v => v.Handler?.PlatformView).OfType<object>().Select(v => (target, new WeakReference(v))));
        await shell.Navigation.PopToRootAsync(false);
        await Task.Delay(120);
        return page;
    }

    private static async Task CollectAsync()
    {
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(30);
        }
    }

    private static void Log(string text) => Android.Util.Log.Info("CVLEAK", text);
}
#endif
