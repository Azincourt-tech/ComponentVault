using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Preferences;
using ComponentVault.Core.Services.Updates;

namespace ComponentVault.Core.ViewModels;

public enum UpdateStage
{
    /// <summary>Ainda não se perguntou ao GitHub.</summary>
    Unknown,
    Checking,
    UpToDate,
    Available,
    Downloading,

    /// <summary>Baixada e conferida: falta a pessoa mandar instalar.</summary>
    Ready,
}

/// <summary>
/// A atualização do app, do aviso à instalação. Vive o app inteiro: sair da tela Sobre não interrompe o download, e o
/// aviso do Início e a tela Sobre contam a mesma história.
/// </summary>
public sealed partial class UpdateViewModel : ObservableObject
{
    /// <summary>A consulta automática espera a abertura do app assentar.</summary>
    public static readonly TimeSpan Settle = TimeSpan.FromSeconds(4);

    public static readonly TimeSpan CheckEvery = TimeSpan.FromDays(1);

    private const string AutoKey = "update.auto";
    private const string CheckedKey = "update.checked";
    private const string LatestKey = "update.latest";
    private const string DismissedKey = "update.dismissed";

    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    private readonly Version _current;
    private readonly IUpdateInstaller _installer;
    private readonly UpdateFeed _feed;
    private readonly IPreferenceStore _preferences;
    private readonly INavigationService _navigation;
    private readonly ILinkService _links;
    private readonly TimeProvider _clock;

