using System.Globalization;
using CommunityToolkit.Maui;
using ComponentVault.App.Hosting;
using ComponentVault.Lib.Hosting;
using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace ComponentVault.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        UsePortuguese();

        var builder = MauiApp.CreateBuilder();
        // As bibliotecas ficam aqui, e não num arquivo à parte: o CommunityToolkit só compila quando as chamadas dele
        // vêm na mesma cadeia do UseMauiApp.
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
        builder.ConfigureMauiHandlers(handlers => handlers
            .AddHandler<Controls.GestureScrollView, GestureScrollViewHandler>()
            .AddHandler<Controls.EdgeFade, EdgeFadeHandler>()
            .AddHandler<Controls.NativeLook, NativeLookHandler>());
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services
            .AddCoreServices()
            .AddPlatformServices()
            .AddScreens();

        return builder.Build();
    }

    // Todo o texto do app é em português: datas, meses e números seguem o pt-BR mesmo num aparelho em outro idioma
    // (o calendário mostrava "December" ao lado de rótulos em português). Quando vier a localização (.resx, pt-BR e
    // en-US), a cultura passa a acompanhar o idioma escolhido.
    private static void UsePortuguese()
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture;
    }
}
