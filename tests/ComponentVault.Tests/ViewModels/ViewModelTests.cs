using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Highlighting;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Snippets;
using ComponentVault.Core.Services.Theming;
using ComponentVault.Core.ViewModels;
using ComponentVault.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.ViewModels;

public class CatalogViewModelTests
{
    private readonly FakeNavigation _navigation = new();
    private readonly CatalogViewModel _vm;

    private readonly ComponentMetadataService _metadata;
    private readonly ComponentShelf _shelf = new(new InMemoryShelfStore(), new FakeTimeProvider());

    public CatalogViewModelTests()
    {
        _metadata = new ComponentMetadataService(new FakeTimeProvider(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero)));
        _vm = new CatalogViewModel(_metadata, _navigation, _shelf);
    }

    [Fact]
    public void Abre_com_todos_os_componentes_e_o_chip_todos_selecionado()
    {
        Assert.NotEmpty(_vm.Results);
        Assert.True(_vm.Filters[0].IsSelected);
        Assert.Null(_vm.SelectedCategory);
    }

    [Fact]
    public void Digitar_filtra_imediatamente()
    {
        var total = _vm.Results.Count;

        _vm.SearchText = "entr";

        Assert.Contains(_vm.Results, r => r.Id == "entry");
        Assert.True(_vm.Results.Count < total);
        Assert.Equal(Core.Presentation.Labels.Count(_vm.Results.Count, "componente", "componentes"), _vm.ResultSummary);
    }

    [Fact]
    public void Grupos_seguem_a_ordem_das_categorias_e_somam_os_resultados()
    {
        Assert.Equal(_vm.Results.Count, _vm.Groups.Sum(g => g.Count));
        var order = _vm.Groups.Select(g => g[0].Item.Category).ToArray();
        Assert.Equal(order.Order(), order);
    }

    [Fact]
    public void Busca_sem_resultado_marca_lista_vazia()
    {
        _vm.SearchText = "zzz";

        Assert.True(_vm.IsEmpty);
        Assert.Equal("Nenhum componente encontrado", _vm.ResultSummary);
    }

    [Fact]
    public void Chip_de_categoria_combina_com_a_busca_e_limpar_volta_ao_inicio()
    {
        var total = _vm.Results.Count;
        var actions = _vm.Filters.Single(f => f.Category == ComponentCategory.Actions);

        _vm.SelectFilterCommand.Execute(actions);

        Assert.True(actions.IsSelected);
        Assert.False(_vm.Filters[0].IsSelected);
        Assert.InRange(_vm.Results.Count, 1, total - 1);
        Assert.All(_vm.Results, r => Assert.Equal(ComponentCategory.Actions, _metadata.GetById(r.Id)!.Category));

        _vm.SearchText = _vm.Results[0].Name;

        Assert.All(_vm.Results, r => Assert.Equal(ComponentCategory.Actions, _metadata.GetById(r.Id)!.Category));

        _vm.ClearSearchCommand.Execute(null);

        Assert.Equal(total, _vm.Results.Count);
        Assert.True(_vm.Filters[0].IsSelected);
    }

    [Fact]
    public void Chips_mostram_cada_categoria_com_componente_uma_vez()
    {
        var used = _metadata.GetAll().Select(i => i.Category).Distinct().Order();

        Assert.Equal(used, _vm.Filters.Where(f => f.Category is not null).Select(f => f.Category!.Value));
    }

    [Fact]
    public async Task Abrir_componente_navega_com_o_id()
    {
        await _vm.OpenComponentCommand.ExecuteAsync(_vm.Results[0]);

        var (route, parameters) = Assert.Single(_navigation.Calls);
        Assert.Equal(Routes.ComponentDetail, route);
        Assert.Equal(_vm.Results[0].Id, parameters![Routes.Params.ComponentId]);
    }
}

