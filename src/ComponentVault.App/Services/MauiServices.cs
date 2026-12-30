using System.Reflection;
using ComponentVault.App.Views.Detail;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Lib.Showcase;
using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Services;

public sealed class MauiAppPaths : IAppPaths
{
    public string AppDataDirectory => FileSystem.Current.AppDataDirectory;
}

public sealed class MauiClipboardService : IClipboardService
{
    public Task SetTextAsync(string text) => Clipboard.Default.SetTextAsync(text);
}

public sealed class MauiFileExportService : IFileExportService
{
    public async Task<ExportResult> ExportAsync(string fileName, string content)
    {
        try
        {
#if WINDOWS
            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
            var result = await CommunityToolkit.Maui.Storage.FileSaver.Default.SaveAsync(fileName, stream, CancellationToken.None);
            if (result.IsSuccessful) return new(ExportOutcome.Saved, Path.GetFileName(result.FilePath));
            // Fechar a janela também chega como falha: só um erro de gravação é erro de verdade.
            return new(result.Exception is IOException or UnauthorizedAccessException ? ExportOutcome.Failed : ExportOutcome.Canceled);
#else
            var folder = Path.Combine(FileSystem.Current.CacheDirectory, "codigo");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, fileName);
            await File.WriteAllTextAsync(path, content);
            // Como texto puro: poucos apps dizem aceitar .cs ou .xaml, e quase todos aceitam texto.
            await Share.Default.RequestAsync(new ShareFileRequest(fileName, new ShareFile(path, "text/plain")));
            return new(ExportOutcome.Shared);
#endif
        }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Exportar {fileName}: {e.Message}");
            return new(ExportOutcome.Failed);
        }
    }
}

public sealed class MauiAppInfoService : IAppInfoService
{
    // No Windows vem um quarto número, interno (0.1.0.1).
    public string Version => string.Join('.', AppInfo.Current.VersionString.Split('.').Take(3));
}

/// <summary>
/// No Windows, o app avisa e abre a página do Release, e a pessoa troca a pasta. Um programa que baixa um pacote, troca
/// os próprios arquivos e reabre se parece com um malicioso, e o app não tem certificado que diga o contrário.
/// No pacote da Play Store, nem o aviso existe: quem atualiza é a loja (veja StoreBuild no .csproj).
/// </summary>
public sealed class ManualUpdateInstaller : IUpdateInstaller
{
#if STORE
    public bool IsSupported => false;
#else
    public bool IsSupported => true;
#endif

    public string? FileName => null;

    public string HowTo => "Baixe o zip no GitHub, feche o app e extraia no lugar da pasta antiga. Favoritos e preferências continuam.";

    public string Folder => Path.Combine(FileSystem.Current.CacheDirectory, "atualizacao");

    public Task<bool> InstallAsync(string path) => Task.FromResult(false);
}

public sealed class MauiLinkService : ILinkService
{
    public async Task<bool> OpenAsync(string url)
    {
        try
        {
            return await Browser.Default.OpenAsync(new Uri(url), BrowserLaunchMode.External);
        }
        catch (Exception e)
        {
            // Aparelho sem navegador: cada sistema avisa com uma exceção diferente.
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Link {url}: {e.Message}");
            return false;
        }
    }
}

/// <summary>Traduz a preferência do usuário para a paleta do design system (Claro, Escuro, Vidro).</summary>
public sealed class MauiThemeApplier : IThemeApplier
{
    private bool _followSystem;
    private bool _subscribed;

    public bool IsDarkActive => VaultThemeManager.Current != VaultPalette.Light;

    public void Apply(AppThemePreference preference)
    {
        // A leitura da preferência termina fora da UI thread; a troca de tema precisa voltar para ela.
        // Usa o Dispatcher da Application (capturado na UI thread): no Windows, MainThread.BeginInvoke
        // chamado de uma thread de fundo durante a abertura falha com "Unable to find main thread".
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || !dispatcher.IsDispatchRequired)
        {
            ApplyOnMainThread(preference);
        }
        else
        {
            dispatcher.Dispatch(() => ApplyOnMainThread(preference));
        }
    }

    private void ApplyOnMainThread(AppThemePreference preference)
    {
        if (Application.Current is not { } app) return;

        _followSystem = preference == AppThemePreference.System;
        var palette = preference switch
        {
            AppThemePreference.Light => VaultPalette.Light,
            AppThemePreference.Dark => VaultPalette.Dark,
            AppThemePreference.Glass => VaultPalette.Glass,
            _ => app.PlatformAppTheme == AppTheme.Dark ? VaultPalette.Dark : VaultPalette.Light,
        };
        VaultThemeManager.Apply(palette, _followSystem);

        if (!_subscribed)
        {
            app.RequestedThemeChanged += OnSystemThemeChanged;
            _subscribed = true;
        }
    }

    // Só importa no modo "Sistema": o SO trocou de claro para escuro (ou o contrário).
    private void OnSystemThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (!_followSystem) return;
        var palette = e.RequestedTheme == AppTheme.Dark ? VaultPalette.Dark : VaultPalette.Light;
        if (palette != VaultThemeManager.Current) VaultThemeManager.Apply(palette, followSystem: true);
    }
}

public sealed class ShellNavigationService : INavigationService
{
    private Func<Task>? _next;
    private bool _moving;

    public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null) => RunAsync(() =>
    {
        // De um componente para outro, pelo painel lateral, a página é a mesma.
        if (route == Routes.ComponentDetail && parameters is not null && Shell.Current is AppShell { CurrentPage: ComponentDetailPage page } shell)
        {
            page.SwitchTo(parameters);
            shell.MarkPlace();
            return Task.CompletedTask;
        }
        return parameters is null
            ? Shell.Current.GoToAsync(route)
            : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters));
    });

    public Task GoBackAsync() => RunAsync(() =>
    {
        if (Shell.Current is not AppShell { CurrentPage: ComponentDetailPage page } shell || !page.TryGoBack()) return Shell.Current.GoToAsync("..");
        shell.MarkPlace();
        return Task.CompletedTask;
    });

    // O Shell não aceita uma navegação no meio de outra, e no painel dá para clicar mais rápido que a troca de página:
    // enquanto ela acontece, guarda só o último pedido.
    private async Task RunAsync(Func<Task> move)
    {
        if (_moving)
        {
            _next = move;
            return;
        }
        _moving = true;
        try
        {
            await move();
            while (_next is { } next)
            {
                _next = null;
                await next();
            }
        }
        finally
        {
            (_moving, _next) = (false, null);
        }
    }
}

/// <summary>
/// Lê o código-fonte que a Lib embute como recurso ("snippets/..."), de onde saem os snippets
/// exibidos. Assim o texto na aba Código é sempre o do componente compilado.
/// </summary>
public sealed class EmbeddedSnippetSource : ISnippetSource
{
    private const string Prefix = "snippets/";

    // Os arquivos entram com ".src" no fim: o XamlC descarta, no Release, todo recurso terminado
    // em .xaml (ver ComponentVault.Lib.csproj).
    private const string Suffix = ".src";

    public IEnumerable<SnippetFile> GetFiles()
    {
        var assembly = typeof(PreviewRegistry).Assembly;
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is null) continue;

            using var reader = new StreamReader(stream);
            var path = name[Prefix.Length..];
            if (path.EndsWith(Suffix, StringComparison.Ordinal)) path = path[..^Suffix.Length];
            yield return new SnippetFile(path, reader.ReadToEnd());
        }
    }
}
