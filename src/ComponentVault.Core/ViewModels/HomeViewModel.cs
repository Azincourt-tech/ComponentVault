using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Presentation;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;

namespace ComponentVault.Core.ViewModels;

public sealed partial class HomeViewModel : BaseViewModel
{
    public const int RecentCount = 5;

    /// <summary>Quantos cabem nas faixas de vistos e de favoritos.</summary>
    public const int ShelfCount = 10;

    private readonly IComponentMetadataService _metadata;
    private readonly INavigationService _navigation;
    private readonly IComponentShelf _shelf;
    private bool _isOnScreen = true;
    private bool _shelfChanged;

    /// <summary>Últimos componentes abertos, o mais recente primeiro.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSeen))]
    private IReadOnlyList<ShelfTileModel> _seen = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFavorites))]
    private IReadOnlyList<ShelfTileModel> _favorites = [];

    public HomeViewModel(IComponentMetadataService metadata, INavigationService navigation, IComponentShelf shelf)
    {
        _metadata = metadata;
        _navigation = navigation;
        _shelf = shelf;
        Title = "Component Gallery";

        var all = metadata.GetAll();
        Recent = metadata.GetRecent(RecentCount).Select(i => new ComponentCardModel(i, metadata.IsNew(i))).ToArray();

        var variants = all.SelectMany(i => i.Variants).ToArray();
        var libraries = variants.Where(v => v.PackageId is not null).Select(v => v.PackageId).Distinct().Count();
        Stats =
        [
            new StatModel(all.Count, Labels.Plural(all.Count, "componente", "componentes")),
            new StatModel(variants.Length, Labels.Plural(variants.Length, "variante", "variantes")),
            new StatModel(libraries, Labels.Plural(libraries, "biblioteca", "bibliotecas")),
        ];

        // A Home é a raiz do app e vive tanto quanto a estante.
        shelf.Changed += (_, _) =>
        {
            _shelfChanged = true;
            if (_isOnScreen) FillShelf();
        };
        FillShelf();
    }

    public bool HasSeen => Seen.Count > 0;

    public bool HasFavorites => Favorites.Count > 0;

    public IReadOnlyList<ComponentCardModel> Recent { get; }

    public IReadOnlyList<StatModel> Stats { get; }

    /// <summary>Os níveis da vitrine, explicados na Home para quem chega pela primeira vez.</summary>
    public IReadOnlyList<TierModel> Tiers { get; } =
    [
        new(VariantTier.Base, ComponentOrigin.Native, Labels.Tier(VariantTier.Base), "O controle como o MAUI entrega, sem estilo."),
        new(VariantTier.Styled, ComponentOrigin.Native, Labels.Tier(VariantTier.Styled), "O mesmo controle com os tokens do design system."),
        new(VariantTier.Custom, ComponentOrigin.Custom, Labels.Tier(VariantTier.Custom), "Desenhado do zero com Graphics ou SkiaSharp."),
        new(VariantTier.Library, ComponentOrigin.FreeLibrary, Labels.Tier(VariantTier.Library), "Construído com UraniumUI, Toolkit, LiveCharts e outras."),
    ];

    /// <summary>
    /// A página apareceu e a volta terminou. Só agora as faixas mudam de ordem: a animação de volta pousa na peça
    /// tocada, que não pode sair do lugar antes.
    /// </summary>
    public void Appeared()
    {
        _isOnScreen = true;
        if (_shelfChanged) FillShelf();
    }

    [RelayCommand]
    private Task OpenComponentAsync(ComponentCardModel? card) => card is null ? Task.CompletedTask : OpenAsync(card.Id, null);

    [RelayCommand]
    private Task OpenTileAsync(ShelfTileModel? tile) => tile is null ? Task.CompletedTask : OpenAsync(tile.Id, tile.VariantId);

    private Task OpenAsync(string id, string? variantId)
    {
        _isOnScreen = false; // abrir já conta como visto, e a faixa se reordenaria no meio da transição
        var parameters = new Dictionary<string, object> { [Routes.Params.ComponentId] = id };
        if (variantId is not null) parameters[Routes.Params.VariantId] = variantId;
        return _navigation.GoToAsync(Routes.ComponentDetail, parameters);
    }

    [RelayCommand]
    private Task OpenCatalogAsync()
    {
        _isOnScreen = false;
        return _navigation.GoToAsync(Routes.Catalog);
    }

    [RelayCommand]
    private Task OpenFavoritesAsync()
    {
        _isOnScreen = false;
        return _navigation.GoToAsync(Routes.Catalog, new Dictionary<string, object> { [Routes.Params.Filter] = Routes.Params.Favorites });
    }

    [RelayCommand]
    private Task ClearSeenAsync() => _shelf.ClearSeenAsync();

    // Um componente salvo que saiu do catálogo não aparece, e um nível que deixou de existir abre no primeiro.
    private void FillShelf()
    {
        _shelfChanged = false;
        Seen = Keep(Seen, from seen in _shelf.Seen
                          let item = _metadata.GetById(seen.Id)
                          where item is not null
                          let variant = item.Variants.FirstOrDefault(v => v.Id == seen.VariantId) ?? item.Variants[0]
                          select new ShelfTileModel(item.Id, item.Name, item.Icon, variant.Id, variant.Tier, variant.Title));
        Favorites = Keep(Favorites, from id in _shelf.Favorites
                                    let item = _metadata.GetById(id)
                                    where item is not null
                                    select new ShelfTileModel(item.Id, item.Name, item.Icon, null, null, Labels.Category(item.Category)));
    }

    // Nada mudou: a lista continua a mesma, e a tela não remonta as peças.
    private static IReadOnlyList<ShelfTileModel> Keep(IReadOnlyList<ShelfTileModel> current, IEnumerable<ShelfTileModel> fresh)
    {
        var next = fresh.Take(ShelfCount).ToArray();
        return next.SequenceEqual(current) ? current : next;
    }
}

/// <summary>Peça das faixas da Home. Nos vistos, traz o nível em que o componente ficou aberto.</summary>
public sealed record ShelfTileModel(string Id, string Name, string? Icon, string? VariantId, VariantTier? Tier, string Caption)
{
    public bool HasTier => Tier is not null;
}

public sealed record StatModel(int Value, string Label);

public sealed record TierModel(VariantTier Tier, ComponentOrigin Origin, string Title, string Description);
