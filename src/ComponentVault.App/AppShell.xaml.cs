using ComponentVault.App.Views.About;
using ComponentVault.App.Views.Catalog;
using ComponentVault.App.Views.Detail;
using ComponentVault.Core.Navigation;

namespace ComponentVault.App;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Rotas empilhadas sobre a Home (ADR-004). Parâmetros chegam via IQueryAttributable.
        Routing.RegisterRoute(Routes.Catalog, typeof(CatalogPage));
        Routing.RegisterRoute(Routes.ComponentDetail, typeof(ComponentDetailPage));
        Routing.RegisterRoute(Routes.About, typeof(AboutPage));
        Routing.RegisterRoute(Routes.License, typeof(LicensePage));
    }

#if ANDROID
    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);
        if (CurrentPage is not { } page) return;
        if (page.IsLoaded) QuietFrames(page);
        else page.Loaded += OnPageLoaded;
    }

    private static void OnPageLoaded(object? sender, EventArgs e)
    {
        var page = (Page)sender!;
        page.Loaded -= OnPageLoaded;
        QuietFrames(page);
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
