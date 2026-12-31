using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ComponentVault.Core.Services.Credits;
using ComponentVault.Core.Services.Metadata;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Showcase.ColorPickers;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Tests.Services;

/// <summary>O que o leitor de tela diz.</summary>
public class AccessibleTests
{
    [Theory]
    [InlineData(TouchRole.Toggle, true, null, null, null, "ligado")]
    [InlineData(TouchRole.Toggle, false, null, null, null, "desligado")]
    [InlineData(TouchRole.Check, null, null, null, null, "marcado em parte")]
    [InlineData(TouchRole.Choice, false, null, null, null, "não escolhido")]
    [InlineData(TouchRole.Tab, true, null, null, null, "escolhido")]
    [InlineData(TouchRole.Tab, false, null, null, null, null)] // aba parada: dizer "não escolhida" a cada uma cansa
    [InlineData(TouchRole.Button, null, true, null, null, "aberto")]
    [InlineData(TouchRole.Button, null, false, "você está aqui", null, "fechado, você está aqui")]
    [InlineData(TouchRole.Slider, null, null, null, "35%", "35%")]
    [InlineData(TouchRole.Button, null, null, " ", null, null)]
    public void O_estado_vira_palavras(TouchRole role, bool? isOn, bool? isOpen, string? state, string? value, string? said) =>
        Assert.Equal(said, AccessibleText.State(role, isOn, isOpen, state, value));

    [Theory]
    [InlineData("\uF4CA", true)] // Fluent
    [InlineData("\U000F0001", true)]
    [InlineData("Início", false)]
    [InlineData("★", false)] // tem nome no Unicode: o leitor sabe dizer
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Icone_de_fonte_nao_e_texto(string? text, bool isGlyph) => Assert.Equal(isGlyph, AccessibleText.IsGlyph(text));

    [Theory]
    [InlineData(22, 0.98, 0.91, "laranja")] // #E85D04
    [InlineData(0, 1, 1, "vermelho")]
    [InlineData(350, 0.8, 0.9, "vermelho")]
    [InlineData(210, 0.9, 0.3, "azul escuro")]
    [InlineData(130, 0.3, 0.9, "verde claro")]
    [InlineData(200, 0.02, 0.99, "branco")]
    [InlineData(200, 0.02, 0.5, "cinza")]
    [InlineData(200, 0.9, 0.05, "preto")]
    public void A_cor_tem_nome(double degrees, double saturation, double value, string name) =>
        Assert.Equal(name, ColorWords.Name(degrees / 360, saturation, value));

    [Fact]
    public void A_linha_do_catalogo_e_lida_inteira_de_uma_vez()
    {
        var item = new ComponentMetadataService(TimeProvider.System).GetById("button")!;
        Assert.Equal("Button. Dispara uma ação com toque ou clique", new ComponentCardModel(item, isNew: false).SpokenName);
        Assert.StartsWith("Button, novo. ", new ComponentCardModel(item, isNew: true).SpokenName);
        Assert.EndsWith(". Propriedade CornerRadius", new ComponentCardModel(item, isNew: false) { MatchedProperty = "CornerRadius" }.SpokenName);
        Assert.Equal("Ações, 1 componente", new ComponentGroup("Ações", [new ComponentCardModel(item, false)]).SpokenTitle);
        Assert.All(CreditList.All, credit => Assert.StartsWith(credit.Name, credit.SpokenName));
    }

