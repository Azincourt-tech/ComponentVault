using CommunityToolkit.Maui;
using ComponentVault.App.Services;
using ComponentVault.App.Views.About;
using ComponentVault.App.Views.Catalog;
using ComponentVault.App.Views.Detail;
using ComponentVault.App.Views.Home;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Services.Highlighting;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.Services.Preferences;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Snippets;
using ComponentVault.Core.Services.Storage;
using ComponentVault.Core.Services.Theming;
using ComponentVault.Core.Services.Updates;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Hosting;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace ComponentVault.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // Todo o texto do app é em português: datas, meses e números seguem o pt-BR mesmo num aparelho em
        // outro idioma (o calendário mostrava "December" ao lado de rótulos em português). Quando vier a
        // localização (.resx, pt-BR e en-US), a cultura passa a acompanhar o idioma escolhido.
        var culture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
        System.Globalization.CultureInfo.CurrentCulture = culture;
        System.Globalization.CultureInfo.CurrentUICulture = culture;

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            // Players de vídeo e áudio. Sem o serviço em primeiro plano do Android: a mídia toca só com o
            // app aberto, sem notificação nem permissões a mais. TextureView no Android: o SurfaceView
            // padrão fica atrás da janela e não aparecia dentro das molduras arredondadas (via-se o fundo).
            .UseMauiCommunityToolkitMediaElement(false, options =>
                options.SetDefaultAndroidViewType(CommunityToolkit.Maui.Core.AndroidViewType.TextureView))
            // Câmera ao vivo (CameraView). Não abre nada aqui: só registra o controle.
            .UseMauiCommunityToolkitCamera()
            // Leitor e gerador de códigos do ZXing.Net.Maui. Também só registra os controles.
            .UseBarcodeReader()
            .UseVaultDesignSystem();

#if ANDROID
        builder.ConfigureMauiHandlers(handlers =>
            handlers.AddHandler<Controls.GestureScrollView, GestureScrollViewHandler>());
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var services = builder.Services;

        // Core: serviços sem dependência de MAUI
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IComponentMetadataService, ComponentMetadataService>();
        services.AddSingleton<ISnippetSource, EmbeddedSnippetSource>();
        services.AddSingleton<ISnippetRepository, SnippetRepository>();
        services.AddSingleton<ISyntaxHighlighter, ColorCodeHighlighter>();
        services.AddSingleton<AppDatabase>();
        services.AddSingleton<IPreferenceStore, SqlitePreferenceStore>();
        services.AddSingleton<IShelfStore, SqliteShelfStore>();
        services.AddSingleton<IComponentShelf, ComponentShelf>();
        services.AddSingleton<IThemeService, ThemeService>();

        // Implementações MAUI das abstrações do Core
        services.AddSingleton<IAppPaths, MauiAppPaths>();
        services.AddSingleton<IThemeApplier, MauiThemeApplier>();
        services.AddSingleton<IClipboardService, MauiClipboardService>();
        services.AddSingleton<IFileExportService, MauiFileExportService>();
        services.AddSingleton<IAppInfoService, MauiAppInfoService>();
        services.AddSingleton<ILinkService, MauiLinkService>();
        services.AddSingleton<INavigationService, ShellNavigationService>();
#if ANDROID && !STORE
        services.AddSingleton<IUpdateInstaller, AndroidUpdateInstaller>();
#else
        services.AddSingleton<IUpdateInstaller, ManualUpdateInstaller>();
#endif
        services.AddSingleton(_ => CreateUpdateFeed());

        // ViewModels e páginas. A ViewModel do catálogo é singleton para manter busca e filtro ao voltar;
        // a página é nova a cada vez, porque agora é empilhada (uma página não pode entrar duas vezes na pilha).
        services.AddSingleton<AppearanceViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddSingleton<CatalogViewModel>();
        services.AddSingleton<UpdateViewModel>();
        services.AddTransient<ComponentDetailViewModel>();
        services.AddTransient<AboutViewModel>();
        services.AddTransient<LicenseViewModel>();

        services.AddSingleton<AppShell>();
        services.AddTransient<HomePage>();
        services.AddTransient<CatalogPage>();
        services.AddTransient<ComponentDetailPage>();
        services.AddTransient<AboutPage>();
        services.AddTransient<LicensePage>();

        return builder.Build();
    }

    private static UpdateFeed CreateUpdateFeed()
    {
#if TEST_UPDATE_FEED
        // Só nos builds de teste. O leitor em C# puro aceita o http local, que o do Android recusa.
        var address = System.Reflection.CustomAttributeExtensions.GetCustomAttributes<System.Reflection.AssemblyMetadataAttribute>(typeof(MauiProgram).Assembly)
            .First(a => a.Key == "TestUpdateFeed").Value!;
        return new UpdateFeed(new HttpClient(new SocketsHttpHandler()), new Uri(address));
#else
        return new UpdateFeed(new HttpClient(), new Uri(UpdateFeed.Latest));
#endif
    }
}
