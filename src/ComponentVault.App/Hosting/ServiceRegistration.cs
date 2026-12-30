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

namespace ComponentVault.App.Hosting;

/// <summary>
/// O que o app injeta, um método por assunto. Serviço, ViewModel ou página nova entra aqui; o <see cref="MauiProgram"/>
/// só chama os métodos.
/// </summary>
internal static class ServiceRegistration
{
    /// <summary>Serviços do Core, sem dependência de MAUI.</summary>
    public static IServiceCollection AddCoreServices(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddSingleton<IComponentMetadataService, ComponentMetadataService>()
        .AddSingleton<ISnippetSource, EmbeddedSnippetSource>()
        .AddSingleton<ISnippetRepository, SnippetRepository>()
        .AddSingleton<ISyntaxHighlighter, ColorCodeHighlighter>()
        .AddSingleton<AppDatabase>()
        .AddSingleton<IPreferenceStore, SqlitePreferenceStore>()
        .AddSingleton<IShelfStore, SqliteShelfStore>()
        .AddSingleton<IComponentShelf, ComponentShelf>()
        .AddSingleton<IThemeService, ThemeService>();

    /// <summary>O que o Core pede e só o MAUI, ou o sistema, sabe fazer.</summary>
    public static IServiceCollection AddPlatformServices(this IServiceCollection services) => services
        .AddSingleton<IAppPaths, MauiAppPaths>()
        .AddSingleton<IThemeApplier, MauiThemeApplier>()
        .AddSingleton<IClipboardService, MauiClipboardService>()
        .AddSingleton<IFileExportService, MauiFileExportService>()
        .AddSingleton<IAppInfoService, MauiAppInfoService>()
        .AddSingleton<ILinkService, MauiLinkService>()
        .AddSingleton<INavigationService, ShellNavigationService>()
#if ANDROID && !STORE
        .AddSingleton<IUpdateInstaller, AndroidUpdateInstaller>()
#else
        .AddSingleton<IUpdateInstaller, ManualUpdateInstaller>()
#endif
        .AddSingleton(_ => CreateUpdateFeed());

    /// <summary>
    /// A ViewModel do catálogo é uma só, para manter a busca e o filtro ao voltar. A página é nova a cada vez, porque é
    /// empilhada: a mesma não pode entrar duas vezes na pilha.
    /// </summary>
    public static IServiceCollection AddScreens(this IServiceCollection services) => services
        .AddSingleton<AppearanceViewModel>()
        .AddSingleton<CatalogViewModel>()
        .AddSingleton<SidePanelViewModel>()
        .AddSingleton<UpdateViewModel>()
        .AddTransient<HomeViewModel>()
        .AddTransient<ComponentDetailViewModel>()
        .AddTransient<AboutViewModel>()
        .AddTransient<LicenseViewModel>()
        .AddSingleton<AppShell>()
        .AddTransient<HomePage>()
        .AddTransient<CatalogPage>()
        .AddTransient<ComponentDetailPage>()
        .AddTransient<AboutPage>()
        .AddTransient<LicensePage>();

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
