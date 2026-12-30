using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Presentation;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Preferences;
using ComponentVault.Core.Services.Shelf;

namespace ComponentVault.Core.ViewModels;

/// <summary>Onde a pessoa está, para o painel lateral marcar.</summary>
public enum PanelPlace
{
    None,
    Home,
    Catalog,
    Favorites,
    Component,
    About,
}

/// <summary>
/// O painel lateral da janela: busca, seções e todos os componentes, um clique de distância um do outro. Vive o app
/// inteiro, e por isso as categorias abertas e a busca continuam como estavam quando a página troca. Os comandos de abrir
/// aceitam um clique em cima do outro: quem guarda só o último é o serviço de navegação.
/// </summary>
public sealed partial class SidePanelViewModel : ObservableObject
{
    private const string WideKey = "panel.wide";

    private readonly IComponentMetadataService _metadata;
    private readonly INavigationService _navigation;
    private readonly IComponentShelf _shelf;
    private readonly IPreferenceStore _preferences;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSearching), nameof(IsBrowsing), nameof(HasNoResults))]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoResults))]
    private IReadOnlyList<PanelItem> _results = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome), nameof(IsCatalog), nameof(IsFavorites), nameof(IsAbout))]
    private PanelPlace _place;

    [ObservableProperty]
    private string _favoriteCount = string.Empty;

    /// <summary>A pessoa expandiu o painel. Ele nasce só com os ícones, e a escolha dela fica guardada.</summary>
    [ObservableProperty]
    private bool _isWide;

    public SidePanelViewModel(IComponentMetadataService metadata, INavigationService navigation, IComponentShelf shelf, IPreferenceStore preferences)
    {
        (_metadata, _navigation, _shelf, _preferences) = (metadata, navigation, shelf, preferences);
        Groups =
        [
            .. metadata.GetAll().GroupBy(i => i.Category).OrderBy(g => g.Key)
                .Select(g => new PanelGroup(g.Key, [.. g.Select(i => new PanelItem(i.Id, i.Name))])),
        ];
        TotalCount = Groups.Sum(g => g.Items.Count).ToString();

        // O painel e a estante vivem o app inteiro: não há de quem se desligar.
        shelf.Changed += (_, _) => CountFavorites();
        CountFavorites();
    }

    public IReadOnlyList<PanelGroup> Groups { get; }

    public string TotalCount { get; }

    public bool IsSearching => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>Sem busca, o painel mostra as categorias.</summary>
    public bool IsBrowsing => !IsSearching;

    public bool HasNoResults => IsSearching && Results.Count == 0;

    public bool IsHome => Place == PanelPlace.Home;

    public bool IsCatalog => Place == PanelPlace.Catalog;

    public bool IsFavorites => Place == PanelPlace.Favorites;

    public bool IsAbout => Place == PanelPlace.About;

    /// <summary>Lê se a pessoa deixou o painel expandido.</summary>
    public async Task InitializeAsync() => IsWide = await _preferences.GetAsync(WideKey) == "true";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ToggleWidthAsync()
    {
        IsWide = !IsWide;
        return _preferences.SetAsync(WideKey, IsWide ? "true" : "false");
    }

    /// <summary>
    /// A página mudou. A categoria do componente aberto se abre; as que a pessoa abriu continuam abertas, para a lista
    /// não se mexer embaixo do mouse.
    /// </summary>
    public void MoveTo(PanelPlace place, string? componentId = null)
    {
        Place = place;
        foreach (var group in Groups)
        {
            foreach (var item in group.Items) item.IsSelected = place == PanelPlace.Component && item.Id == componentId;
            group.HoldsSelected = group.Items.Any(i => i.IsSelected);
            if (group.HoldsSelected) group.IsExpanded = true;
        }
        foreach (var item in Results) item.IsSelected = place == PanelPlace.Component && item.Id == componentId;
    }

    // Os achados são itens próprios: o mesmo componente aparece aqui e na categoria dele. Quem tem o texto no nome vem
    // antes de quem só o tem numa tag ou propriedade, para o Enter abrir o que a pessoa escreveu.
    partial void OnSearchTextChanged(string value)
    {
        var open = Groups.SelectMany(g => g.Items).FirstOrDefault(i => i.IsSelected)?.Id;
        Results = IsSearching ? [.. _metadata.Search(value).OrderBy(i => Rank(i.Name, value.Trim())).Select(i => new PanelItem(i.Id, i.Name) { IsSelected = i.Id == open })] : [];
    }

    private static int Rank(string name, string text) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(name, text, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) switch
        {
            0 => 0,
            > 0 => 1,
            _ => 2,
        };

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenHomeAsync() => _navigation.GoToAsync(Routes.Home);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenCatalogAsync() => OpenCatalogWith(Routes.Params.All);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenFavoritesAsync() => OpenCatalogWith(Routes.Params.Favorites);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenAboutAsync() => _navigation.GoToAsync(Routes.AboutRoot);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenComponentAsync(PanelItem? item) => item is null
        ? Task.CompletedTask
        : _navigation.GoToAsync(Routes.ComponentDetail, new Dictionary<string, object> { [Routes.Params.ComponentId] = item.Id });

    /// <summary>Enter na busca: abre o primeiro achado.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenFirstResultAsync() => OpenComponentAsync(Results.Count > 0 ? Results[0] : null);

    [RelayCommand]
    private static void ToggleGroup(PanelGroup? group)
    {
        if (group is not null) group.IsExpanded = !group.IsExpanded;
    }

    /// <summary>A categoria inteira, no Catálogo.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenGroupAsync(PanelGroup? group) => group is null ? Task.CompletedTask : OpenCatalogWith(group.Category.ToString());

    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

    /// <summary>Sem lugar para a busca do painel, vale a do Catálogo.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SearchCatalogAsync() =>
        _navigation.GoToAsync(Routes.CatalogRoot, new Dictionary<string, object> { [Routes.Params.Filter] = Routes.Params.All, [Routes.Params.Search] = "true" });

    private Task OpenCatalogWith(string filter) =>
        _navigation.GoToAsync(Routes.CatalogRoot, new Dictionary<string, object> { [Routes.Params.Filter] = filter });

    private void CountFavorites() => FavoriteCount = _shelf.Favorites.Count is > 0 and var count ? count.ToString() : string.Empty;
}

