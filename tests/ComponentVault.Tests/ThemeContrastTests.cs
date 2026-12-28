using ComponentVault.Lib.Controls;
using ComponentVault.Tests.Fakes;

namespace ComponentVault.Tests;

/// <summary>
/// Contraste do texto com a luz viva do fundo. A luz anda, muda de cor por categoria e pende para o dedo: aqui conta
/// sempre o pior ponto de todos, no celular e na janela larga.
/// </summary>
public class ThemeContrastTests
{
    private const double Minimum = 4.5; // WCAG AA, texto normal

    private static readonly string[] s_text = ["Ink", "InkSecondary", "InkTertiary", "AccentText", "SuccessText", "WarningText", "DangerText"];

    private static readonly string[] s_syntax =
        ["SyntaxPlain", "SyntaxKeyword", "SyntaxType", "SyntaxString", "SyntaxNumber", "SyntaxComment", "SyntaxElement", "SyntaxAttribute", "SyntaxPunctuation"];

    // Tudo em que o app escreve: direto no fundo e nas superfícies, uma sobre a outra.
    private static readonly string[][] s_places =
    [
        [],
        ["CardFill"], ["CardFill", "SurfaceAlt"], ["CardFill", "SurfaceRaised"], ["CardFill", "SurfaceHover"], ["CardFill", "FieldFill"],
        ["Surface"], ["SurfaceAlt"], ["SurfaceRaised"], ["SurfaceHover"], ["FieldFill"], ["SurfaceOpaque"],
    ];

    // Fundos de estado: levam a tinta comum e o texto do próprio estado.
    private static readonly (string Tint, string Text)[] s_states =
        [("AccentTint", "AccentText"), ("SuccessTint", "SuccessText"), ("WarningTint", "WarningText"), ("DangerTint", "DangerText"), ("InfoTint", "Ink")];

    private static ThemeLight Load(string name) =>
        new(Path.Combine(Root(), "src", "ComponentVault.Lib", "Resources", "Theme", name + "Palette.xaml"));

    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", ".."));

    // Percorrer a luz inteira leva um tempo: cada paleta é calculada uma vez.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Lazy<ThemeLight.Rgba>> s_worst = [];

    private static ThemeLight.Rgba Worst(string name) => s_worst.GetOrAdd(name, n => new(() => Worst(Load(n), n == "Glass" ? AmbientScene.GlassMotion : AmbientScene.MetalMotion))).Value;

    private static ThemeLight.Rgba Worst(ThemeLight theme, double intensity)
    {
        var (phone, wide) = (theme.WorstGround(intensity, 412, 860), theme.WorstGround(intensity, 1280, 800));
        return theme.IsLight == phone.Luminance < wide.Luminance ? phone : wide;
    }

    [Fact]
    public void No_vidro_todo_texto_se_le_onde_a_luz_estiver()
    {
        var glass = Load("Glass");
        var ground = Worst("Glass");

        var pairs = s_places.Select(place => (Place: place, Text: place is ["CardFill", "SurfaceAlt"] ? [.. s_text, .. s_syntax] : s_text))
            .Concat(from state in s_states from under in new[] { "CardFill", "Surface" } select (Place: new[] { under, state.Tint }, Text: new[] { "Ink", "InkSecondary", state.Text }));
        var failures =
            from pair in pairs
            let place = pair.Place
            let back = glass.Stack(ground, place)
            from key in pair.Text
            let contrast = glass[key].On(back)
            where contrast < Minimum
            select $"{key} sobre fundo{string.Concat(place.Select(p => " + " + p))}: {contrast:0.00}:1 ({back})";

        Assert.True(!failures.Any(), $"Pior fundo: {ground}\n" + string.Join('\n', failures));
    }

    // No Claro e no Escuro, o texto terciário direto no fundo ainda não chega a 4,5:1 onde as manchas se cruzam.
    // Enquanto isso não é resolvido, não pode piorar.
    [Theory]
    [InlineData("Light", 2.65)]
    [InlineData("Dark", 2.6)]
    public void No_claro_e_no_escuro_o_contraste_nao_piora(string name, double floor)
    {
        var theme = Load(name);
        var ground = Worst(name);
        Assert.All(s_text, key => Assert.True(theme[key].On(ground) >= floor, $"{key}: {theme[key].On(ground):0.00}:1 sobre {ground}"));
    }

    [Fact]
    public void As_superficies_do_vidro_aparecem_no_escuro_e_escurecem_a_luz()
    {
        var glass = Load("Glass");
        var (dark, lit) = (glass["Ground"], Worst("Glass"));
        foreach (var key in new[] { "Surface", "CardFill", "SurfaceAlt", "SurfaceRaised", "SurfaceHover" })
        {
            Assert.True(glass.Stack(dark, key).Luminance > dark.Luminance * 1.5, $"{key} some no fundo escuro");
            Assert.True(glass.Stack(lit, key).Luminance < lit.Luminance, $"{key} clareia a luz");
        }
    }
}
