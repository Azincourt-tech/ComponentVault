using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Highlighting;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Snippets;
using ComponentVault.Core.Services.Storage;
using ComponentVault.Core.ViewModels;
using ComponentVault.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

/// <summary>Favoritos e últimos vistos: o que fica guardado e o que cada tela mostra.</summary>
public class ShelfTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 28, 12, 0, 0, TimeSpan.Zero));
    private readonly InMemoryShelfStore _store = new();
    private readonly FakeNavigation _navigation = new();
    private readonly ComponentShelf _shelf;
    private readonly ComponentMetadataService _metadata;

    public ShelfTests()
    {
        _shelf = new ComponentShelf(_store, _time);
        _metadata = new ComponentMetadataService(_time);
    }

    private async Task See(string id, string? variant = null)
    {
        _time.Advance(TimeSpan.FromMinutes(1));
        await _shelf.MarkSeenAsync(id, variant ?? _metadata.GetById(id)!.Variants[0].Id);
    }

    private async Task Star(string id, bool favorite = true)
    {
        _time.Advance(TimeSpan.FromMinutes(1));
        await _shelf.SetFavoriteAsync(id, favorite);
    }

    // ---- A estante ----

    [Fact]
    public async Task O_ultimo_marcado_e_o_ultimo_visto_vem_primeiro()
    {
        await Star("button");
        await Star("card");
        await See("switch");
        await See("entry");
        await See("switch", "switch.custom"); // de novo, em outro nível: sobe, sem repetir

        Assert.Equal(["card", "button"], _shelf.Favorites);
        Assert.Equal([("switch", "switch.custom"), ("entry", "entry.base")], _shelf.Seen.Select(s => (s.Id, s.VariantId)));
    }

    [Fact]
    public async Task Ver_nao_mexe_no_favorito_e_limpar_o_historico_tambem_nao()
    {
        await Star("button");
        await See("button");
        await See("card");
        await _shelf.ClearSeenAsync();

        Assert.Empty(_shelf.Seen);
        Assert.Equal(["button"], _shelf.Favorites);
        Assert.Equal(["button"], _store.Rows.Keys); // o card não deixa rastro
    }

    [Fact]
    public async Task O_historico_tem_limite_e_o_favorito_antigo_sobrevive_a_ele()
    {
        await Star("velho");
        for (var i = 0; i <= ComponentShelf.MaxSeen; i++)
        {
            _time.Advance(TimeSpan.FromMinutes(1));
            await _shelf.MarkSeenAsync(i == 0 ? "velho" : $"c{i}", "v");
        }

        Assert.Equal(ComponentShelf.MaxSeen, _shelf.Seen.Count);
        Assert.DoesNotContain(_shelf.Seen, s => s.Id == "velho");
        Assert.True(_shelf.IsFavorite("velho"));
        Assert.Equal(ComponentShelf.MaxSeen + 1, _store.Rows.Count);
    }

    [Fact]
    public async Task O_que_se_faz_antes_da_leitura_terminar_vale_mais_que_o_salvo()
    {
        var store = new InMemoryShelfStore { Loading = new TaskCompletionSource() };
        var before = _time.GetUtcNow().AddDays(-1);
        store.Rows["button"] = new ShelfItem("button", FavoritedAt: before, SeenAt: before, VariantId: "button.base");
        store.Rows["card"] = new ShelfItem("card", FavoritedAt: before);
        var shelf = new ComponentShelf(store, _time);
        var loading = shelf.InitializeAsync();

        Task[] writes =
        [
            shelf.SetFavoriteAsync("button", true),
            shelf.SetFavoriteAsync("button", false), // a pessoa tirou a estrela antes de o disco responder
            shelf.SetFavoriteAsync("switch", true),
        ];
        Assert.True(shelf.IsFavorite("switch")); // na tela, já valeu
        store.Loading.SetResult();
        await loading;
        await Task.WhenAll(writes);

        Assert.Equal(["switch", "card"], shelf.Favorites);
        Assert.Equal("button.base", Assert.Single(shelf.Seen).VariantId);
        // No disco também: mexer na estrela não apaga quando o componente foi visto.
        Assert.Equal(new ShelfItem("button", null, before, "button.base"), store.Rows["button"]);
    }

    [Fact]
    public async Task Disco_com_defeito_nao_derruba_a_tela()
    {
        var shelf = new ComponentShelf(new InMemoryShelfStore { Fails = true }, _time);
        await shelf.InitializeAsync();
        await shelf.SetFavoriteAsync("button", true);
        await shelf.MarkSeenAsync("button", "button.base");
        Assert.True(shelf.IsFavorite("button"));
    }

    [Fact]
    public async Task So_avisa_quando_algo_muda()
    {
        await _shelf.InitializeAsync(); // a leitura avisa uma vez, e não é dela que se trata aqui
        var notices = new List<string?>();
        _shelf.Changed += (_, id) => notices.Add(id);
        await Star("button");
        await Star("button"); // já estava
        await Star("card", favorite: false); // nunca esteve
        await _shelf.ClearSeenAsync();
        Assert.Equal(["button", null], notices);
    }

    [Fact]
    public async Task Sobrevive_a_reabertura_com_sqlite_real()
    {
        using var temp = new TempDirectory();
        await using (var database = new AppDatabase(temp))
        {
            var shelf = new ComponentShelf(new SqliteShelfStore(database), _time);
            await shelf.InitializeAsync();
            // Sem esperar uma pela outra, como toques seguidos na estrela: vale o último.
            await Task.WhenAll(shelf.SetFavoriteAsync("button", true), shelf.SetFavoriteAsync("button", false), shelf.SetFavoriteAsync("button", true),
                shelf.SetFavoriteAsync("card", true), shelf.SetFavoriteAsync("card", false), shelf.MarkSeenAsync("switch", "switch.custom"));
        }

        await using var reopened = new AppDatabase(temp);
        var again = new ComponentShelf(new SqliteShelfStore(reopened), _time);
        await again.InitializeAsync();
        Assert.Equal(["button"], again.Favorites);
        Assert.Equal(new SeenComponent("switch", "switch.custom", _time.GetUtcNow()), Assert.Single(again.Seen));
    }

    // ---- As telas ----

    [Fact]
    public async Task Detalhe_marca_o_visto_com_o_nivel_e_alterna_a_estrela()
    {
        await Star("switch");
        var vm = new ComponentDetailViewModel(_metadata, new SnippetRepository([]), new ColorCodeHighlighter(), new FakeClipboard(), new FakeFileExport(), _time, _shelf);
        vm.OnNavigatedTo(new Dictionary<string, object> { [Routes.Params.ComponentId] = "switch" });
        Assert.True(vm.IsFavorite);
        Assert.Equal("switch.base", Assert.Single(_shelf.Seen).VariantId);

        vm.NextVariantCommand.Execute(null);
        Assert.Equal(vm.SelectedVariant!.Id, Assert.Single(_shelf.Seen).VariantId);

        await vm.ToggleFavoriteCommand.ExecuteAsync(null);
        Assert.False(vm.IsFavorite);
        Assert.Empty(_shelf.Favorites);
    }

    [Fact]
    public async Task Catalogo_filtra_favoritos_junto_com_a_busca()
    {
        await Star("button");
        await Star("switch");
        var vm = new CatalogViewModel(_metadata, _navigation, _shelf);
        Assert.Equal(2, vm.Results.Count(r => r.IsFavorite));

        vm.OnNavigatedTo(new Dictionary<string, object> { [Routes.Params.Filter] = Routes.Params.Favorites });
        Assert.True(vm.ShowsFavorites);
        Assert.Equal(["button", "switch"], vm.Results.Select(r => r.Id).Order());
        Assert.Equal("2 favoritos", vm.ResultSummary);

        vm.SearchText = "switch";
        Assert.Equal("switch", Assert.Single(vm.Results).Id);

        vm.OnNavigatedTo(new Dictionary<string, object>()); // a volta do Detalhe não mexe na busca
        Assert.Equal("switch", vm.SearchText);
    }

    [Fact]
    public async Task Estrela_tirada_no_filtro_de_favoritos_so_sai_da_lista_depois()
    {
        await Star("button");
        await Star("switch");
        var vm = new CatalogViewModel(_metadata, _navigation, _shelf);
        vm.SelectFilterCommand.Execute(vm.Filters.Single(f => f.IsFavorites));
        var card = vm.Results.Single(r => r.Id == "button");

        await vm.ToggleFavoriteCommand.ExecuteAsync(card);
        Assert.False(card.IsFavorite);
        Assert.Contains(card, vm.Results); // ainda dá para tocar de novo e desfazer

        vm.Refresh();
        Assert.Equal("switch", Assert.Single(vm.Results).Id);
    }

    [Fact]
    public void A_estrela_continua_ligada_enquanto_grava()
    {
        var store = new InMemoryShelfStore { Saving = new TaskCompletionSource() };
        var vm = new CatalogViewModel(_metadata, _navigation, new ComponentShelf(store, _time));
        var card = vm.Results[0];

        _ = vm.ToggleFavoriteCommand.ExecuteAsync(card);
        Assert.True(card.IsFavorite); // acende sem esperar o disco
        Assert.True(vm.ToggleFavoriteCommand.CanExecute(card));
        _ = vm.ToggleFavoriteCommand.ExecuteAsync(card);
        Assert.False(card.IsFavorite);
        store.Saving.SetResult();
    }

    [Fact]
    public void Sem_favoritos_a_lista_vazia_ensina_a_marcar()
    {
        var vm = new CatalogViewModel(_metadata, _navigation, _shelf);
        vm.SelectFilterCommand.Execute(vm.Filters.Single(f => f.IsFavorites));
        Assert.True(vm.IsEmpty);
        Assert.Equal("Nenhum favorito ainda", vm.EmptyTitle);

        vm.ClearSearchCommand.Execute(null);
        Assert.False(vm.IsEmpty);
    }

    [Fact]
    public async Task Home_reordena_os_vistos_so_quando_a_volta_termina()
    {
        await See("button");
        await See("card", "card.custom");
        var vm = new HomeViewModel(_metadata, _navigation, _shelf);
        Assert.Equal(["card", "button"], vm.Seen.Select(s => s.Id));
        Assert.Equal(VariantTier.Custom, vm.Seen[0].Tier);

        await vm.OpenTileCommand.ExecuteAsync(vm.Seen[1]);
        Assert.Equal("button.base", _navigation.Calls[^1].Parameters![Routes.Params.VariantId]);
        await See("button"); // o Detalhe abriu
        Assert.Equal(["card", "button"], vm.Seen.Select(s => s.Id));

        vm.Appeared();
        Assert.Equal(["button", "card"], vm.Seen.Select(s => s.Id));
    }

    [Fact]
    public async Task Home_ignora_o_que_saiu_do_catalogo_e_nao_remonta_a_toa()
    {
        await _shelf.MarkSeenAsync("nao-existe-mais", "x");
        await See("button", "button.nivel-antigo");
        await Star("card");
        var vm = new HomeViewModel(_metadata, _navigation, _shelf);
        Assert.Equal("button.base", Assert.Single(vm.Seen).VariantId);
        Assert.True(vm.HasFavorites);

        var before = vm.Favorites;
        await See("button");
        Assert.Same(before, vm.Favorites);

        await vm.ClearSeenCommand.ExecuteAsync(null);
        Assert.False(vm.HasSeen);
        Assert.True(vm.HasFavorites);
    }
}