/// <summary>Uma categoria do painel, que se abre e mostra os componentes dela.</summary>
public sealed partial class PanelGroup(ComponentCategory category, IReadOnlyList<PanelItem> items) : ObservableObject
{
    public ComponentCategory Category { get; } = category;

    public string Title { get; } = Labels.Category(category);

    /// <summary>Nome do ícone Fluent.</summary>
    public string Icon { get; } = category switch
    {
        ComponentCategory.Actions => "CursorClick20",
        ComponentCategory.Inputs => "Textbox20",
        ComponentCategory.Selection => "CheckboxChecked20",
        ComponentCategory.Feedback => "Alert20",
        ComponentCategory.Display => "Image20",
        ComponentCategory.Containers => "Layer20",
        ComponentCategory.Navigation => "CompassNorthwest20",
        ComponentCategory.Data => "DataBarVertical20",
        _ => "Cube20",
    };

    public IReadOnlyList<PanelItem> Items { get; } = items;

    public string Count { get; } = items.Count.ToString();

    /// <summary>Só os itens à vista: montar os 56 de uma vez atrasava a abertura.</summary>
    public IReadOnlyList<PanelItem> VisibleItems => IsExpanded ? Items : [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleItems))]
    private bool _isExpanded;

    /// <summary>O componente aberto é desta categoria: no painel só de ícones, quem fica marcada é ela.</summary>
    [ObservableProperty]
    private bool _holdsSelected;
}

public sealed partial class PanelItem(string id, string name) : ObservableObject
{
    public string Id { get; } = id;

    public string Name { get; } = name;

    [ObservableProperty]
    private bool _isSelected;
}
