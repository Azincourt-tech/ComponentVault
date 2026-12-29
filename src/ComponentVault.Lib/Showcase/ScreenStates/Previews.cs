using System.Diagnostics;
using System.Globalization;
using CommunityToolkit.Maui.Layouts;
using CommunityToolkit.Mvvm.Input;
using ComponentVault.Lib.Showcase.Segmented;

namespace ComponentVault.Lib.Showcase.ScreenStates;

[ShowcasePreview("screenstate.base")]
public partial class ScreenStateBasePreview : ContentView
{
    private static readonly string[] Inbox = ["Marina: o pacote chegou", "Banco: fatura fechada", "Rui: almoço amanhã?"];
    private readonly OrdersScreen _orders = new(new SampleServer(TimeProvider.System), TimeProvider.System);
    private readonly System.Collections.ObjectModel.ObservableCollection<string> _guests = [];
    private bool _comesEmpty;

    public ScreenStateBasePreview()
    {
        InitializeComponent();
        BindingContext = _orders;
        VisualStateManager.GoToState(VisualArea, "Ready");
        Messages.ItemsSource = Inbox;
        BindableLayout.SetItemsSource(Guests, _guests);
        Loaded += (_, _) => { if (_orders.State == ScreenState.Waiting) _orders.LoadCommand.Execute(null); };
    }

    // snippet:screenstate.base.code
    private void OnAsk(object? sender, EventArgs e)
    {
        _orders.Server.Reply = (Reply)((Button)sender!).CommandParameter;
        _orders.Reset();
        _orders.LoadCommand.Execute(null);
    }

    private void OnVisualState(object? sender, EventArgs e) =>
        VisualStateManager.GoToState(VisualArea, (string)((Button)sender!).CommandParameter);

    // Ligar o IsRefreshing pelo código dispara o Refreshing, como se a pessoa tivesse puxado.
    private void OnRefreshClicked(object? sender, EventArgs e) => (_comesEmpty, Refresher.IsRefreshing) = (false, true);

    private void OnClearClicked(object? sender, EventArgs e) => (_comesEmpty, Refresher.IsRefreshing) = (true, true);

    private async void OnRefreshing(object? sender, EventArgs e)
    {
        await Task.Delay(1200);
        Messages.ItemsSource = _comesEmpty ? Array.Empty<string>() : Inbox;
        (_comesEmpty, Refresher.IsRefreshing) = (false, false);
    }
    // /snippet:screenstate.base.code

    private void OnInvite(object? sender, EventArgs e) => _guests.Add($"{(_guests.Count % 3) switch { 0 => "Marina", 1 => "Rui", _ => "Teresa" }} na mesa {_guests.Count / 3 + 1}");

    private void OnRemoveGuests(object? sender, EventArgs e) => _guests.Clear();
}

[ShowcasePreview("screenstate.styled")]
public partial class ScreenStateStyledPreview : ContentView
{
    private readonly OrdersScreen _orders = new(new SampleServer(TimeProvider.System), TimeProvider.System);
    private readonly RateScreen _rates = new(new SampleServer(TimeProvider.System), TimeProvider.System);
    private readonly ArticlePages _pages = new(TimeProvider.System);
    // Um HttpClient só para o app inteiro: criar um por busca esgota as conexões do aparelho.
    private static readonly HttpClient s_http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly PackageScreen _packages = new(new NugetSearch(s_http).FindAsync, TimeProvider.System);
    private readonly TimingPanel _naive = new("Sem regra", LoadTimes.None), _careful = new("Com a regra", LoadTimes.Default);

    public ScreenStateStyledPreview()
    {
        InitializeComponent();
        (Orders.BindingContext, Rates.BindingContext, Pages.BindingContext, Packages.BindingContext) = (_orders, _rates, _pages, _packages);
        TimingArea.Add(_naive, 0);
        TimingArea.Add(_careful, 1);
        Loaded += OnFirstLoaded;
    }

    private void OnFirstLoaded(object? sender, EventArgs e)
    {
        Loaded -= OnFirstLoaded;
        _orders.LoadCommand.Execute(null);
        _rates.LoadCommand.Execute(null);
        _pages.LoadMoreCommand.Execute(null);
        OnPartsRestart(this, EventArgs.Empty);
    }

