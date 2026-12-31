using System.Text.RegularExpressions;
using Syncfusion.Maui.Toolkit.Themes;

namespace ComponentVault.Lib.Theming;

/// <summary>
/// Traduz o tema da Syncfusion para a paleta do app. Ele traz mais de 600 cores, uma por estado de cada controle, tiradas
/// de poucas famílias do Material 3: o roxo principal, os cinzas arroxeados do texto e das linhas, os fundos. Trocar chave
/// por chave deixava escapar alguma, e o botão ficava lilás ao ser clicado. Aqui, cada família vira a cor que tem o mesmo
/// papel na nossa paleta. As chaves que o Colors.xaml e as paletas definem continuam valendo por cima.
/// </summary>
internal static partial class SyncfusionColors
{
    // A família de cada chave é a cor dela no tema escuro da biblioteca: no claro, papéis diferentes usam a mesma cor.
    private static readonly Dictionary<string, (string Key, float Alpha)> s_families = new(StringComparer.OrdinalIgnoreCase)
    {
        ["#FFE6E1E5"] = ("Ink", 1),
        ["#FFE8DEF8"] = ("Ink", 1),
        ["#61E6E1E5"] = ("Ink", 0.38f),
        ["#1FE6E1E5"] = ("Ink", 0.12f),
        ["#14E6E1E5"] = ("Ink", 0.08f),
        ["#0AE6E1E5"] = ("Ink", 0.04f),
        ["#FFCAC4D0"] = ("InkSecondary", 1),
        ["#1FCAC4D0"] = ("Ink", 0.12f),
        ["#14CAC4D0"] = ("Ink", 0.08f),
        ["#29CAC4D0"] = ("Ink", 0.16f),
        ["#FF938F99"] = ("HairlineStrong", 1),
        ["#FF49454F"] = ("Hairline", 1), // linhas; os fundos e as trilhas, que usam a mesma, estão em Find
        ["#FF36323B"] = ("Hairline", 1),
        ["#FF56515B"] = ("SurfaceHover", 1),
        ["#FF25232A"] = ("SurfaceOpaque", 1),
        ["#FF302D38"] = ("SurfaceOpaque", 1),
        ["#FF322E3A"] = ("SurfaceAlt", 1),
        ["#FF4A4458"] = ("AccentTint", -1),
        ["#FF575065"] = ("AccentTint", -1),
        ["#FF5D566B"] = ("AccentTint", -1),
        ["#FFD0BCFF"] = ("Accent", 1), // fundos e contornos; em texto e ícone, AccentText
        ["#FF381E72"] = ("OnAccent", 1),
        ["#FFC4AFF4"] = ("AccentHover", 1),
        ["#FFBEA9EE"] = ("AccentHover", 1),
        ["#14D0BCFF"] = ("Accent", 0.08f),
        ["#1FD0BCFF"] = ("Accent", 0.12f),
        ["#80D0BCFF"] = ("Accent", 0.5f),
        ["#FFF2B8B5"] = ("DangerText", 1),
        ["#FF9DD67E"] = ("SuccessText", 1),
        ["#FFFFB77F"] = ("WarningText", 1),
    };

    // Fundos que a biblioteca pinta com a cor da página dela: dentro dos nossos cards, viravam um retângulo escuro.
    private static readonly HashSet<string> s_clear =
        ["SfShimmerNormalBackground", "SfCircularProgressBarBackground", "SfLinearProgressBarBackground", "SfSegmentedControlNormalBackground"];

