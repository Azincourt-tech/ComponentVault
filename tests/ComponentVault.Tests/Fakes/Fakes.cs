using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Services.Preferences;
using ComponentVault.Core.Services.Shelf;

namespace ComponentVault.Tests.Fakes;

internal sealed class FakeNavigation : INavigationService
{
    public List<(string Route, IReadOnlyDictionary<string, object>? Parameters)> Calls { get; } = [];

    public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null)
    {
        Calls.Add((route, parameters));
        return Task.CompletedTask;
    }

    public Task GoBackAsync()
    {
        Calls.Add(("..", null));
        return Task.CompletedTask;
    }
}

internal sealed class FakeClipboard : IClipboardService
{
    public string? Text { get; private set; }

    public Task SetTextAsync(string text)
    {
        Text = text;
        return Task.CompletedTask;
    }
}

internal sealed class FakeFileExport : IFileExportService
{
    public List<(string Name, string Content)> Files { get; } = [];

    public Func<Task<ExportResult>> Answer { get; set; } = () => Task.FromResult(new ExportResult(ExportOutcome.Shared));

    public Task<ExportResult> ExportAsync(string fileName, string content)
    {
        Files.Add((fileName, content));
        return Answer();
    }
}

internal sealed class FakeAppInfo(string version = "1.2.3") : IAppInfoService
{
    public string Version => version;
}

internal sealed class FakeLinks : ILinkService
{
    public bool Works { get; set; } = true;

    public List<string> Opened { get; } = [];

    public Task<bool> OpenAsync(string url)
    {
        Opened.Add(url);
        return Task.FromResult(Works);
    }
}

internal sealed class FakeInstaller(string folder) : IUpdateInstaller
{
    public bool IsSupported { get; set; } = true;

    public string? FileName { get; set; } = "app.apk";

    public string Folder => folder;

    public string HowTo => "Confirme na tela do sistema.";

    public bool Works { get; set; } = true;

    public List<string> Installed { get; } = [];

    public Task<bool> InstallAsync(string path)
    {
        Installed.Add(path);
        return Task.FromResult(Works);
    }
}

internal sealed class FakeThemeApplier : IThemeApplier
{
    public List<AppThemePreference> Applied { get; } = [];

    /// <summary>Simula o "System" do SO; Light/Dark explícitos vencem.</summary>
    public bool SystemIsDark { get; set; }

    public bool IsDarkActive => Applied.Count == 0 || Applied[^1] == AppThemePreference.System
        ? SystemIsDark
        : Applied[^1] != AppThemePreference.Light;

    public void Apply(AppThemePreference preference) => Applied.Add(preference);
}

internal sealed class InMemoryPreferenceStore : IPreferenceStore
{
    public Dictionary<string, string> Values { get; } = [];

    public Task<string?> GetAsync(string key) => Task.FromResult(Values.GetValueOrDefault(key));

    public Task SetAsync(string key, string value)
    {
        Values[key] = value;
        return Task.CompletedTask;
    }
}

internal sealed class InMemoryShelfStore : IShelfStore
{
    public Dictionary<string, ShelfItem> Rows { get; } = [];

    /// <summary>Segura a leitura até o teste soltar, como um disco lento na abertura.</summary>
    public TaskCompletionSource? Loading { get; init; }

    /// <summary>O mesmo para a gravação.</summary>
    public TaskCompletionSource? Saving { get; init; }

    public bool Fails { get; set; }

    public async Task<IReadOnlyList<ShelfItem>> LoadAsync()
    {
        ShelfItem[] rows = [.. Rows.Values];
        if (Loading is not null) await Loading.Task;
        return Fails ? throw new IOException("disco cheio") : rows;
    }

    public async Task SaveAsync(IReadOnlyCollection<ShelfItem> items)
    {
        if (Fails) throw new IOException("disco cheio");
        if (Saving is not null) await Saving.Task;
        foreach (var item in items)
        {
            if (item.IsEmpty) Rows.Remove(item.Id);
            else Rows[item.Id] = item;
        }
    }
}

internal sealed class FakeSnippetSource(params SnippetFile[] files) : ISnippetSource
{
    public IEnumerable<SnippetFile> GetFiles() => files;
}

internal sealed class TempDirectory : IAppPaths, IDisposable
{
    public string AppDataDirectory { get; } = Directory.CreateTempSubdirectory("cv-tests-").FullName;

    public void Dispose()
    {
        try
        {
            Directory.Delete(AppDataDirectory, recursive: true);
        }
        catch (IOException)
        {
            // O SQLite pode segurar o arquivo por alguns ms; a pasta é temporária de qualquer jeito.
        }
    }
}