    // snippet:screenstate.styled.code
    private void OnReplyChanged(object? sender, int index)
    {
        _orders.Server.Reply = (Reply)index;
        OnReload(this, EventArgs.Empty);
    }

    private void OnReload(object? sender, EventArgs e)
    {
        _orders.Reset();
        _orders.LoadCommand.Execute(null);
    }

    private void OnFilter(object? sender, EventArgs e) => _orders.Filter = (OrderFilter)((Button)sender!).CommandParameter;

    private void OnTiming(object? sender, EventArgs e)
    {
        var seconds = double.Parse((string)((Button)sender!).CommandParameter, CultureInfo.InvariantCulture);
        _naive.Start(seconds);
        _careful.Start(seconds);
    }

    private void OnRatesFailToggled(object? sender, ToggledEventArgs e) => _rates.Server.Reply = e.Value ? Reply.Offline : Reply.Ok;

    private void OnRatesRetry(object? sender, EventArgs e)
    {
        RatesFail.IsToggled = false; // na vitrine, a segunda tentativa sempre dá certo
        _rates.LoadCommand.Execute(null);
    }

    // As três buscas começam juntas, e nenhuma espera pela outra.
    private void OnPartsRestart(object? sender, EventArgs e)
    {
        AccountPart[] parts =
        [
            new("Saldo", "R$ 1.250,00", 0.7, TimeProvider.System),
            new("Fatura", "R$ 384,10", 1.4, TimeProvider.System, failsFirst: true),
            new("Investimentos", "R$ 9.800,00", 2.6, TimeProvider.System),
        ];
        BindableLayout.SetItemsSource(Parts, parts);
        foreach (var part in parts) part.LoadCommand.Execute(null);
    }

    private void OnPagesRestart(object? sender, EventArgs e)
    {
        _pages.Restart();
        _pages.LoadMoreCommand.Execute(null);
    }
    // /snippet:screenstate.styled.code
}

[ShowcasePreview("screenstate.custom")]
public partial class ScreenStateCustomPreview : ContentView
{
    private static readonly ScreenState[] Scenes = [ScreenState.Loading, ScreenState.Ready, ScreenState.Empty, ScreenState.Failed, ScreenState.Offline];
    private readonly AutoRetry _retry;
    private CancellationTokenSource _leaving = new();
    private ScreenState _scene = ScreenState.Loading;
    private bool _isTripLoading = true;

    public ScreenStateCustomPreview()
    {
        _retry = new AutoRetry(TryAsync, TimeProvider.System);
        InitializeComponent();
        BindingContext = this;
        RetryCard.BindingContext = _retry;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public ScreenState Scene
    {
        get => _scene;
        private set { _scene = value; OnPropertyChanged(); }
    }

    public bool IsTripLoading
    {
        get => _isTripLoading;
        private set { _isTripLoading = value; OnPropertyChanged(); }
    }

    // snippet:screenstate.custom.code
    private void OnLoaded(object? sender, EventArgs e)
    {
        _leaving = new CancellationTokenSource();
        // A rede voltou de verdade: não faz sentido esperar o resto da contagem.
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
        OnSkeletonReload(this, EventArgs.Empty);
        if (NetDown.IsToggled) _ = WaitForNetworkAsync();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
        _leaving.Cancel();
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e)
    {
        if (e.NetworkAccess == NetworkAccess.Internet) _retry.TryNow();
        else _ = WaitForNetworkAsync();
    }

    private async Task WaitForNetworkAsync()
    {
        if (RetryCard.State is ScreenState.Offline) return; // já está contando
        RetryCard.State = ScreenState.Offline;
        await _retry.RunAsync(_leaving.Token);
        RetryCard.State = _leaving.IsCancellationRequested ? null : ScreenState.Ready;
    }

    private async Task<bool> TryAsync(CancellationToken token)
    {
        await Task.Delay(1100, token);
        return !NetDown.IsToggled && Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    }

    private void OnNetToggled(object? sender, ToggledEventArgs e)
    {
        if (e.Value) _ = WaitForNetworkAsync();
        else _retry.TryNow();
    }
    // /snippet:screenstate.custom.code

    private void OnSceneChanged(object? sender, int index) => Scene = Scenes[index];

    private async void OnSceneRetry(object? sender, EventArgs e)
    {
        SceneChoice.SelectedIndex = 0;
        Scene = ScreenState.Loading;
        await Task.Delay(2000);
        if (Scene != ScreenState.Loading || !IsLoaded) return; // escolheram outro no meio
        SceneChoice.SelectedIndex = 1;
        Scene = ScreenState.Ready;
    }

    private async void OnSkeletonReload(object? sender, EventArgs e)
    {
        IsTripLoading = true;
        await Task.Delay(2600);
        IsTripLoading = false;
    }
}

[ShowcasePreview("screenstate.toolkit")]
public partial class ScreenStateToolkitPreview : ContentView
{
    private bool _canSwap = true;

