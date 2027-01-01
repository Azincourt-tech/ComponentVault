using ComponentVault.App.Controls;
using ComponentVault.App.Views.About;
using ComponentVault.App.Views.Catalog;
using ComponentVault.App.Views.Detail;
using ComponentVault.Core.Navigation;
using ComponentVault.Lib.Theming;
using ComponentVault.Core.ViewModels;

namespace ComponentVault.App;

public partial class AppShell : Shell
{
    private readonly SidePanelViewModel _places;
    private readonly CatalogViewModel _catalog;
    private readonly SidePanel? _panel;

    public AppShell(SidePanelViewModel places, CatalogViewModel catalog, AppearanceViewModel appearance)
    {
        InitializeComponent();
        (_places, _catalog) = (places, catalog);

        // Só no Windows, e só com a janela mais larga que um celular (FitPanel).
        if (OperatingSystem.IsWindows())
        {
            // Dentro de outro Grid, o painel mede sempre a mesma largura: senão, tudo nele se media de novo a cada passo da
            // abertura.
            _panel = new SidePanel(places, appearance);
            FlyoutContent = new Grid { Children = { _panel } };
            // As ViewModels vivem o app inteiro, como o Shell.
            catalog.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(CatalogViewModel.ShowsFavorites)) MarkPlace();
            };
        }

        // Rotas empilhadas sobre a Home (ADR-004). Parâmetros chegam via IQueryAttributable.
        Routing.RegisterRoute(Routes.Catalog, typeof(CatalogPage));
        Routing.RegisterRoute(Routes.ComponentDetail, typeof(ComponentDetailPage));
        Routing.RegisterRoute(Routes.About, typeof(AboutPage));
        Routing.RegisterRoute(Routes.License, typeof(LicensePage));
    }

    /// <summary>A página à vista mudou, ou o componente dentro dela.</summary>
    public event EventHandler? PlaceChanged;

    public bool CanGoBack => Navigation.NavigationStack.Count > 1 || CurrentPage is ComponentDetailPage { CanGoBack: true };

    /// <summary>Modo Apresentar: a tela inteira é do componente, sem painel.</summary>
    public bool IsPresenting
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            ShowPanel();
            PlaceChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Diz ao painel lateral onde a pessoa está.</summary>
    public void MarkPlace()
    {
        if (_panel is not null)
        {
            var (place, component) = CurrentPage switch
            {
                ComponentDetailPage page => (PanelPlace.Component, page.ComponentId),
                CatalogPage => (_catalog.ShowsFavorites ? PanelPlace.Favorites : PanelPlace.Catalog, null),
                AboutPage or LicensePage => (PanelPlace.About, null),
                _ => (PanelPlace.Home, null),
            };
            _places.MoveTo(place, component);
        }
        PlaceChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Quanto o painel ocupa da janela; zero sem ele. Enquanto ele abre ou fecha, já é a largura do fim.</summary>
    public double PanelWidth { get; private set; }

    /// <summary>Quanto do painel está aberto agora: 0 só com os ícones, 1 com os nomes. Tudo o que se mexe sai daqui.</summary>
    public double PanelOpen { get; private set; }

    /// <summary>A beira do painel andou.</summary>
    public event EventHandler? PanelSlid;

    /// <summary>
    /// Painel só com ícones, expandido ou nenhum, conforme a escolha da pessoa e a largura da janela. Quando a escolha
    /// acabou de mudar (<paramref name="slides"/>), ele desliza até lá; quando a janela muda de tamanho, vai direto.
    /// </summary>
    /// <param name="settled">Chamado quando o painel chega ao lugar.</param>
    public void FitPanel(double window, bool slides = false, Action? settled = null)
    {
        if (_panel is null) return;
        PanelWidth = SidePanel.WidthFor(window, _places.IsWide);
        _panel.CanWiden = SidePanel.FitsWide(window);
        var open = PanelWidth == SidePanel.WideWidth ? 1d : 0;
        if (open == 0) _panel.Tidy();

        this.AbortAnimation(nameof(PanelOpen));
        ShowPanel();
        if (slides && FlyoutBehavior == FlyoutBehavior.Locked && !ReducedMotion.IsOn)
        {
            new Animation(PlacePanel, PanelOpen, open, Easing.CubicOut)
                .Commit(this, nameof(PanelOpen), length: 260, finished: (_, aborted) => { if (!aborted) Arrive(); });
        }
        else
        {
            Arrive();
        }

        void Arrive()
        {
            PlacePanel(open);
            settled?.Invoke();
        }
    }

    private void PlacePanel(double open)
    {
        PanelOpen = open;
        _panel!.Slide(open);
        if (PanelWidth > 0) FlyoutWidth = SidePanel.WidthAt(open);
        PanelSlid?.Invoke(this, EventArgs.Empty);
    }

#if WINDOWS
    /// <summary>Ctrl F: a busca do painel ou, sem lugar para ela, a do Catálogo.</summary>
    public void FocusSearch()
    {
        if (_panel is { IsNarrow: false } panel && FlyoutBehavior == FlyoutBehavior.Locked) panel.FocusSearch();
        else _places.SearchCatalogCommand.Execute(null);
    }
#endif

    private void ShowPanel()
    {
        if (_panel is null) return;
        var behavior = PanelWidth > 0 && !IsPresenting ? FlyoutBehavior.Locked : FlyoutBehavior.Disabled;
        if (FlyoutBehavior != behavior) FlyoutBehavior = behavior;
    }

    protected override void OnNavigating(ShellNavigatingEventArgs args)
    {
        base.OnNavigating(args);
        if (CurrentPage is { } page) Accessible.Leave(page);
    }

    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);
        MarkPlace();
#if ANDROID
        if (CurrentPage is not { } page) return;
        if (page.IsLoaded) Settle(page);
        else page.Loaded += OnPageLoaded;
#endif
    }

#if ANDROID
    private static void OnPageLoaded(object? sender, EventArgs e)
    {
        var page = (Page)sender!;
        page.Loaded -= OnPageLoaded;
        Settle(page);
    }

    private static void Settle(Page page)
    {
        QuietFrames(page);
        Accessible.Arrive(page);
        MemoryCare.Tidy();
    }

    // Com teclado físico ou leitor de mesa, o foco pode cair numa das molduras que o Shell põe em volta da página, do
    // tamanho da tela: o Android pintaria o realce de foco dela por cima do app inteiro, como um véu. Aparecia ao
    // apertar uma tecla durante a abertura. Campos e botões mantêm o seu.
    private static void QuietFrames(Page page)
    {
        for (var frame = page.Handler?.PlatformView as Android.Views.View; frame is not null; frame = frame.Parent as Android.Views.View)
            frame.DefaultFocusHighlightEnabled = false;
    }
#endif
}
