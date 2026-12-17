using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

/// <summary>
/// Esmaecimento atrás da barra inferior do celular: o conteúdo rola por baixo dela e some na cor do
/// fundo, em vez de aparecer cortado em volta da barra. Só na faixa compacta.
/// </summary>
public sealed class DockScrim : Grid
{
    public DockScrim()
    {
        InputTransparent = true;
        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            ThemeColors.PaletteChanged += OnPaletteChanged;
            Paint();
        };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Paint();

    // O pincel é desta instância: um Brush só pode ter um pai no MAUI.
    private void Paint()
    {
        var ground = ThemeColors.Resolve("Ground", Colors.Black);
        Background = new LinearGradientBrush(
            [new GradientStop(ground.WithAlpha(0), 0), new GradientStop(ground.WithAlpha(0.8f), 0.45f), new GradientStop(ground, 1)],
            new Point(0, 0), new Point(0, 1));
    }
}