    private static string Root([CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", ".."));

    private static IEnumerable<string> Files(string pattern) =>
        Directory.EnumerateFiles(Path.Combine(Root(), "src"), pattern, SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar));

    /// <summary>O que tem um toque vira botão sozinho, e um botão só com ícone precisa dizer o que faz.</summary>
    [Fact]
    public void Todo_toque_no_XAML_tem_texto_ou_nome()
    {
        var silent =
            from file in Files("*.xaml")
            from tap in XDocument.Load(file).Descendants().Where(e => e.Name.LocalName == "TapGestureRecognizer")
            where (string?)tap.Attribute("NumberOfTapsRequired") is null or "1"
            let owner = tap.Parent!.Parent!
            where owner.Attribute("SemanticProperties.Description") is null && (string?)owner.Attribute("AutomationProperties.IsInAccessibleTree") != "False"
                && !owner.DescendantsAndSelf().Any(e => e.Attribute("Text") is not null || e.Attribute("FormattedText") is not null || e.Name.LocalName == "Label.FormattedText")
            select $"{Path.GetFileName(file)}: {owner.Name.LocalName} {owner.Attributes().FirstOrDefault(a => a.Name.LocalName == "Name")?.Value}";
        Assert.Empty(silent);
    }

    /// <summary>Com o leitor de tela, "toque" é outro gesto, e ele mesmo diz como ativar. O nome e a dica dizem só o que acontece.</summary>
    [Fact]
    public void Nome_e_dica_nao_mandam_tocar_nem_clicar()
    {
        var orders = new Regex(@"(?:SemanticProperties\.(?:Description|Hint)=""|Set(?:Description|Hint)\([^,]+, \$?"")[^""]*\b(?:[Tt]oque|[Cc]lique) (?:para|aqui|e )[^""]*""");
        var found =
            from pattern in new[] { "*.xaml", "*.cs" }
            from file in Files(pattern)
            from Match match in orders.Matches(File.ReadAllText(file))
            select $"{Path.GetFileName(file)}: {match.Value}";
        Assert.Empty(found);
    }

    [Theory]
    [InlineData("Toque em Enviar.", "Clique em Enviar.")]
    [InlineData("Escreva ou toque no microfone", "Escreva ou clique no microfone")]
    [InlineData("Marca todos, e você toca no certo", "Marca todos, e você clica no certo")]
    [InlineData("logo depois de tocar nele", "logo depois de clicar nele")]
    [InlineData("2 toques", "2 cliques")]
    [InlineData("Retoque a foto", "Retoque a foto")]
    public void No_Windows_toque_vira_clique(string phone, string windows)
    {
        Assert.Equal(windows, TapWord.Say(phone, mouse: true));
        Assert.Equal(phone, TapWord.Say(phone, mouse: false));
    }

    /// <summary>Quem está no Windows usa o mouse: uma instrução escrita só com "toque" falha aqui.</summary>
    [Fact]
    public void Instrucao_de_toque_diz_clique_no_Windows()
    {
        const string order = @"(?:\bToque|(?:[(·,;] |\bou |\be )toque) (?:em|n[oa]s?|numa?|para|aqui|fora)\b";
        var xaml = new Regex(@"(?:Text|Placeholder)=""(?!\{)[^""]*" + order);
        var code = new Regex(@"""[^""]*" + order);
        var found =
            from file in Files("*.xaml").Concat(Files("*.cs"))
            from line in File.ReadAllLines(file)
            where (file.EndsWith(".xaml", StringComparison.Ordinal) ? xaml : code).IsMatch(line)
            where !line.Contains("TapWord.Say") && !line.Contains("IsWindows()") && !line.TrimStart().StartsWith("//", StringComparison.Ordinal)
            select $"{Path.GetFileName(file)}: {line.Trim()}";
        Assert.Empty(found);
    }

    /// <summary>O rótulo ao lado não basta: o leitor de tela diria só "chave, ligada". Um controle sem nome falha aqui.</summary>
    [Fact]
    public void Todo_controle_sem_texto_proprio_tem_nome()
    {
        var control = new Regex(@"<(Switch|CheckBox|Slider|Stepper|toolkit:RatingView)\b(?:\s+[\w:.]+=""[^""]*"")*\s*/?>");
        var nameless =
            from file in Files("*.xaml")
            from Match match in control.Matches(File.ReadAllText(file))
            where !match.Value.Contains("SemanticProperties.Description") && !match.Value.Contains("IsInAccessibleTree")
            select $"{Path.GetFileName(file)}: {match.Value.ReplaceLineEndings(" ")}";
        Assert.Empty(nameless);
    }
}
