using ComponentVault.Lib.Resources.Theme;
using Syncfusion.Maui.Toolkit.Themes;

namespace ComponentVault.Lib.Theming;

public enum VaultPalette
{
    Light,
    Dark,
    Glass,
}

/// <summary>
/// Troca a paleta ativa em tempo de execução. O MAUI só conhece claro/escuro (AppThemeBinding);
/// para ter um terceiro tema, as cores vêm de um dicionário trocável consumido por DynamicResource.
/// </summary>
public static class VaultThemeManager
{
    public static VaultPalette Current { get; private set; } = VaultPalette.Light;

    /// <param name="palette">Paleta a aplicar.</param>
    /// <param name="followSystem">
    /// Verdadeiro quando o usuário escolheu "Sistema": a paleta acompanha o SO e o tema nativo
    /// fica sem preferência (Unspecified).
    /// </param>
    public static void Apply(VaultPalette palette, bool followSystem = false)
    {
        if (Application.Current is not { } app) return;

        // Controles nativos (Switch, Picker, barra de título) seguem claro/escuro;
        // o Vidro é um tema escuro.
        var native = followSystem
            ? AppTheme.Unspecified
            : palette == VaultPalette.Light ? AppTheme.Light : AppTheme.Dark;

        var merged = app.Resources.MergedDictionaries;

        // A paleta pedida já está no ar. Acontece em toda abertura: a do sistema entra antes da primeira
        // tela, e a preferência salva costuma ser a mesma. Refazer os dicionários recalcularia todos os
        // recursos com a Home já montada.
        if (palette == Current && merged.Any(IsPalette))
        {
            if (app.UserAppTheme == native) return;
            app.UserAppTheme = native;
            ThemeColors.RaisePaletteChanged(palette == VaultPalette.Light ? AppTheme.Light : AppTheme.Dark);
            return;
        }

        foreach (var old in merged.Where(IsPalette).ToArray()) merged.Remove(old);
        var colors = Create(palette);
        merged.Add(colors);

        // Tema dos controles do Syncfusion Toolkit: claro no Pérola, escuro no Escuro e no Vidro (sem isto,
        // a lib usa sempre o claro e o texto some nos temas escuros), repintado com a nossa paleta. Entra no
        // início da lista para as nossas chaves (as Primary* do Colors.xaml) continuarem valendo por cima das dele.
        // MergedDictionaries não tem Insert: refaz a lista com o do Syncfusion primeiro.
        var ours = merged.Where(d => d is not SyncfusionThemeResourceDictionary).ToArray();
        var library = new SyncfusionThemeResourceDictionary
        {
            VisualTheme = palette == VaultPalette.Light ? SfVisuals.MaterialLight : SfVisuals.MaterialDark,
        };
        SyncfusionColors.Repaint(library, colors);
        merged.Clear();
        merged.Add(library);
        foreach (var dictionary in ours) merged.Add(dictionary);

        app.UserAppTheme = native;
        Current = palette;
        ThemeColors.RaisePaletteChanged(palette == VaultPalette.Light ? AppTheme.Light : AppTheme.Dark);
    }

    private static bool IsPalette(ResourceDictionary dictionary) =>
        dictionary is LightPalette or DarkPalette or GlassPalette;

    private static ResourceDictionary Create(VaultPalette palette) => palette switch
    {
        VaultPalette.Dark => new DarkPalette(),
        VaultPalette.Glass => new GlassPalette(),
        _ => new LightPalette(),
    };
}
