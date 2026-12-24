using System.Net;
using System.Net.Http;
using System.Numerics;
using ComponentVault.Lib.Showcase.ScreenStates;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

/// <summary>Estados de tela: as regras de tempo, a nova tentativa, as páginas e os desenhos, tudo sem tela.</summary>
public class ScreenStateTests
{
    private static readonly string[] Data = ["a", "b"];
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 24, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Busca que o teste responde na hora em que quiser.</summary>
    private sealed class Answers
    {
        private readonly List<TaskCompletionSource<IReadOnlyList<string>>> _asked = [];

        public int Count => _asked.Count;

        public Task<IReadOnlyList<string>> Ask(CancellationToken token)
        {
            var answer = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            token.Register(() => answer.TrySetCanceled(token));
            _asked.Add(answer);
            return answer.Task;
        }

        public void Give(params string[] items) => _asked[^1].TrySetResult(items);

        public void Fail(HttpStatusCode? code) => _asked[^1].TrySetException(new HttpRequestException("falhou", null, code));
    }

    // As continuações correm em outra thread: espera (em tempo de verdade) até o estado chegar.
    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 400 && !done(); i++) await Task.Delay(5, TestContext.Current.CancellationToken);
        Assert.True(done());
    }

    private static async Task Ends(Task task) => await task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

    private (ScreenLoader<string> Loader, Answers Server, List<ScreenState> Seen) Create()
    {
        var server = new Answers();
        var loader = new ScreenLoader<string>(server.Ask, _clock);
        List<ScreenState> seen = [];
        loader.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(loader.State)) seen.Add(loader.State); };
        return (loader, server, seen);
    }

    private async Task<(ScreenLoader<string> Loader, Answers Server, List<ScreenState> Seen)> CreateReady()
    {
        var all = Create();
        var loading = all.Loader.LoadAsync();
        all.Server.Give(Data);
        await Ends(loading);
        all.Seen.Clear();
        return all;
    }

    // ----- Primeira carga -----

    [Fact]
    public async Task Resposta_rapida_nao_mostra_o_esqueleto()
    {
        var (loader, server, seen) = Create();
        var loading = loader.LoadAsync();
        _clock.Advance(TimeSpan.FromSeconds(0.2));
        server.Give(Data);
        await Ends(loading);
        Assert.Equal([ScreenState.Ready], seen);
        Assert.Equal(Data, loader.Items);
    }

    [Fact]
    public async Task Esqueleto_que_apareceu_fica_meio_segundo()
    {
        var (loader, server, seen) = Create();
        var loading = loader.LoadAsync();
        _clock.Advance(TimeSpan.FromSeconds(0.3));
        await Until(() => loader.State == ScreenState.Loading);
        server.Give(Data);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(ScreenState.Loading, loader.State);
        _clock.Advance(TimeSpan.FromSeconds(0.5));
        await Ends(loading);
        Assert.Equal([ScreenState.Loading, ScreenState.Ready], seen);
    }

    [Fact]
    public async Task Sem_regra_o_esqueleto_aparece_na_hora()
    {
        var server = new Answers();
        var loader = new ScreenLoader<string>(server.Ask, _clock, LoadTimes.None);
        var loading = loader.LoadAsync();
        await Until(() => loader.State == ScreenState.Loading);
        server.Give(Data);
        await Ends(loading);
        Assert.Equal(ScreenState.Ready, loader.State);
    }

    [Fact]
    public async Task Demora_avisa_depois_de_quatro_segundos_e_da_para_cancelar()
    {
        var (loader, _, _) = Create();
        var loading = loader.LoadAsync();
        _clock.Advance(TimeSpan.FromSeconds(0.3));
        await Until(() => loader.State == ScreenState.Loading);
        await Task.Delay(30, TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromSeconds(3.6));
        Assert.False(loader.IsSlow);
        _clock.Advance(TimeSpan.FromSeconds(0.2));
        await Until(() => loader.IsSlow);
        loader.Stop();
        await Ends(loading);
        Assert.Equal((ScreenState.Stopped, false), (loader.State, loader.IsSlow));
    }

    [Theory]
    [InlineData(null, ScreenState.Offline)]
    [InlineData(HttpStatusCode.InternalServerError, ScreenState.Failed)]
    [InlineData(HttpStatusCode.NotFound, ScreenState.Failed)]
    public async Task Falha_separa_sem_rede_de_erro_do_servidor(HttpStatusCode? code, ScreenState expected)
    {
        var (loader, server, _) = Create();
        var loading = loader.LoadAsync();
        server.Fail(code);
        await Ends(loading);
        Assert.Equal(expected, loader.State);
        Assert.Null(loader.UpdatedAt);
    }

    [Fact]
    public async Task Resposta_sem_itens_e_vazio_e_nao_erro()
    {
        var (loader, server, _) = Create();
        var loading = loader.LoadAsync();
        server.Give();
        await Ends(loading);
        Assert.Equal(ScreenState.Empty, loader.State);
        Assert.NotNull(loader.UpdatedAt);
    }

    [Fact]
    public async Task Tentar_de_novo_mostra_o_esqueleto_na_hora()
    {
        var (loader, server, seen) = Create();
        var first = loader.LoadAsync();
        server.Fail(null);
        await Ends(first);
        var second = loader.LoadAsync();
        Assert.Equal(ScreenState.Loading, loader.State);
        server.Give(Data);
        await Task.Delay(30, TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromSeconds(0.5));
        await Ends(second);
        Assert.Equal([ScreenState.Offline, ScreenState.Loading, ScreenState.Ready], seen);
    }

    // ----- Atualizar -----

    [Fact]
    public async Task Atualizar_mantem_o_conteudo_na_tela()
    {
        var (loader, server, seen) = await CreateReady();
        var loading = loader.LoadAsync();
        Assert.True(loader.IsRefreshing);
        _clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(Data, loader.Items);
        server.Give("c");
        await Ends(loading);
        Assert.Empty(seen); // o estado não saiu de Pronto
        Assert.Equal(["c"], loader.Items);
        Assert.False(loader.IsRefreshing);
    }

    [Fact]
    public async Task Atualizacao_que_falha_guarda_o_conteudo_e_a_hora_dele()
    {
        var (loader, server, _) = await CreateReady();
        var before = loader.UpdatedAt;
        _clock.Advance(TimeSpan.FromMinutes(10));
        var loading = loader.LoadAsync();
        server.Fail(null);
        await Ends(loading);
        Assert.Equal((ScreenState.Ready, true, before), (loader.State, loader.RefreshFailed, loader.UpdatedAt));
        Assert.Equal(Data, loader.Items);
    }

    [Fact]
    public async Task Cancelar_a_atualizacao_nao_e_falha()
    {
        var (loader, _, _) = await CreateReady();
        var loading = loader.LoadAsync();
        loader.Stop();
        await Ends(loading);
        Assert.Equal((ScreenState.Ready, false, false), (loader.State, loader.RefreshFailed, loader.IsRefreshing));
    }

    [Fact]
    public async Task Resposta_atrasada_de_uma_busca_antiga_e_ignorada()
    {
        TaskCompletionSource<IReadOnlyList<string>> old = new(), recent = new();
        var asked = 0;
        // Servidor que não obedece ao cancelamento: a primeira resposta chega depois da segunda.
        var loader = new ScreenLoader<string>(_ => asked++ == 0 ? old.Task : recent.Task, _clock);
        var first = loader.LoadAsync();
        var second = loader.LoadAsync();
        recent.SetResult(["nova"]);
        await Ends(second);
        old.SetResult(["velha"]);
        await Ends(first);
        Assert.Equal(["nova"], loader.Items);
        Assert.Equal(ScreenState.Ready, loader.State);
    }

    [Fact]
    public async Task Recomecar_no_meio_de_uma_busca_volta_ao_inicio()
    {
        var (loader, server, _) = Create();
        var loading = loader.LoadAsync();
        loader.Reset();
        server.Give(Data);
        await Ends(loading);
        Assert.Equal(ScreenState.Waiting, loader.State);
        Assert.Empty(loader.Items);
    }

    // ----- Pedidos -----

    [Fact]
    public async Task Filtro_sem_resultado_nao_e_lista_vazia()
    {
        var server = new SampleServer(_clock) { Time = TimeSpan.Zero };
        var screen = new OrdersScreen(server, _clock);
        await Ends(screen.LoadAsync());
        Assert.Equal((ScreenState.Ready, 3), (screen.Shown, screen.Visible.Count));
        screen.Filter = OrderFilter.OnTheWay;
        Assert.Equal((ScreenState.Ready, 2), (screen.Shown, screen.Visible.Count));
        screen.Filter = OrderFilter.Returned;
        Assert.Equal(ScreenState.NoMatch, screen.Shown);
        screen.ClearFilterCommand.Execute(null);
        Assert.Equal(ScreenState.Ready, screen.Shown);
    }

    [Fact]
    public async Task Parte_que_falha_volta_na_segunda_tentativa()
    {
        var part = new AccountPart("Fatura", "R$ 10,00", 0, _clock, failsFirst: true);
        await Ends(part.LoadAsync());
        Assert.Equal(ScreenState.Failed, part.State);
        var again = part.LoadAsync();
        await Task.Delay(30, TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromSeconds(1));
        await Ends(again);
        Assert.Equal(["R$ 10,00"], part.Items);
    }

    // ----- Nova tentativa -----

    [Fact]
    public void Espera_dobra_ate_um_minuto() =>
        Assert.Equal([5, 10, 20, 40, 60, 60, 60], Enumerable.Range(0, 7).Select(AutoRetry.WaitFor));

    [Fact]
    public async Task Tentativa_automatica_conta_os_segundos_e_espera_mais_na_seguinte()
    {
        var asked = 0;
        var retry = new AutoRetry(_ => Task.FromResult(++asked == 2), _clock);
        var running = retry.RunAsync(TestContext.Current.CancellationToken);
        Assert.Equal((5, "Nova tentativa em 5 segundos"), (retry.Seconds, retry.Message));
        for (var left = 4; left > 0; left--)
        {
            _clock.Advance(TimeSpan.FromSeconds(1));
            await Until(() => retry.Seconds == left);
        }

        Assert.Equal("Nova tentativa em 1 segundo", retry.Message);
        Assert.Equal(0, asked);
        _clock.Advance(TimeSpan.FromSeconds(1));
        await Until(() => retry.Total == 10);
        Assert.Equal(1, asked);
        retry.TryNow(); // não espera os dez
        await Ends(running);
        Assert.Equal(2, asked);
    }

    [Fact]
    public async Task Tentativa_automatica_para_quando_a_tela_sai()
    {
        var asked = 0;
        using var leaving = new CancellationTokenSource();
        var running = new AutoRetry(_ => Task.FromResult(++asked < 0), _clock).RunAsync(leaving.Token);
        leaving.Cancel();
        await Ends(running);
        Assert.Equal(0, asked);
    }

    // ----- Páginas -----

    [Fact]
    public async Task Pagina_que_falha_nao_apaga_as_anteriores_e_e_pedida_de_novo()
    {
        List<int> asked = [];
        var list = new PagedList<int>((page, _) =>
        {
            asked.Add(page);
            if (asked.Count == 2) throw new HttpRequestException();
            return Task.FromResult<IReadOnlyList<int>>(page < 2 ? [page * 3, page * 3 + 1, page * 3 + 2] : [6]);
        }, pageSize: 3);

        await list.LoadMoreAsync(CancellationToken.None);
        Assert.Equal(PageState.More, list.State);
        await list.LoadMoreAsync(CancellationToken.None);
        Assert.Equal((PageState.Failed, 3), (list.State, list.Items.Count));
        await list.LoadMoreAsync(CancellationToken.None);
        await list.LoadMoreAsync(CancellationToken.None);
        Assert.Equal([0, 1, 1, 2], asked);
        Assert.Equal((PageState.End, "É tudo: 7 itens."), (list.State, list.Summary));
        await list.LoadMoreAsync(CancellationToken.None);
        Assert.Equal(4, asked.Count); // no fim, não pede mais
    }

    // ----- Desenhos -----

    public static TheoryData<ScreenState> States => [.. Enum.GetValues<ScreenState>()];

    [Theory]
    [MemberData(nameof(States))]
    public void Desenho_cabe_no_quadrado_e_tem_os_mesmos_pontos(ScreenState state)
    {
        var figure = StateFigures.For(state);
        Assert.Equal((StateFigures.OutlinePoints, StateFigures.MarkPoints, StateFigures.DotPoints),
            (figure.Outline.Length, figure.MarkLine.Length, figure.DotLine.Length));
        Assert.All([.. figure.Outline, .. figure.MarkLine, .. figure.DotLine], point =>
        {
            Assert.InRange(point.X, -0.95f, 0.95f);
            Assert.InRange(point.Y, -0.95f, 0.95f);
        });

        // Começa em cima, perto do meio: é o que evita que o traço dê uma volta ao se transformar.
        Assert.InRange(figure.Outline[0].X, -0.2f, 0.2f);
        Assert.True(figure.Outline[0].Y < -0.3f);
    }

    [Theory]
    [InlineData(ScreenState.Ready)]
    [InlineData(ScreenState.Empty)]
    [InlineData(ScreenState.Failed)]
    [InlineData(ScreenState.Offline)]
    public void Contorno_e_fechado_e_segue_o_relogio(ScreenState state)
    {
        var line = StateFigures.For(state).Outline;
        Assert.True(Vector2.Distance(line[0], line[^1]) < 0.01f);
        // Área com sinal: com o Y para baixo, positiva quando anda no sentido do relógio.
        var area = 0f;
        for (var i = 1; i < line.Length; i++) area += line[i - 1].X * line[i].Y - line[i].X * line[i - 1].Y;
        Assert.True(area > 0.5f);
    }

    [Fact]
    public void Mistura_comeca_num_desenho_e_termina_no_outro()
    {
        var (from, to) = (StateFigures.Loading, StateFigures.Offline);
        Assert.Equal(from.Outline, StateFigures.Blend(from, to, 0).Outline);
        Assert.Equal(to.Outline, StateFigures.Blend(from, to, 1).Outline);
        Assert.Equal(0.5f, StateFigures.Blend(from, to, 0.5f).Mark);
    }

    [Fact]
    public void Linha_refeita_mantem_as_pontas_e_a_distancia_entre_os_pontos()
    {
        var line = StateFigures.Resample([new(0, 0), new(1, 0), new(1, 3)], 9);
        Assert.Equal((new Vector2(0, 0), new Vector2(1, 3)), (line[0], line[^1]));
        Assert.All(Enumerable.Range(1, 8), i => Assert.InRange(Vector2.Distance(line[i - 1], line[i]), 0.35f, 0.51f));
    }
}
