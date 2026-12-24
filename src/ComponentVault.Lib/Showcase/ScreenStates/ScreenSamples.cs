using System.ComponentModel;
using System.Net;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ComponentVault.Lib.Showcase.ScreenStates;

public enum Reply
{
    Ok,
    Empty,
    Error,
    Offline,
    Slow,
}

/// <summary>Servidor de mentira: responde o que se pedir, depois de uma pausa.</summary>
public sealed class SampleServer(TimeProvider clock)
{
    public static readonly TimeSpan SlowTime = TimeSpan.FromSeconds(9);

    public Reply Reply { get; set; }

    public TimeSpan Time { get; set; } = TimeSpan.FromSeconds(1.2);

    public async Task<IReadOnlyList<T>> GetAsync<T>(IReadOnlyList<T> data, CancellationToken token)
    {
        await Task.Delay(Reply == Reply.Slow ? SlowTime : Time, clock, token);
        return Reply switch
        {
            Reply.Empty => [],
            Reply.Error => throw new HttpRequestException("O servidor falhou.", null, HttpStatusCode.InternalServerError),
            Reply.Offline => throw new HttpRequestException("Sem rede."),
            _ => data,
        };
    }
}

/// <param name="IsOnTheWay">Falso para o que já foi entregue.</param>
public sealed record Order(string Title, string Detail, string Price, bool IsOnTheWay)
{
    public static IReadOnlyList<Order> Samples { get; } =
    [
        new("Cafeteira de coador", "Chega amanhã, até as 18h", "R$ 189,90", true),
        new("Luminária de mesa", "Saiu do centro de distribuição", "R$ 129,00", true),
        new("Caderno pontilhado", "Entregue na terça", "R$ 34,50", false),
    ];
}

// snippet:screenstate.orders
/// <summary>A tela de pedidos: o carregador, mais o filtro, que tem um vazio próprio.</summary>
public partial class OrdersScreen : ScreenLoader<Order>
{
    public OrdersScreen(SampleServer server, TimeProvider clock)
        : base(token => server.GetAsync(Order.Samples, token), clock) => Server = server;

    public SampleServer Server { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Visible), nameof(Shown))]
    public partial OrderFilter Filter { get; set; }

    public IReadOnlyList<Order> Visible => Filter switch
    {
        OrderFilter.OnTheWay => [.. Items.Where(order => order.IsOnTheWay)],
        OrderFilter.Returned => [],
        _ => Items,
    };

    /// <summary>O estado que a tela mostra: com itens, mas nenhum no filtro, vale <see cref="ScreenState.NoMatch"/>.</summary>
    public ScreenState Shown => State == ScreenState.Ready && Visible.Count == 0 ? ScreenState.NoMatch : State;

    [RelayCommand]
    private void ClearFilter() => Filter = OrderFilter.All;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is not (nameof(State) or nameof(Items))) return;
        base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(Visible)));
        base.OnPropertyChanged(new PropertyChangedEventArgs(nameof(Shown)));
    }
}

public enum OrderFilter
{
    All,
    OnTheWay,
    Returned,
}
// /snippet:screenstate.orders

// snippet:screenstate.parts
/// <summary>Uma parte da tela, com a própria busca: a que falha não leva as outras junto.</summary>
public sealed class AccountPart : ScreenLoader<string>
{
    private readonly SampleServer _server;

    public AccountPart(string name, string value, double seconds, TimeProvider clock, bool failsFirst = false)
        : this(name, value, new SampleServer(clock) { Time = TimeSpan.FromSeconds(seconds), Reply = failsFirst ? Reply.Error : Reply.Ok }, clock) { }

    private AccountPart(string name, string value, SampleServer server, TimeProvider clock)
        : base(token => server.GetAsync<string>([value], token), clock)
    {
        Name = name;
        _server = server;
        // A primeira resposta pode ser um erro; a seguinte sempre vem.
        PropertyChanged += (_, e) => { if (e.PropertyName == nameof(State) && State == ScreenState.Failed) _server.Reply = Reply.Ok; };
    }

    public string Name { get; }
}
// /snippet:screenstate.parts

/// <summary>Um valor só, que se atualiza com o anterior à vista.</summary>
public sealed class RateScreen(SampleServer server, TimeProvider clock) : ScreenLoader<string>(token => server.GetAsync<string>(["R$ 5,42"], token), clock)
{
    public SampleServer Server { get; } = server;
}

/// <summary>Três páginas de títulos. A segunda falha na primeira vez que é pedida.</summary>
public sealed class ArticlePages : PagedList<string>
{
    private const int Size = 3;

    private static readonly string[] Titles =
    [
        "Como escolher um café", "Moedor manual ou elétrico", "A água também conta",
        "Coador, prensa ou moka", "Quanto pó por xícara", "O ponto da torra",
        "Café gelado sem amargor", "Limpeza da cafeteira",
    ];

    public ArticlePages(TimeProvider clock) : this(clock, new Fall()) { }

    private ArticlePages(TimeProvider clock, Fall fall) : base(async (page, token) =>
    {
        await Task.Delay(TimeSpan.FromSeconds(1.1), clock, token);
        if (page == 1 && !fall.Happened)
        {
            fall.Happened = true;
            throw new HttpRequestException("A página não veio.");
        }

        return [.. Titles.Skip(page * Size).Take(Size)];
    }, Size) => _fall = fall;

    private readonly Fall _fall;

    /// <summary>Recomeça, com a falha outra vez.</summary>
    public void Restart()
    {
        _fall.Happened = false;
        Reset();
    }

    private sealed class Fall
    {
        public bool Happened { get; set; }
    }
}

// snippet:screenstate.toolkit.vm
/// <summary>O estado da tela é um texto. Nulo mostra o conteúdo; qualquer outro, o StateView com esse nome.</summary>
public partial class ReportScreen(SampleServer server) : ObservableObject
{
    [ObservableProperty]
    public partial string? CurrentState { get; private set; }

    /// <summary>O StateContainer escreve aqui: falso enquanto a animação de troca não termina.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoadCommand))]
    public partial bool CanStateChange { get; set; } = true;

    [ObservableProperty]
    public partial bool Fails { get; set; }

    // O comando já sabe se está rodando e gera o de cancelar: a tela só dá nome a cada saída.
    [RelayCommand(IncludeCancelCommand = true, CanExecute = nameof(CanStateChange))]
    private async Task LoadAsync(CancellationToken token)
    {
        CurrentState = "Loading";
        server.Reply = Fails ? Reply.Error : Reply.Ok;
        try
        {
            await server.GetAsync<string>(["ok"], token);
            CurrentState = null;
        }
        catch (OperationCanceledException) { CurrentState = "Stopped"; }
        catch (HttpRequestException) { CurrentState = "Failed"; }
    }
}
// /snippet:screenstate.toolkit.vm

// snippet:screenstate.uranium.vm
/// <summary>Um carrinho: a quantidade decide o que aparece.</summary>
public partial class CartScreen : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand))]
    public partial int Count { get; private set; }

    [RelayCommand]
    private void Add() => Count++;

    [RelayCommand(CanExecute = nameof(HasItems))]
    private void Remove() => Count--;

    private bool HasItems() => Count > 0;
}
// /snippet:screenstate.uranium.vm
