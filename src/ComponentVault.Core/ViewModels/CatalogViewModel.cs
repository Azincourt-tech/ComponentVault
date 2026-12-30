using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Presentation;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;

namespace ComponentVault.Core.ViewModels;

public sealed partial class CatalogViewModel : BaseViewModel, INavigationAware
{
    private readonly IComponentMetadataService _metadata;
    private readonly INavigationService _navigation;
    private readonly IComponentShelf _shelf;
    private bool _favoritesChanged;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(ResultSummary), nameof(EmptyTitle), nameof(EmptyText))]
    private IReadOnlyList<ComponentCardModel> _results = [];

    /// <summary>Resultados agrupados por categoria, na ordem do enum (para a CollectionView agrupada).</summary>
    [ObservableProperty]
    private IReadOnlyList<ComponentGroup> _groups = [];

    public CatalogViewModel(IComponentMetadataService metadata, INavigationService navigation, IComponentShelf shelf)
    {
        _metadata = metadata;
        _navigation = navigation;
        _shelf = shelf;
        Title = "Catálogo";

        Filters =
        [
            new CatalogFilterOption(null, "Todos") { IsSelected = true },
            new CatalogFilterOption(null, "Favoritos", isFavorites: true),
            .. Enum.GetValues<ComponentCategory>()
                .Where(c => metadata.GetAll().Any(i => i.Category == c))
                .Select(c => new CatalogFilterOption(c, Labels.Category(c))),
        ];

        // A estante e esta ViewModel vivem o app inteiro: não há de quem se desligar.
        shelf.Changed += (_, id) => OnShelfChanged(id);
        ApplyFilter();
    }

    /// <summary>
    /// Todos, favoritos e as categorias que têm componente. Não filtra por nível: todo componente tem o Custom e quase
    /// todos têm o Base, então a lista quase não mudava.
    /// </summary>
    public IReadOnlyList<CatalogFilterOption> Filters { get; }

    public ComponentCategory? SelectedCategory => Filters.First(f => f.IsSelected).Category;

    /// <summary>A lista mostra só os favoritos.</summary>
    public bool ShowsFavorites => Filters.First(f => f.IsSelected).IsFavorites;

    public bool IsEmpty => Results.Count == 0;

    /// <summary>Sem nenhum favorito ainda, a lista vazia ensina a marcar, em vez de dizer que nada foi achado.</summary>
    private bool HasNoFavoritesYet => ShowsFavorites && _shelf.Favorites.Count == 0;

    public string EmptyTitle => HasNoFavoritesYet ? "Nenhum favorito ainda" : "Nada encontrado";

    public string EmptyText => HasNoFavoritesYet
        ? "Marque a estrela de um componente para guardá-lo aqui."
        : ShowsFavorites ? "Nenhum favorito corresponde à busca." : "Nenhum componente corresponde à busca e ao filtro.";

    public string ResultSummary => (IsEmpty, ShowsFavorites) switch
    {
        (true, true) => "Nenhum favorito",
        (true, false) => "Nenhum componente encontrado",
        (_, true) => Labels.Count(Results.Count, "favorito", "favoritos"),
        _ => Labels.Count(Results.Count, "componente", "componentes"),
    };

    // Filtra a cada tecla, sem botão de confirmar (RF04). O catálogo é pequeno e em memória.
    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    private void SelectFilter(CatalogFilterOption? option)
    {
        if (option is null || option.IsSelected) return;

        foreach (var filter in Filters) filter.IsSelected = ReferenceEquals(filter, option);
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(ShowsFavorites));
        ApplyFilter();
    }

    // Sem isto, a estrela ficaria desabilitada enquanto grava: perderia um segundo toque, e o foco pularia para a busca.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleFavoriteAsync(ComponentCardModel? card) =>
        card is null ? Task.CompletedTask : _shelf.SetFavoriteAsync(card.Id, !card.IsFavorite);

    /// <summary>
    /// A página apareceu de novo. No filtro de favoritos, quem perdeu a estrela só sai da lista agora: sumir na hora
    /// do toque não deixaria desfazer um toque errado.
    /// </summary>
    public void Refresh()
    {
        if (_favoritesChanged && ShowsFavorites) ApplyFilter();
    }

    public void OnNavigatedTo(IReadOnlyDictionary<string, object> parameters)
    {
        if (!parameters.TryGetValue(Routes.Params.Filter, out var value) || value?.ToString() is not { } name) return;
        var filter = name switch
        {
            Routes.Params.All => Filters[0],
            Routes.Params.Favorites => Filters.First(f => f.IsFavorites),
            _ => Filters.FirstOrDefault(f => f.Category?.ToString() == name),
        };
        if (filter is null) return;
        SearchText = string.Empty;
        SelectFilter(filter);
    }

    private void OnShelfChanged(string? id)
    {
        foreach (var card in Results)
            if (id is null || card.Id == id) card.IsFavorite = _shelf.IsFavorite(card.Id);
        _favoritesChanged = true;
        if (id is null) Refresh(); // a leitura inicial chegou: ninguém tocou em nada
    }

    [RelayCommand]
    private void ClearSearch()
    {
        SearchText = string.Empty;
        SelectFilter(Filters[0]);
    }

    [RelayCommand]
    private Task OpenComponentAsync(ComponentCardModel? card) =>
        card is null
            ? Task.CompletedTask
            : _navigation.GoToAsync(Routes.ComponentDetail, new Dictionary<string, object> { [Routes.Params.ComponentId] = card.Id });

    private void ApplyFilter()
    {
        _favoritesChanged = false;
        Results = _metadata.Search(SearchText)
            .Where(i => (SelectedCategory is not { } category || i.Category == category) && (!ShowsFavorites || _shelf.IsFavorite(i.Id)))
            .Select(i => new ComponentCardModel(i, _metadata.IsNew(i)) { IsFavorite = _shelf.IsFavorite(i.Id), MatchedProperty = _metadata.MatchedProperty(i, SearchText)?.Name })
            .ToArray();

        Groups = Results
            .GroupBy(r => r.Item.Category)
            .OrderBy(g => g.Key)
            .Select(g => new ComponentGroup(Labels.Category(g.Key), g.ToArray()))
            .ToArray();
    }
}

/// <summary>Grupo da lista do catálogo. É uma lista (exigência da CollectionView agrupada) com um título.</summary>
public sealed class ComponentGroup(string title, IReadOnlyList<ComponentCardModel> items) : List<ComponentCardModel>(items)
{
    public string Title { get; } = title;

    public string CountText => Labels.Count(Count, "componente", "componentes");

    /// <summary>O título para o leitor de tela: sozinho, "4" não diz de quê.</summary>
    public string SpokenTitle => $"{Title}, {CountText}";
}

public sealed partial class CatalogFilterOption(ComponentCategory? category, string label, bool isFavorites = false) : ObservableObject
{
    public bool IsFavorites { get; } = isFavorites;

    public ComponentCategory? Category { get; } = category;

    public string Label { get; } = label;

    [ObservableProperty]
    private bool _isSelected;
}
