using Android.App;
using Android.Graphics.Drawables;
using AndroidX.Core.View;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Platform;

namespace ComponentVault.App;

/// <summary>
/// Hora, ícones e barra de gestos do Android na cor que contrasta com a paleta: escuros no Claro,
/// claros no Escuro e no Vidro. A página desenha por baixo dessas barras (edge-to-edge), e o MAUI
/// deixava os ícones sempre brancos, invisíveis no Claro.
/// </summary>
internal sealed class SystemBars : IDisposable
{
    private readonly Activity _activity;

    public SystemBars(Activity activity)
    {
        _activity = activity;
        ThemeColors.PaletteChanged += OnPaletteChanged;
        Apply();
    }

    public void Apply()
    {
        if (_activity.Window is not { DecorView: { } decor } window) return;

        // Fundo da janela na cor da página: é o que aparece entre uma tela e outra, enquanto a nova
        // não desenhou. O padrão do tema é branco, e virava um clarão no Escuro e no Vidro.
        window.SetBackgroundDrawable(new ColorDrawable(ThemeColors.Resolve("Ground", Colors.Black).ToPlatform()));

        // Depois da passada atual: a troca de tema do AppCompat também mexe nestas flags.
        decor.Post(() =>
        {
            if (WindowCompat.GetInsetsController(window, decor) is not { } bars) return;
            var light = VaultThemeManager.Current == VaultPalette.Light;
            bars.AppearanceLightStatusBars = light;
            bars.AppearanceLightNavigationBars = light;
        });
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Apply();

    public void Dispose() => ThemeColors.PaletteChanged -= OnPaletteChanged;
}
