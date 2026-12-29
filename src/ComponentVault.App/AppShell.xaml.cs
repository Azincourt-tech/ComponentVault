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
    // Com teclado físico ou leitor de mesa, o foco pode cair na moldura do Shell, que ocupa a tela toda: o
    // Android pintaria o realce de foco dele por cima do app inteiro, como um véu. Campos e botões mantêm o seu.
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.PlatformView is Android.Views.View frame) frame.DefaultFocusHighlightEnabled = false;
    }
#endif
}
