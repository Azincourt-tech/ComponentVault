using ComponentVault.App.Controls;
using ComponentVault.Core.Models;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Theming;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using Microsoft.Extensions.Logging;

namespace ComponentVault.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services, IThemeService theme, ILogger<App> logger)
    {
        InitializeComponent();
        _services = services;

#if ANDROID
        // Teclado: a janela encolhe em vez de subir inteira. Subindo, o campo ficava rente ao teclado,
        // a dica e a força da senha logo abaixo dele sumiam e o topo da página ia para baixo da barra de
        // status. As páginas reservam a área do teclado embaixo (SafeAreaEdges) e rolam até o campo.
        Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.Application.SetWindowSoftInputModeAdjust(
            this, Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific.WindowSoftInputModeAdjust.Resize);
#endif

        // Paleta inicial pelo tema do SO, antes de qualquer tela existir (sem piscar);
        // a preferência salva é aplicada logo em seguida.
        VaultThemeManager.Apply(PlatformAppTheme == AppTheme.Dark ? VaultPalette.Dark : VaultPalette.Light, followSystem: true);

        // Restaura o tema salvo sem segurar a abertura do app (I/O fora da UI thread).
        _ = RestoreThemeAsync(theme, logger);
    }

    // O Shell é resolvido aqui, e não no construtor: as páginas usam recursos do App.xaml,
    // que só existem depois do InitializeComponent acima.
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var shell = _services.GetRequiredService<AppShell>();
        var window = new Window(shell)
        {
            Title = "Component Gallery",
            MinimumWidth = 360,
            MinimumHeight = 560,
        };

#if WINDOWS
        // Barra de título transparente por cima da página: o fundo animado continua até o topo da
        // janela, em vez de ser cortado por uma faixa lisa. O título acompanha a paleta.
        var titleBar = new TitleBar { Title = "Component Gallery", HeightRequest = TitleBarOverlay.Height, BackgroundColor = Colors.Transparent };
        titleBar.SetThemeColor(TitleBar.ForegroundColorProperty, "InkSecondary");
        window.TitleBar = titleBar;
        TitleBarOverlay.Attach(window);
#endif
        TitleBarOverlay.SetVisible(OperatingSystem.IsWindows());
        AmbientPointer.Attach(window); // a luz do fundo segue o mouse; no Android, quem avisa é a MainActivity

        // Layout responsivo: as faixas de largura (Adaptive) acompanham o tamanho da janela.
        window.SizeChanged += (_, _) => Adaptive.Current.Update(window.Width);

        // Desenvolvimento e capturas: abre a janela num tamanho de teste, ex.: "390x844" (celular).
        var size = Environment.GetEnvironmentVariable("COMPONENTVAULT_SIZE")?.Split('x');
        if (size is [var w, var h] && double.TryParse(w, out var width) && double.TryParse(h, out var height))
        {
            window.Width = width;
            window.Height = height;
        }

        // Favoritos e vistos, só depois da primeira tela: antes dela, o banco é do tema, que muda o que se vê.
        shell.Loaded += OnShellLoaded;

        // Link profundo para desenvolvimento e capturas automatizadas, ex.:
        // COMPONENTVAULT_START="catalog" ou "catalog/component?id=button&variant=button.styled".
        var start = Environment.GetEnvironmentVariable("COMPONENTVAULT_START");
        if (!string.IsNullOrWhiteSpace(start))
        {
            shell.Loaded += async (_, _) => await shell.GoToAsync(start);
        }

        return window;
    }

    private void OnShellLoaded(object? sender, EventArgs e)
    {
        if (sender is not Shell shell) return;
        shell.Loaded -= OnShellLoaded;
        // Pela fila da tela: a leitura começa atrás do primeiro quadro, e o aviso dela volta para esta thread.
        shell.Dispatcher.Dispatch(() =>
        {
            _ = _services.GetRequiredService<IComponentShelf>().InitializeAsync();
            _ = _services.GetRequiredService<UpdateViewModel>().StartAsync(); // uma vez por dia, e bem depois da tela pronta
        });
    }

    private static async Task RestoreThemeAsync(IThemeService theme, ILogger logger)
    {
        try
        {
            await theme.InitializeAsync();

            // Desenvolvimento/capturas: força um tema nesta execução, sem salvar a preferência.
            // Passa pelo serviço para o seletor de tema marcar o tema certo.
            var forced = Environment.GetEnvironmentVariable("COMPONENTVAULT_THEME");
            if (Enum.TryParse<AppThemePreference>(forced, ignoreCase: true, out var preference)
                && preference != AppThemePreference.System)
            {
                theme.Preview(preference);
            }
        }
        catch (Exception ex)
        {
            // Sem preferência salva o app segue no tema do sistema; não vale derrubar a abertura.
            logger.LogWarning(ex, "Não foi possível restaurar o tema salvo.");
        }
    }
}
