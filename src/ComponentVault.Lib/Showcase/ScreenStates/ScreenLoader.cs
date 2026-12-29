using System.Net;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.screenloader
/// <summary>O que a tela mostra. Só um vale por vez: não existe "carregando com erro".</summary>
public enum ScreenState
{
    /// <summary>A busca acabou de começar: o lugar está reservado, mas nada aparece ainda.</summary>
    Waiting,
    Loading,
    Ready,
    Empty,
    /// <summary>Há itens, mas nenhum passa no filtro. A saída é tirar o filtro, e não criar o primeiro.</summary>
    NoMatch,
    Failed,
    Offline,
    /// <summary>A pessoa cancelou.</summary>
    Stopped,
}

/// <param name="Quiet">Até aqui, nada aparece: resposta rápida não merece um esqueleto que pisca.</param>
/// <param name="AtLeast">Se o esqueleto apareceu, fica pelo menos isto na tela.</param>
/// <param name="Slow">Passou disto, a tela avisa que está demorando e oferece cancelar.</param>
public sealed record LoadTimes(TimeSpan Quiet, TimeSpan AtLeast, TimeSpan Slow)
{
    public static LoadTimes Default { get; } = new(TimeSpan.FromSeconds(0.3), TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(4));

    /// <summary>Sem regra nenhuma: o esqueleto aparece e some junto com a busca.</summary>
    public static LoadTimes None { get; } = new(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromHours(1));
}

/// <summary>
/// Busca os dados e diz em que estado a tela está. Com conteúdo na tela, atualizar não o tira de lá, nem
/// quando falha. Uma busca nova cancela a anterior, e a resposta atrasada é ignorada.
/// </summary>
public partial class ScreenLoader<T>(Func<CancellationToken, Task<IReadOnlyList<T>>> fetch, TimeProvider clock, LoadTimes? times = null) : ObservableObject
{
    private readonly LoadTimes _times = times ?? LoadTimes.Default;
    private CancellationTokenSource? _running;

    [ObservableProperty]
    public partial ScreenState State { get; private set; } = ScreenState.Waiting;

    [ObservableProperty]
    public partial IReadOnlyList<T> Items { get; private set; } = [];

    /// <summary>Buscando de novo com o conteúdo à vista.</summary>
    [ObservableProperty]
    public partial bool IsRefreshing { get; private set; }

    /// <summary>A última atualização falhou: o conteúdo na tela é o de <see cref="UpdatedAt"/>.</summary>
    [ObservableProperty]
    public partial bool RefreshFailed { get; private set; }

    [ObservableProperty]
    public partial bool IsSlow { get; private set; }

    [ObservableProperty]
    public partial DateTimeOffset? UpdatedAt { get; private set; }

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task LoadAsync()
    {
        // A nova assume antes de a antiga ser cancelada: a antiga responde na hora e precisa ver que já não vale.
        var before = _running;
        var request = _running = new CancellationTokenSource();
        before?.Cancel();
        var token = request.Token;

        var keeps = State == ScreenState.Ready;
        (IsRefreshing, RefreshFailed, IsSlow) = (keeps, false, false);
        // Quem tocou em "Tentar de novo" precisa ver que algo aconteceu: aí o esqueleto vem na hora.
        if (!keeps && State != ScreenState.Waiting) State = ScreenState.Loading;
        long? shownAt = State == ScreenState.Loading ? clock.GetTimestamp() : null;

        ScreenState result;
        IReadOnlyList<T> items = [];
        try
        {
            var answer = fetch(token);
            if (!await EndsWithinAsync(answer, _times.Quiet, token))
            {
                if (!keeps)
                {
                    State = ScreenState.Loading;
                    shownAt ??= clock.GetTimestamp();
                }

                if (!await EndsWithinAsync(answer, _times.Slow - _times.Quiet, token)) IsSlow = true;
            }

            items = await answer;
            result = items.Count > 0 ? ScreenState.Ready : ScreenState.Empty;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            result = ScreenState.Stopped;
        }
        catch (Exception error) when (NeverArrived(error))
        {
            result = ScreenState.Offline;
        }
        catch (Exception)
        {
            result = ScreenState.Failed;
        }

        if (_running == request && result != ScreenState.Stopped && shownAt is { } shown
            && _times.AtLeast - clock.GetElapsedTime(shown) is { Ticks: > 0 } rest)
        {
            await Task.Delay(rest, clock);
        }

        if (_running != request) return; // outra busca começou, e esta resposta já não vale
        _running = null;

        if (result is ScreenState.Ready or ScreenState.Empty) (Items, UpdatedAt) = (items, clock.GetLocalNow());
        if (!keeps || result is ScreenState.Empty) State = result;
        RefreshFailed = keeps && result is ScreenState.Failed or ScreenState.Offline;
        (IsRefreshing, IsSlow) = (false, false);
    }

    [RelayCommand]
    public void Stop() => _running?.Cancel();

    /// <summary>Volta ao começo, como se a tela tivesse acabado de abrir.</summary>
    public void Reset()
    {
        var before = _running;
        _running = null;
        before?.Cancel();
        (IsRefreshing, RefreshFailed, IsSlow, UpdatedAt) = (false, false, false, null);
        State = ScreenState.Waiting;
        Items = [];
    }

    // Sem código de resposta, o pedido nem chegou ao servidor. No Android, a falta de rede vem como WebException.
    private static bool NeverArrived(Exception error) => error is HttpRequestException { StatusCode: null } or WebException { Response: null };

    private async Task<bool> EndsWithinAsync(Task answer, TimeSpan time, CancellationToken token)
    {
        try
        {
            await answer.WaitAsync(time, clock, token);
            return true;
        }
        catch (TimeoutException) when (!answer.IsCompleted)
        {
            return false;
        }
    }
}
// /snippet:control.screenloader
