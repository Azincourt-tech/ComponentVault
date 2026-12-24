using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.pagedlist
/// <summary>O que aparece no fim da lista.</summary>
public enum PageState
{
    More,
    Loading,
    Failed,
    End,
}

/// <summary>
/// Lista que cresce por páginas. O estado é só do rodapé: se a página 3 falhar, as duas primeiras continuam
/// na tela, e "Tentar de novo" pede a 3, e não tudo outra vez.
/// </summary>
public partial class PagedList<T>(Func<int, CancellationToken, Task<IReadOnlyList<T>>> fetch, int pageSize) : ObservableObject
{
    private int _next;

    public ObservableCollection<T> Items { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Summary))]
    public partial PageState State { get; private set; } = PageState.More;

    public string Summary => $"É tudo: {Items.Count} itens.";

    // Sem execução dupla: rolar rápido no fim da lista não pede a mesma página duas vezes.
    [RelayCommand]
    public async Task LoadMoreAsync(CancellationToken token)
    {
        if (State == PageState.End) return;
        State = PageState.Loading;
        try
        {
            var page = await fetch(_next, token);
            _next++;
            foreach (var item in page) Items.Add(item);
            State = page.Count < pageSize ? PageState.End : PageState.More;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { State = PageState.More; }
        catch (Exception) { State = PageState.Failed; }
    }

    public void Reset()
    {
        LoadMoreCommand.Cancel();
        (_next, State) = (0, PageState.More);
        Items.Clear();
    }
}
// /snippet:control.pagedlist