public class ComponentDetailViewModelTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero));
    private readonly FakeClipboard _clipboard = new();
    private readonly FakeFileExport _files = new();
    private readonly ComponentShelf _shelf;
    private readonly ComponentDetailViewModel _vm;

    public ComponentDetailViewModelTests()
    {
        _shelf = new ComponentShelf(new InMemoryShelfStore(), _time);
        var snippets = new SnippetRepository(
        [
            new FakeSnippetSource(
                new SnippetFile("ButtonBase.xaml", "<!-- snippet:button.base -->\n<Button Text=\"Ok\" />\n<!-- /snippet:button.base -->")),
        ]);

        _vm = new ComponentDetailViewModel(
            new ComponentMetadataService(_time), snippets, new ColorCodeHighlighter(), _clipboard, _files, _time, _shelf);
    }

    private void Open(string id, string? variant = null)
    {
        var parameters = new Dictionary<string, object> { [Routes.Params.ComponentId] = id };
        if (variant is not null) parameters[Routes.Params.VariantId] = variant;
        _vm.OnNavigatedTo(parameters);
    }

    private static Dictionary<string, object> To(string id) => new() { [Routes.Params.ComponentId] = id };

    [Fact]
    public void Trocar_de_componente_na_mesma_pagina_mantem_a_aba_e_o_voltar_desfaz()
    {
        Open("button");
        _vm.SelectVariantCommand.Execute(_vm.Variants[2]);
        var tier = _vm.SelectedVariant!.Id;
        _vm.SelectTabCommand.Execute(DetailTab.Code);

        _vm.SwitchTo(To("switch"));
        Assert.Equal("switch", _vm.Component!.Id);
        Assert.Equal(DetailTab.Code, _vm.SelectedTab);
        Assert.True(_vm.CanGoBack);
        _vm.SelectTabCommand.Execute(DetailTab.Docs);

        Assert.True(_vm.TryGoBack());
        Assert.Equal(("button", tier, DetailTab.Code), (_vm.Component!.Id, _vm.SelectedVariant!.Id, _vm.SelectedTab));
        Assert.False(_vm.CanGoBack);
        Assert.False(_vm.TryGoBack());
    }

    [Fact]
    public void Trocar_para_o_mesmo_componente_nao_conta_como_passo()
    {
        Open("button");
        _vm.SelectVariantCommand.Execute(_vm.Variants[1]);
        _vm.SwitchTo(To("button"));
        Assert.False(_vm.CanGoBack);
        Assert.Equal(_vm.Variants[1], _vm.SelectedVariant);
    }

    [Fact]
    public void O_link_repetido_pelo_Shell_nao_desfaz_a_troca_feita_no_painel()
    {
        Open("button");
        _vm.SwitchTo(To("switch"));
        Open("button"); // uma página modal fechou, e o Shell entrega de novo o link com que a página abriu
        Assert.Equal("switch", _vm.Component!.Id);
    }

    [Fact]
    public void Receber_o_mesmo_link_de_novo_mantem_o_nivel_e_a_aba()
    {
        Open("button");
        _vm.NextVariantCommand.Execute(null);
        _vm.SelectTabCommand.Execute(DetailTab.Docs);
        var chosen = _vm.SelectedVariant;

        Open("button"); // o Shell repete a entrega quando uma tela cheia fecha

        Assert.Same(chosen, _vm.SelectedVariant);
        Assert.True(_vm.IsDocsTab);
        Open("switch");
        Assert.Equal("switch", _vm.Component!.Id);
    }

    [Fact]
    public void Seletor_de_nivel_so_aparece_onde_escolhe_algo()
    {
        Open("button");

        var shown = Enum.GetValues<DetailTab>().Where(tab =>
        {
            _vm.SelectTabCommand.Execute(tab);
            return _vm.ShowsTiers;
        });

        Assert.Equal([DetailTab.Preview, DetailTab.Code], shown);
    }

    [Fact]
    public void Abre_na_primeira_variante_e_na_aba_preview()
    {
        Open("button");

        Assert.Equal("Button", _vm.Title);
        Assert.Equal("button.base", _vm.SelectedVariant!.Id);
        Assert.True(_vm.SelectedVariant.IsSelected);
        Assert.True(_vm.IsPreviewTab);
        Assert.Equal("<Button Text=\"Ok\" />", _vm.SnippetModels[0].Code);
        Assert.NotEmpty(_vm.SnippetModels[0].VisibleTokens);
    }

    [Fact]
    public void Pode_abrir_direto_numa_variante()
    {
        Open("button", "button.uranium");

        Assert.Equal("button.uranium", _vm.SelectedVariant!.Id);
        Assert.Single(_vm.Variants, v => v.IsSelected);
    }

    [Fact]
    public void Trocar_variante_troca_os_snippets_e_marca_ausentes()
    {
        Open("button");

        _vm.SelectVariantCommand.Execute(_vm.Variants[1]);

        Assert.Equal("button.styled", _vm.SelectedVariant!.Id);
        Assert.All(_vm.SnippetModels, s => Assert.True(s.IsMissing)); // não estão na fonte falsa
    }

    [Fact]
    public void Trecho_longo_abre_so_com_o_comeco()
    {
        var code = string.Join('\n', Enumerable.Range(1, 100).Select(n => $"linha {n}"));
        var colored = 0;
        var snippet = new CodeSnippetModel("Teste", CodeLanguage.CSharp, code, text =>
        {
            colored = text.Split('\n').Length;
            return [.. text.Split('\n').SelectMany((l, i) => new[] { new SyntaxToken(i > 0 ? "\n" : "", SyntaxKind.Comment), new SyntaxToken(l, SyntaxKind.Plain) }).Skip(1)];
        });
        string Shown() => string.Concat(snippet.VisibleTokens.Select(t => t.Text));

        Assert.True(snippet.IsLong);
        Assert.Equal("Ver tudo (100 linhas)", snippet.ExpandText);
        Assert.Equal(CodeSnippetModel.PreviewLines, Shown().Split('\n').Length);
        Assert.EndsWith("linha 24", Shown());
        Assert.Equal(CodeSnippetModel.PreviewLines, colored); // o que está escondido nem é separado em cores

        snippet.ToggleExpandedCommand.Execute(null);
        Assert.Equal(code, Shown());
        Assert.Single(snippet.VisibleTokens); // mesma cor e espaços: um pedaço só
    }

    [Fact]
    public void Trecho_curto_aparece_inteiro()
    {
        var snippet = new CodeSnippetModel("Teste", CodeLanguage.CSharp, "a\nb\n", text => [new(text, SyntaxKind.Plain)]);

        Assert.False(snippet.IsLong);
        Assert.Equal("a\nb\n", snippet.VisibleTokens[0].Text);
    }

    // Texto e componente escondidos custam caro no celular: só são montados quando aparecem.
    [Fact]
    public void Codigo_so_e_montado_na_aba_codigo()
    {
        Open("button");
        Assert.Empty(_vm.VisibleSnippets);

        _vm.SelectTabCommand.Execute(DetailTab.Code);
        Assert.Equal("button.base", _vm.SelectedVariant!.Id);
        Assert.Equal(_vm.SnippetModels, _vm.VisibleSnippets);

        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        _vm.SelectVariantCommand.Execute(_vm.Variants[1]);
        Assert.Contains(nameof(_vm.VisibleSnippets), changed);
        Assert.All(_vm.VisibleSnippets, s => Assert.True(s.IsMissing));
    }

    [Fact]
    public void Componente_da_apresentacao_so_existe_durante_ela()
    {
        Open("button");
        Assert.Null(_vm.PresentVariantId);

        _vm.TogglePresentationCommand.Execute(null);
        Assert.Equal("button.base", _vm.PresentVariantId);

        _vm.NextVariantCommand.Execute(null);
        Assert.Equal(_vm.SelectedVariant!.Id, _vm.PresentVariantId);

        _vm.ExitPresentationCommand.Execute(null);
        Assert.Null(_vm.PresentVariantId);
    }

    [Fact]
    public void Componente_inexistente_vira_mensagem_de_erro()
    {
        Open("nao-existe");

        Assert.True(_vm.HasError);
        Assert.False(_vm.IsLoaded);
    }

    [Fact]
    public void Lado_a_lado_so_existe_com_mais_de_um_nivel()
    {
        Open("button");
        Assert.True(_vm.CanCompare);

        _vm.SelectTabCommand.Execute(DetailTab.Compare);
        Assert.True(_vm.IsCompareTab);
        Assert.False(_vm.IsPreviewTab);
    }

    [Fact]
    public void Abas_sao_mutuamente_exclusivas()
    {
        Open("button");

        _vm.SelectTabCommand.Execute(DetailTab.Code);

        Assert.True(_vm.IsCodeTab);
        Assert.False(_vm.IsPreviewTab);
        Assert.False(_vm.IsDocsTab);
    }

    [Fact]
    public async Task Copiar_envia_o_codigo_e_mostra_aviso_que_some_sozinho()
    {
        Open("button");

        var copy = _vm.CopySnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);

        Assert.Equal("<Button Text=\"Ok\" />", _clipboard.Text);
        Assert.True(_vm.HasCopyFeedback);

        _time.Advance(ComponentDetailViewModel.CopyFeedbackDuration);
        await copy;

        Assert.False(_vm.HasCopyFeedback);
    }

    [Fact]
    public async Task Exportar_entrega_o_codigo_com_o_nome_do_nivel_e_so_avisa_quando_salva()
    {
        Open("button");
        await _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]); // compartilhar: o sistema mostra a própria tela
        Assert.Equal(("button-base.xaml", "<Button Text=\"Ok\" />"), Assert.Single(_files.Files));
        Assert.False(_vm.HasCopyFeedback);

        _files.Answer = () => Task.FromResult(new ExportResult(ExportOutcome.Saved));
        var save = _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        Assert.Equal("button-base.xaml salvo", _vm.CopyFeedback);
        Assert.False(_vm.SnippetModels[0].IsCopied);
        _time.Advance(ComponentDetailViewModel.CopyFeedbackDuration);
        await save;
        Assert.False(_vm.HasCopyFeedback);

        // Quem salvou com outro nome vê o nome que escolheu.
        _files.Answer = () => Task.FromResult(new ExportResult(ExportOutcome.Saved, "meu-botao.xaml"));
        save = _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        Assert.Equal("meu-botao.xaml salvo", _vm.CopyFeedback);
        _time.Advance(ComponentDetailViewModel.CopyFeedbackDuration);
        await save;

        _files.Answer = () => Task.FromResult(new ExportResult(ExportOutcome.Failed));
        _ = _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        Assert.StartsWith("Não deu", _vm.CopyFeedback);
    }

    [Fact]
    public async Task Segundo_toque_no_exportar_nao_abre_outra_janela()
    {
        Open("button");
        var window = new TaskCompletionSource<ExportResult>();
        _files.Answer = () => window.Task;

        var first = _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        await _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        Assert.Single(_files.Files);

        window.SetResult(new(ExportOutcome.Canceled));
        await first;
        Assert.False(_vm.HasCopyFeedback);
        _files.Answer = () => Task.FromResult(new ExportResult(ExportOutcome.Shared));
        await _vm.ExportSnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);
        Assert.Equal(2, _files.Files.Count);
    }

    [Theory]
    [InlineData("button.base", "Uso", CodeLanguage.Xaml, "button-base.xaml")]
    [InlineData("button.custom", "Controle (HoldButton.cs)", CodeLanguage.CSharp, "HoldButton.cs")]
    [InlineData("speech.custom", "A tela (Previews.cs)", CodeLanguage.CSharp, "speech-custom-a-tela.cs")]
    [InlineData("touch.custom", "Área que arrasta no Android", CodeLanguage.CSharp, "touch-custom-area-que-arrasta-no-android.cs")]
    [InlineData("form.base", "Várias regras, juntas!", CodeLanguage.Xaml, "form-base-varias-regras-juntas.xaml")]
    public void Nome_do_arquivo_diz_de_onde_o_trecho_saiu(string variant, string title, CodeLanguage language, string expected) =>
        Assert.Equal(expected, SnippetFileName.For(variant, title, language));

    [Fact]
    public void Dois_trechos_do_mesmo_nivel_nunca_dao_o_mesmo_nome_de_arquivo()
    {
        var repeated =
            from item in new ComponentMetadataService(_time).GetAll()
            from variant in item.Variants
            from same in variant.Snippets.GroupBy(s => SnippetFileName.For(variant.Id, s.Title, s.Language))
            where same.Count() > 1
            select $"{variant.Id}: {same.Key}";
        Assert.Empty(repeated);
    }

    [Fact]
    public async Task Copiar_de_novo_com_o_aviso_na_tela_funciona_e_reinicia_o_tempo()
    {
        Open("button");
        var half = ComponentDetailViewModel.CopyFeedbackDuration / 2;
        var snippet = _vm.SnippetModels[0];
        var first = _vm.CopySnippetCommand.ExecuteAsync(snippet);
        _time.Advance(half);

        Assert.True(_vm.CopySnippetCommand.CanExecute(snippet));
        var second = _vm.CopySnippetCommand.ExecuteAsync(snippet);
        await first;
        _time.Advance(half);
        Assert.True(_vm.HasCopyFeedback);

        _time.Advance(half);
        await second;
        Assert.False(_vm.HasCopyFeedback);
    }

    [Fact]
    public async Task So_o_trecho_copiado_por_ultimo_diz_que_foi_copiado()
    {
        Open("button");
        var (a, b) = (_vm.SnippetModels[0], new CodeSnippetModel("Outro", CodeLanguage.CSharp, "var x = 1;", _ => []));

        var first = _vm.CopySnippetCommand.ExecuteAsync(a);
        Assert.True(a.IsCopied);

        var second = _vm.CopySnippetCommand.ExecuteAsync(b);
        await first;
        Assert.False(a.IsCopied);
        Assert.True(b.IsCopied);

        _time.Advance(ComponentDetailViewModel.CopyFeedbackDuration);
        await second;
        Assert.False(b.IsCopied);
    }

    [Fact]
    public async Task Copiar_o_mesmo_trecho_de_novo_repete_a_resposta_do_botao()
    {
        Open("button");
        var snippet = _vm.SnippetModels[0];
        var changes = new List<bool>();
        snippet.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CodeSnippetModel.IsCopied)) changes.Add(snippet.IsCopied); };

        var first = _vm.CopySnippetCommand.ExecuteAsync(snippet);
        var second = _vm.CopySnippetCommand.ExecuteAsync(snippet);
        await first;
        _time.Advance(ComponentDetailViewModel.CopyFeedbackDuration);
        await second;

        Assert.Equal([true, false, true, false], changes);
    }

    [Fact]
    public async Task Snippet_ausente_nao_vai_para_a_area_de_transferencia()
    {
        Open("button", "button.styled");

        await _vm.CopySnippetCommand.ExecuteAsync(_vm.SnippetModels[0]);

        Assert.Null(_clipboard.Text);
    }

    [Fact]
    public void Modo_apresentacao_alterna_e_volta_para_o_preview()
    {
        _vm.SelectTabCommand.Execute(DetailTab.Code);

        _vm.TogglePresentationCommand.Execute(null);
        Assert.True(_vm.IsPresentationMode);
        Assert.True(_vm.IsPreviewTab);

        _vm.TogglePresentationCommand.Execute(null);
        Assert.False(_vm.IsPresentationMode);
    }

    [Fact]
    public void Proximo_e_anterior_percorrem_os_niveis_em_volta()
    {
        Open("button");
        var count = _vm.Variants.Count;
        Assert.True(count > 1);
        Assert.Equal($"1 de {count}", _vm.PositionText);

        _vm.NextVariantCommand.Execute(null);
        Assert.Same(_vm.Variants[1], _vm.SelectedVariant);
        Assert.Equal($"2 de {count}", _vm.PositionText);
        Assert.Single(_vm.Variants, v => v.IsSelected);

        // Do primeiro, "anterior" vai para o último; do último, "próximo" volta ao primeiro.
        _vm.PreviousVariantCommand.Execute(null);
        _vm.PreviousVariantCommand.Execute(null);
        Assert.Same(_vm.Variants[^1], _vm.SelectedVariant);

        _vm.NextVariantCommand.Execute(null);
        Assert.Same(_vm.Variants[0], _vm.SelectedVariant);
    }

    [Fact]
    public void Link_com_present_abre_na_apresentacao()
    {
        _vm.OnNavigatedTo(new Dictionary<string, object>
        {
            [Routes.Params.ComponentId] = "button",
            [Routes.Params.Present] = "true",
        });

        Assert.True(_vm.IsPresentationMode);
        Assert.True(_vm.IsPreviewTab);
    }

    [Fact]
    public void Link_com_tab_abre_na_aba_pedida()
    {
        _vm.OnNavigatedTo(new Dictionary<string, object>
        {
            [Routes.Params.ComponentId] = "button",
            [Routes.Params.Tab] = "code",
        });

        Assert.True(_vm.IsCodeTab);
    }

    [Fact]
    public void Sair_da_apresentacao_so_sai()
    {
        Open("button");
        _vm.ExitPresentationCommand.Execute(null);
        Assert.False(_vm.IsPresentationMode);

        _vm.TogglePresentationCommand.Execute(null);
        _vm.ExitPresentationCommand.Execute(null);
        Assert.False(_vm.IsPresentationMode);
    }
}

public class HomeViewModelTests
{
    [Fact]
    public void Mostra_recentes_e_estatisticas_do_catalogo()
    {
        var metadata = new ComponentMetadataService(new FakeTimeProvider(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero)));
        var vm = new HomeViewModel(metadata, new FakeNavigation(), new ComponentShelf(new InMemoryShelfStore(), TimeProvider.System));

        Assert.Equal(HomeViewModel.RecentCount, vm.Recent.Count);
        Assert.Equal(metadata.GetAll().Count, vm.Stats[0].Value);
        Assert.Equal(metadata.GetAll().Sum(i => i.Variants.Count), vm.Stats[1].Value);
    }
}