    // Estados que vencem as cores escritas no controle, e por isso valem para todos: quem quiser outra põe a chave nos
    // próprios Resources (veja o ButtonSyncfusionPreview e o ChipsSyncfusionPreview).
    private static readonly Dictionary<string, string> s_states = new()
    {
        // O botão não sabe se é cheio ou só contorno. Um fundo discreto serve aos dois.
        ["SfButtonHoverBackground"] = "SurfaceHover",
        ["SfButtonHoverStroke"] = "HairlineStrong",
        ["SfButtonHoverTextColor"] = "Ink",
        ["SfButtonPressedBackground"] = "SurfaceHover",
        ["SfButtonPressedStroke"] = "HairlineStrong",
        ["SfButtonPressedTextColor"] = "Ink",
        // Depois do primeiro toque, o grupo de chips troca as cores dele por estas.
        ["SfChipGroupNormalBackground"] = "Surface",
        ["SfChipGroupNormalTextColor"] = "InkSecondary",
        ["SfChipGroupNormalStroke"] = "HairlineStrong",
        ["SfChipGroupPressedStroke"] = "HairlineStrong",
        ["SfChipGroupNormalSelectionBackground"] = "AccentTint",
        ["SfChipGroupNormalSelectedTextColor"] = "AccentText",
        ["SfChipGroupNormalSelectionIndicatorColor"] = "AccentText",
        ["SfChipGroupNormalClearButtonIconColor"] = "InkTertiary",
    };

    private static Dictionary<string, (string Key, float Alpha)>? s_known;

    /// <summary>Repinta <paramref name="theme"/>. As cores saem de <paramref name="palette"/> e, as que não mudam com o tema, do app.</summary>
    public static void Repaint(SyncfusionThemeResourceDictionary theme, ResourceDictionary palette)
    {
        s_known ??= Sort();
        foreach (var dictionary in All(theme))
        {
            foreach (var key in dictionary.Keys.Where(s_known.ContainsKey).ToArray())
            {
                if (s_clear.Contains(key)) dictionary[key] = Colors.Transparent;
                // O foco fica no botão depois do clique: com cor própria, ele parecia ligado. Sem a chave, continua como estava.
                else if (key.StartsWith("SfButtonFocused", StringComparison.Ordinal)) dictionary.Remove(key);
                else if (ColorOf(palette, s_known[key]) is { } color) dictionary[key] = color;
            }
        }
    }

    // A primeira vez passa pelo tema escuro, e o resultado fica: a família de uma chave não muda.
    private static Dictionary<string, (string Key, float Alpha)> Sort()
    {
        var known = new Dictionary<string, (string Key, float Alpha)>();
        foreach (var dictionary in All(new SyncfusionThemeResourceDictionary { VisualTheme = SfVisuals.MaterialDark }))
        {
            foreach (var (key, value) in dictionary)
            {
                // Os gráficos têm cores próprias, uma por série, e textos sobre elas.
                if (value is Color color && !key.Contains("Chart", StringComparison.Ordinal) && Find(key, color.ToArgbHex(includeAlpha: true)) is { } found) known[key] = found;
            }
        }
        return known;
    }

    private static (string Key, float Alpha)? Find(string key, string argb)
    {
        if (s_states.TryGetValue(key, out var own)) return (own, 1);
        if (s_clear.Contains(key)) return ("Surface", 0);
        if (!s_families.TryGetValue(argb, out var family)) return null;
        return family.Key switch
        {
            "Accent" when family.Alpha == 1 && Written().IsMatch(key) => ("AccentText", 1),
            "Hairline" when Filled().IsMatch(key) => ("SurfaceAlt", 1),
            _ => family,
        };
    }

    private static Color? ColorOf(ResourceDictionary palette, (string Key, float Alpha) role)
    {
        if (!palette.TryGetValue(role.Key, out var value) && Application.Current?.Resources.TryGetValue(role.Key, out value) != true) return null;
        return value is not Color color ? null : role.Alpha is 1 or < 0 ? color : color.WithAlpha(role.Alpha);
    }

    private static IEnumerable<ResourceDictionary> All(ResourceDictionary dictionary) =>
        dictionary.MergedDictionaries.SelectMany(All).Append(dictionary);

    [GeneratedRegex("(TextColor|Foreground|IconColor|ArrowColor|IndicatorColor)[A-Za-z]*$")]
    private static partial Regex Written();

    [GeneratedRegex("(Background|TrackColor)[A-Za-z0-9]*$")]
    private static partial Regex Filled();
}
