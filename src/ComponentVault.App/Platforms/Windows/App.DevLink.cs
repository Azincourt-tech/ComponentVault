#if DEBUG
using ComponentVault.Core.Models;
using ComponentVault.Core.Services.Theming;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App.WinUI;

/// <summary>
/// Link direto para desenvolvimento e capturas, só no Debug: troca de tela com o app já aberto, sem trazer a janela para
/// a frente. Com COMPONENTVAULT_LINK apontando para um arquivo de texto, cada "tema|rota" gravado nele volta para a Home
/// e abre a rota pedida; quando a tela termina de abrir, a mesma linha aparece no arquivo de nome igual com ".pronto".
/// A linha "menu", com qualquer coisa depois para não repetir a anterior, abre ou fecha o painel lateral.
/// </summary>
public partial class App
{
    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);
        if (Environment.GetEnvironmentVariable("COMPONENTVAULT_LINK") is not { Length: > 0 } path) return;
        var app = Microsoft.Maui.Controls.Application.Current!;
        var last = string.Empty;
        app.Dispatcher.StartTimer(TimeSpan.FromMilliseconds(150), () =>
        {
            if (Read(path) is { Length: > 0 } link && link != last) _ = TryOpenAsync(last = link, path);
            return true;
        });
    }

    // O que falhou aparece no mesmo arquivo, em vez de só não abrir.
    private static async Task TryOpenAsync(string link, string path)
    {
        try
        {
            await OpenAsync(link, path);
        }
        catch (Exception ex)
        {
            await File.WriteAllTextAsync(path + ".pronto", $"{link} ERRO {ex}");
        }
    }

    private static string Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
        }
        catch (IOException)
        {
            return string.Empty; // ainda está sendo gravado: fica para a próxima
        }
    }

    private static async Task OpenAsync(string link, string path)
    {
        if (link.StartsWith("menu", StringComparison.Ordinal))
        {
            IPlatformApplication.Current?.Services.GetService<SidePanelViewModel>()?.ToggleWidthCommand.Execute(null);
            await Task.Delay(700);
            await File.WriteAllTextAsync(path + ".pronto", link);
            return;
        }
        var parts = link.Split('|', 2);
        if (Enum.TryParse<AppThemePreference>(parts[0], ignoreCase: true, out var theme))
            IPlatformApplication.Current?.Services.GetService<IThemeService>()?.Preview(theme);

        if (parts.Length > 1 && Shell.Current is { } shell)
        {
            await shell.Navigation.PopToRootAsync(animated: false);
            if (parts[1].Length > 0) await shell.GoToAsync(parts[1], animate: false);
            for (var i = 0; i < 80 && shell.CurrentPage is not { IsLoaded: true }; i++) await Task.Delay(100);
        }
        await Task.Delay(1300);
        await File.WriteAllTextAsync(path + ".pronto", link);
    }
}
#endif