    private Task? _starting;
    private bool _restoring;
    private Version? _dismissed;
    private DateTimeOffset? _checkedAt;
    private CancellationTokenSource? _checking;
    private CancellationTokenSource? _downloading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Headline), nameof(Detail), nameof(ActionText), nameof(CanAct), nameof(SideText), nameof(HasSide), nameof(IsDownloading), nameof(ManualSteps), nameof(HasManualSteps))]
    private UpdateStage _stage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Headline), nameof(Detail), nameof(ActionText), nameof(SideText), nameof(HasSide), nameof(ManualSteps), nameof(HasManualSteps), nameof(HasUpdate), nameof(IsOffered), nameof(Changes), nameof(HasChanges), nameof(Teaser))]
    private AppRelease? _release;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TroubleText), nameof(HasTrouble))]
    private UpdateTrouble _trouble;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(Detail))]
    private long _received;

    /// <summary>Perguntar ao GitHub uma vez por dia, ao abrir o app.</summary>
    [ObservableProperty]
    private bool _checksAlone = true;

    public UpdateViewModel(IAppInfoService app, IUpdateInstaller installer, UpdateFeed feed, IPreferenceStore preferences,
        INavigationService navigation, ILinkService links, TimeProvider clock)
    {
        _current = AppRelease.ReadVersion(app.Version) ?? new Version(0, 0, 0);
        (_installer, _feed, _preferences, _navigation, _links, _clock) = (installer, feed, preferences, navigation, links, clock);
    }

    public bool IsSupported => _installer.IsSupported;

    public bool HasUpdate => Release is not null;

    /// <summary>O Início avisa até a pessoa dizer "agora não" para esta versão. A tela Sobre continua mostrando.</summary>
    public bool IsOffered => Release is { } release && release.Version != _dismissed;

    public IReadOnlyList<string> Changes => Release?.Changes ?? [];

    public bool HasChanges => Changes.Count > 0;

    /// <summary>Uma frase do que mudou, para o aviso do Início.</summary>
    public string Teaser => HasChanges ? Changes[0] : "Veja como atualizar na tela Sobre.";

    public bool IsDownloading => Stage == UpdateStage.Downloading;

    public double Progress => File is { Size: > 0 } file ? Math.Clamp((double)Received / file.Size, 0, 1) : 0;

    public string Headline => Stage switch
    {
        UpdateStage.Unknown => "Atualizações",
        UpdateStage.Checking => "Procurando atualização",
        UpdateStage.UpToDate => "Você tem a versão mais nova",
        UpdateStage.Downloading => $"Baixando a versão {Release?.Version}",
        UpdateStage.Ready => $"Versão {Release?.Version} pronta para instalar",
        _ => $"Versão {Release?.Version} disponível",
    };

    public string Detail => Stage switch
    {
        UpdateStage.Checking => "Perguntando ao GitHub.",
        UpdateStage.UpToDate when _checkedAt is { } at => $"Conferido {Day(at)} às {Local(at):HH:mm}.",
        UpdateStage.Downloading => $"{Megabytes(Received)} de {Megabytes(File?.Size ?? 0)} MB",
        UpdateStage.Ready => _installer.HowTo,
        UpdateStage.Available => string.Join(", ", new[]
        {
            Release?.PublishedAt is { } at ? $"Publicada {Day(at)}" : null,
            $"você tem a {_current}",
        }.OfType<string>()) + ".",
        _ => $"Você tem a versão {_current}.",
    };

    /// <summary>Quando a instalação é à mão, os passos aparecem antes do botão que abre a página.</summary>
    public string? ManualSteps => Stage == UpdateStage.Available && File is null ? _installer.HowTo : null;

    public bool HasManualSteps => ManualSteps is not null;

    public string ActionText => Stage switch
    {
        UpdateStage.Checking => "Procurando…",
        UpdateStage.Available => File is { } file ? $"Baixar ({Megabytes(file.Size)} MB)" : "Abrir no GitHub",
        UpdateStage.Downloading => "Baixando…",
        UpdateStage.Ready => "Instalar",
        _ => "Procurar atualização",
    };

    /// <summary>Durante a consulta o botão continua ligado, e o toque é ignorado: desligado, ele perderia o foco no Windows.</summary>
    public bool CanAct => Stage != UpdateStage.Downloading;

    public string SideText => Stage == UpdateStage.Downloading ? "Cancelar" : "Ver no GitHub";

    public bool HasSide => Stage == UpdateStage.Downloading || (Stage is UpdateStage.Available or UpdateStage.Ready && File is not null);

    public bool HasTrouble => Trouble != UpdateTrouble.None;

    public string? TroubleText => Trouble switch
    {
        UpdateTrouble.None => null,
        UpdateTrouble.Offline => "Não deu para falar com o GitHub. Confira a internet e tente de novo.",
        UpdateTrouble.Limited => "O GitHub recebeu consultas demais desta rede. Tente de novo daqui a uma hora.",
        UpdateTrouble.Damaged => "O arquivo não chegou inteiro e foi apagado. Baixe de novo.",
        UpdateTrouble.Disk => "Não deu para gravar o arquivo. Confira o espaço livre no aparelho.",
        UpdateTrouble.NotOpened => "Não deu para abrir a instalação. Você pode baixar pelo GitHub.",
        UpdateTrouble.NoBrowser => $"Não deu para abrir o navegador. O endereço é {Release?.Page}",
        _ => "O GitHub não respondeu como esperado. Tente mais tarde.",
    };

    private ReleaseFile? File => Release?.Find(AppRelease.SumsName) is null ? null : Release.Find(_installer.FileName);

    private string FilePath => Path.Combine(_installer.Folder, Release!.Version.ToString(), File!.Name);

    /// <summary>
    /// Chamado uma vez, depois da primeira tela. Mostra o que já se sabia e pergunta ao GitHub se faz mais de um dia.
    /// Sem internet, não diz nada: ninguém pediu.
    /// </summary>
    public Task StartAsync() => _starting ??= IsSupported ? RunStartAsync() : Task.CompletedTask;

    private async Task RunStartAsync()
    {
        try
        {
            await RestoreAsync();
            if (!ChecksAlone || !IsDue(_checkedAt, _clock.GetUtcNow())) return;

            await Task.Delay(Settle, _clock);
            if (ChecksAlone && Stage is UpdateStage.Unknown or UpdateStage.UpToDate or UpdateStage.Available) await CheckAsync(quiet: true);
        }
        catch (Exception error)
        {
            // O banco pode falhar (disco cheio): o app funciona sem esta parte.
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Atualização: {error.Message}");
        }
    }

    /// <summary>Um relógio que voltou no tempo não pode calar a consulta para sempre.</summary>
    public static bool IsDue(DateTimeOffset? last, DateTimeOffset now) => last is not { } at || now - at >= CheckEvery || at > now;

    private async Task RestoreAsync()
    {
        var alone = await _preferences.GetAsync(AutoKey) != "false";
        var latest = await _preferences.GetAsync(LatestKey);
        var checkedAt = await _preferences.GetAsync(CheckedKey);
        _dismissed = AppRelease.ReadVersion(await _preferences.GetAsync(DismissedKey));

        _restoring = true;
        ChecksAlone = alone;
        _restoring = false;

        if (_checking is null && _checkedAt is null) // a pessoa pode ter sido mais rápida que o disco
        {
            if (DateTimeOffset.TryParse(checkedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)) _checkedAt = at;
            Offer(ReadSaved(latest));
        }

        if (Release is null) await Task.Run(() => Remove(_installer.Folder)); // já atualizado: o que foi baixado não serve mais
    }

    // Uma resposta guardada que não se lê mais não pode impedir a próxima consulta.
    private static AppRelease? ReadSaved(string? json)
    {
        try
        {
            return string.IsNullOrEmpty(json) ? null : AppRelease.Read(json);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    partial void OnChecksAloneChanged(bool value)
    {
        if (!_restoring) _ = SaveAsync(AutoKey, value ? "true" : "false");
    }

    /// <summary>O botão principal, que faz o próximo passo.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ActAsync() => Stage switch
    {
        UpdateStage.Unknown or UpdateStage.UpToDate => CheckAsync(quiet: false),
        UpdateStage.Available => File is null ? OpenPageAsync() : DownloadAsync(),
        UpdateStage.Ready => InstallAsync(),
        _ => Task.CompletedTask,
    };

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SideAsync()
    {
        if (Stage != UpdateStage.Downloading) return OpenPageAsync();
        _downloading?.Cancel();
        return Task.CompletedTask;
    }

    /// <summary>Do aviso do Início para a tela Sobre, onde está o resto.</summary>
    [RelayCommand]
    private Task OpenDetailsAsync() => _navigation.GoToAsync(Routes.About);

    [RelayCommand]
    private Task DismissAsync()
    {
        _dismissed = Release?.Version;
        OnPropertyChanged(nameof(IsOffered));
        return SaveAsync(DismissedKey, _dismissed?.ToString() ?? "");
    }

    private async Task CheckAsync(bool quiet)
    {
        StopChecking(); // a consulta pedida toma o lugar da automática
        using var request = _checking = new CancellationTokenSource(UpdateFeed.Patience, _clock);
        var before = Stage;
        if (!quiet) (Stage, Trouble) = (UpdateStage.Checking, UpdateTrouble.None);
        try
        {
            string? latest;
            AppRelease? release;
            try
            {
                latest = await _feed.ReadLatestAsync(request.Token);
                release = latest is null ? null : AppRelease.Read(latest);
            }
            catch (System.Text.Json.JsonException error)
            {
                throw new UpdateException(UpdateTrouble.Server, error);
            }
            if (_checking != request) return;

            _checkedAt = _clock.GetUtcNow();
            Offer(release);
            await SaveAsync(LatestKey, latest ?? "");
            await SaveAsync(CheckedKey, _checkedAt.Value.ToString("O", CultureInfo.InvariantCulture));
        }
        catch (Exception error) when (error is UpdateException or OperationCanceledException)
        {
            if (quiet || _checking != request) return;
            Stage = before;
            Trouble = error is UpdateException known ? known.Trouble : UpdateTrouble.Offline; // cancelada pelo prazo
        }
        finally
        {
            if (_checking == request) _checking = null;
        }
    }

    private void StopChecking()
    {
        _checking?.Cancel();
        _checking = null;
    }

    // Só vale uma versão maior que a instalada: quem compilou a do dia não recebe a de ontem.
    private void Offer(AppRelease? release)
    {
        Release = release is not null && release.Version > _current ? release : null;
        Stage = Release is null ? _checkedAt is null ? UpdateStage.Unknown : UpdateStage.UpToDate
            : IsDownloaded() ? UpdateStage.Ready
            : UpdateStage.Available;
        OnPropertyChanged(nameof(Detail)); // a hora da consulta mudou, mesmo que o resto não
    }

    // O nome final só existe depois da conferência. O sistema pode ter apagado o arquivo para abrir espaço.
    private bool IsDownloaded() => File is { } file && new FileInfo(FilePath) is { Exists: true } saved && saved.Length == file.Size;

    private async Task DownloadAsync()
    {
        StopChecking(); // uma resposta no meio do download trocaria a versão debaixo dele
        var (release, file, path) = (Release!, File!, FilePath);
        using var request = _downloading = new CancellationTokenSource();
        (Received, Trouble, Stage) = (0, UpdateTrouble.None, UpdateStage.Downloading);
        try
        {
            await Task.Run(() => Remove(_installer.Folder)); // a de uma versão anterior, que ninguém instalou
            await using var download = await UpdateDownload.StartAsync(_feed, release, file, path, _clock, request.Token);
            bool more;
            do
            {
                more = await download.ContinueAsync(request.Token);
                Received = download.Received;
            }
            while (more);
            await download.FinishAsync();
            Stage = UpdateStage.Ready;
        }
        catch (OperationCanceledException)
        {
            Stage = UpdateStage.Available;
        }
        catch (UpdateException error)
        {
            (Stage, Trouble) = (UpdateStage.Available, error.Trouble);
        }
        finally
        {
            _downloading = null;
        }
    }

    private async Task InstallAsync()
    {
        if (!IsDownloaded())
        {
            await DownloadAsync();
            return;
        }

        // A pessoa pode desistir na tela do sistema e voltar: o botão continua aqui.
        Trouble = await _installer.InstallAsync(FilePath) ? UpdateTrouble.None : UpdateTrouble.NotOpened;
    }

    private async Task OpenPageAsync()
    {
        if (Release is { } release && !await _links.OpenAsync(release.Page.AbsoluteUri)) Trouble = UpdateTrouble.NoBrowser;
    }

    private async Task SaveAsync(string key, string value)
    {
        try
        {
            await _preferences.SetAsync(key, value);
        }
        catch (Exception error)
        {
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Atualização, {key}: {error.Message}");
        }
    }

    private static void Remove(string folder)
    {
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Atualização, sobra: {error.Message}");
        }
    }

    private DateTimeOffset Local(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, _clock.LocalTimeZone);

    private string Day(DateTimeOffset at) => (_clock.GetLocalNow().Date - Local(at).Date).Days switch
    {
        0 => "hoje",
        1 => "ontem",
        _ => "em " + Local(at).ToString("d 'de' MMMM", Brazil),
    };

    private static string Megabytes(long bytes) => (bytes / 1e6).ToString(bytes < 10e6 ? "0.#" : "0", Brazil);
}