    public ScreenStateToolkitPreview()
    {
        InitializeComponent();
        BindingContext = this;
        Report.BindingContext = new ReportScreen(new SampleServer(TimeProvider.System) { Time = TimeSpan.FromSeconds(2) });
    }

    // snippet:screenstate.toolkit.code
    /// <summary>O StateContainer escreve aqui, e o comando pergunta de novo se os botões podem habilitar.</summary>
    public bool CanSwap
    {
        get => _canSwap;
        set { _canSwap = value; SwapCommand.NotifyCanExecuteChanged(); }
    }

    [RelayCommand(CanExecute = nameof(CanSwap))]
    private Task SwapAsync(string? state) => AnimationChoice.SelectedIndex switch
    {
        // Sem animação própria, a troca esmaece.
        0 => StateContainer.ChangeStateWithAnimation(AnimatedArea, state, CancellationToken.None),
        1 => StateContainer.ChangeStateWithAnimation(AnimatedArea, state,
            (view, _) => Task.WhenAll(view.TranslateToAsync(-60, 0, 160, Easing.CubicIn), view.FadeToAsync(0, 160)),
            async (view, _) =>
            {
                (view.TranslationX, view.Opacity) = (60, 0);
                await Task.WhenAll(view.TranslateToAsync(0, 0, 260, Easing.CubicOut), view.FadeToAsync(1, 260));
            }, CancellationToken.None),
        _ => StateContainer.ChangeStateWithAnimation(AnimatedArea, state,
            (view, _) => Task.WhenAll(view.ScaleToAsync(0.9, 140, Easing.CubicIn), view.FadeToAsync(0, 140)),
            async (view, _) =>
            {
                (view.Scale, view.Opacity) = (0.86, 0);
                await Task.WhenAll(view.ScaleToAsync(1, 300, Easing.CubicOut), view.FadeToAsync(1, 200));
            }, CancellationToken.None),
    };

    private async void OnLazyClicked(object? sender, EventArgs e)
    {
        if (StateContainer.GetCurrentState(LazyArea) == "Chart")
        {
            StateContainer.SetCurrentState(LazyArea, null);
            LazyButton.Text = "Mostrar o gráfico";
            return;
        }

        var watch = Stopwatch.StartNew();
        var first = !Chart.HasLazyViewLoaded;
        if (first) await Chart.LoadViewAsync(CancellationToken.None);
        StateContainer.SetCurrentState(LazyArea, "Chart");
        LazyStatus.Text = first ? $"Montado agora, em {watch.ElapsedMilliseconds} ms." : "Já estava montado: volta na hora.";
        LazyButton.Text = "Esconder";
    }
    // /snippet:screenstate.toolkit.code
}

[ShowcasePreview("screenstate.uranium")]
public partial class ScreenStateUraniumPreview : ContentView
{
    private readonly OrdersScreen _orders = new(new SampleServer(TimeProvider.System), TimeProvider.System);

    public ScreenStateUraniumPreview()
    {
        InitializeComponent();
        Orders.BindingContext = _orders;
        Loaded += (_, _) => { if (_orders.State == ScreenState.Waiting) _orders.LoadCommand.Execute(null); };
    }

    /// <summary>O valor verdadeiro, para comparar com um interruptor.</summary>
    public static object Yes { get; } = true;

    private void OnAsk(object? sender, EventArgs e)
    {
        _orders.Server.Reply = (Reply)((Button)sender!).CommandParameter;
        _orders.Reset();
        _orders.LoadCommand.Execute(null);
    }
}
