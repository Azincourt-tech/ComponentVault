using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.ViewModels;
using ComponentVault.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.ViewModels;

public class SidePanelViewModelTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero));
    private readonly FakeNavigation _navigation = new();
    private readonly ComponentMetadataService _metadata;
    private readonly ComponentShelf _shelf;
    private readonly InMemoryPreferenceStore _preferences = new();
    private readonly SidePanelViewModel _vm;

    public SidePanelViewModelTests()
    {
        _metadata = new ComponentMetadataService(_time);
        _shelf = new ComponentShelf(new InMemoryShelfStore(), _time);
        _vm = new SidePanelViewModel(_metadata, _navigation, _shelf, _preferences);
    }

    [Fact]
    public void Cada_componente_aparece_uma_vez_na_categoria_dele()
    {
        Assert.Equal(_metadata.GetAll().Select(i => i.Id).Order(), _vm.Groups.SelectMany(g => g.Items).Select(i => i.Id).Order());
        Assert.Equal(_metadata.GetAll().Count.ToString(), _vm.TotalCount);
        Assert.All(_vm.Groups, g => Assert.NotEqual("Cube20", g.Icon)); // categoria nova pede um ícone
        Assert.All(_vm.Groups, g => Assert.Empty(g.VisibleItems)); // nasce fechado
    }

    [Fact]
    public async Task O_painel_nasce_so_com_icones_e_lembra_quem_o_expandiu()
    {
        await _vm.InitializeAsync();
        Assert.False(_vm.IsWide);

        await _vm.ToggleWidthCommand.ExecuteAsync(null);
        Assert.True(_vm.IsWide);
        var next = new SidePanelViewModel(_metadata, _navigation, _shelf, _preferences);
        await next.InitializeAsync();
        Assert.True(next.IsWide);

        await next.ToggleWidthCommand.ExecuteAsync(null);
        await _vm.InitializeAsync();
        Assert.False(_vm.IsWide);
    }

    [Fact]
    public void Abrir_um_componente_marca_so_ele_e_abre_a_categoria()
    {
        _vm.MoveTo(PanelPlace.Component, "button");

        Assert.Equal(["button"], _vm.Groups.SelectMany(g => g.Items).Where(i => i.IsSelected).Select(i => i.Id));
        var group = Assert.Single(_vm.Groups, g => g.HoldsSelected);
        Assert.Equal(ComponentCategory.Actions, group.Category);
        Assert.True(group.IsExpanded);
        Assert.False(_vm.IsHome || _vm.IsCatalog || _vm.IsFavorites || _vm.IsAbout);
    }

    [Fact]
    public void Sair_do_componente_desmarca_e_deixa_a_categoria_aberta()
    {
        _vm.MoveTo(PanelPlace.Component, "button");
        _vm.MoveTo(PanelPlace.Home);

        Assert.True(_vm.IsHome);
        Assert.DoesNotContain(_vm.Groups.SelectMany(g => g.Items), i => i.IsSelected);
        Assert.DoesNotContain(_vm.Groups, g => g.HoldsSelected);
        Assert.True(_vm.Groups.Single(g => g.Category == ComponentCategory.Actions).IsExpanded);
    }

    [Fact]
    public async Task A_busca_troca_a_lista_e_o_Enter_abre_o_primeiro()
    {
        _vm.MoveTo(PanelPlace.Component, "switch");
        _vm.SearchText = "switch";

        Assert.True(_vm.IsSearching);
        Assert.False(_vm.IsBrowsing);
        Assert.Contains(_vm.Results, i => i is { Id: "switch", IsSelected: true });

        await _vm.OpenFirstResultCommand.ExecuteAsync(null);
        var (route, parameters) = Assert.Single(_navigation.Calls);
        Assert.Equal(Routes.ComponentDetail, route);
        Assert.Equal(_vm.Results[0].Id, parameters![Routes.Params.ComponentId]);
    }

    [Theory]
    [InlineData("tabs", "tabs")]
    [InlineData("but", "button")]
    [InlineData("grafico", "chart")] // só na descrição: nenhum nome tem o texto
    [InlineData("codigo", "otp")]
    public void Quem_tem_o_texto_no_nome_vem_primeiro(string text, string id)
    {
        _vm.SearchText = text;
        Assert.Equal(id, _vm.Results[0].Id);
    }

    [Fact]
    public async Task Busca_sem_achado_avisa_e_o_Enter_nao_faz_nada()
    {
        _vm.SearchText = "xyzzy";
        Assert.True(_vm.HasNoResults);
        await _vm.OpenFirstResultCommand.ExecuteAsync(null);
        Assert.Empty(_navigation.Calls);

        _vm.ClearSearchCommand.Execute(null);
        Assert.False(_vm.HasNoResults);
        Assert.True(_vm.IsBrowsing);
    }

    [Fact]
    public async Task Os_favoritos_mostram_quantos_sao()
    {
        Assert.Empty(_vm.FavoriteCount);
        await _shelf.SetFavoriteAsync("button", true);
        await _shelf.SetFavoriteAsync("switch", true);
        Assert.Equal("2", _vm.FavoriteCount);
    }

    [Fact]
    public async Task Cada_categoria_abre_o_catalogo_filtrado_por_ela()
    {
        var catalog = new CatalogViewModel(_metadata, _navigation, _shelf) { SearchText = "nada disso" };
        foreach (var group in _vm.Groups)
        {
            _navigation.Calls.Clear();
            await _vm.OpenGroupCommand.ExecuteAsync(group);
            var (route, parameters) = Assert.Single(_navigation.Calls);
            Assert.Equal(Routes.CatalogRoot, route);

            catalog.OnNavigatedTo(parameters!);
            Assert.Equal(group.Category, catalog.SelectedCategory);
            Assert.Equal(group.Items.Count, catalog.Results.Count);
        }

        await _vm.OpenCatalogCommand.ExecuteAsync(null);
        catalog.OnNavigatedTo(_navigation.Calls[^1].Parameters!);
        Assert.Equal(_vm.TotalCount, catalog.Results.Count.ToString());
    }
}
