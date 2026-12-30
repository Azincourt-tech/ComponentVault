namespace ComponentVault.Core.Abstractions;

// Contratos que a camada MAUI implementa. Mantê-los aqui deixa as ViewModels
// livres de Microsoft.Maui.* e substituíveis por dublês nos testes.

public interface INavigationService
{
    Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null);

    Task GoBackAsync();
}

/// <summary>ViewModels que recebem parâmetros de navegação (substitui IQueryAttributable, que é do MAUI).</summary>
public interface INavigationAware
{
    void OnNavigatedTo(IReadOnlyDictionary<string, object> parameters);
}

public interface IClipboardService
{
    Task SetTextAsync(string text);
}

public enum ExportOutcome
{
    /// <summary>A pessoa escolheu a pasta, e o arquivo está lá.</summary>
    Saved,

    /// <summary>Entregue ao sistema, que mostra a própria tela: não há mais o que dizer.</summary>
    Shared,

    Canceled,

    Failed,
}

/// <param name="FileName">O nome com que o arquivo ficou, que a pessoa pode ter mudado na hora de salvar.</param>
public readonly record struct ExportResult(ExportOutcome Outcome, string? FileName = null);

public interface IFileExportService
{
    /// <summary>Entrega um arquivo de texto à pessoa, do jeito do aparelho: compartilhar no celular, salvar no computador.</summary>
    Task<ExportResult> ExportAsync(string fileName, string content);
}

public interface ILinkService
{
    /// <summary>Abre o endereço no navegador. Falso quando o aparelho não tem com que abrir.</summary>
    Task<bool> OpenAsync(string url);
}

public interface IAppInfoService
{
    /// <summary>Versão que a pessoa vê na loja (ex.: 0.1.0).</summary>
    string Version { get; }
}

/// <summary>O que cada sistema faz de diferente para instalar a versão nova.</summary>
public interface IUpdateInstaller
{
    /// <summary>Falso no pacote da Play Store: lá quem atualiza é a loja, e o app nem pergunta ao GitHub.</summary>
    bool IsSupported { get; }

    /// <summary>O arquivo do Release que serve neste aparelho. Nulo quando a instalação é à mão: o app abre a página do Release.</summary>
    string? FileName { get; }

    /// <summary>O que a pessoa precisa saber antes de instalar.</summary>
    string HowTo { get; }

    /// <summary>Pasta temporária do que foi baixado. O app a apaga inteira depois de atualizado.</summary>
    string Folder { get; }

    /// <summary>Entrega o arquivo ao sistema, que conduz o resto. Falso quando ele não abriu a instalação.</summary>
    Task<bool> InstallAsync(string path);
}

/// <summary>Aplica o tema escolhido na aplicação em execução.</summary>
public interface IThemeApplier
{
    /// <summary>Tema efetivamente visível agora (resolve "System" para claro ou escuro).</summary>
    bool IsDarkActive { get; }

    void Apply(Models.AppThemePreference preference);
}

public interface IAppPaths
{
    /// <summary>Pasta gravável e privada do app (FileSystem.AppDataDirectory no MAUI).</summary>
    string AppDataDirectory { get; }
}

/// <summary>Arquivos de código-fonte de onde os snippets são extraídos.</summary>
public interface ISnippetSource
{
    IEnumerable<SnippetFile> GetFiles();
}

public sealed record SnippetFile(string Path, string Content);
