using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ComponentVault.Core.Services.Metadata;

namespace ComponentVault.Tests;

/// <summary>A página do app repete à mão as cores do design system e a lista do catálogo. Mudou um, muda o outro.</summary>
public partial class SiteTests
{
    // Variável do CSS e a chave da paleta de onde ela vem.
    private static readonly (string Css, string Key)[] s_theme =
    [
        ("fundo", "Ground"), ("tinta", "Ink"), ("tinta2", "InkSecondary"), ("tinta3", "InkTertiary"), ("texto-destaque", "AccentText"),
        ("s-nome", "SyntaxElement"), ("s-atributo", "SyntaxAttribute"), ("s-texto", "SyntaxString"), ("s-ponto", "SyntaxPunctuation"),
    ];

    private static readonly (string Css, string Key)[] s_fixed =
        [("destaque", "Accent"), ("destaque-forte", "AccentHover"), ("base", "TierBase"), ("estilizado", "TierStyled"), ("custom", "TierCustom"), ("biblioteca", "TierLibrary")];

    [Theory]
    [InlineData("claro", "Light")]
    [InlineData("escuro", "Dark")]
    [InlineData("vidro", "Glass")]
    public void Cada_tema_do_site_usa_as_cores_da_paleta_do_app(string theme, string palette)
    {
        // No Vidro, a superfície do app é translúcida e fica sobre a luz; o código do site precisa da opaca.
        var alt = palette == "Glass" ? "SurfaceOpaque" : "SurfaceAlt";
        Compare($"[data-tema={theme}]", palette + "Palette", [.. s_theme, ("alt", alt)]);
    }

    [Fact]
    public void Destaque_e_niveis_sao_os_do_app() => Compare(":root", "Colors", s_fixed);

    [Fact]
    public void A_lista_e_os_numeros_da_pagina_sao_os_do_catalogo()
    {
        var html = Html();
        var items = new ComponentMetadataService(TimeProvider.System).GetAll();

        Assert.Equal(
            items.Select(i => (i.Id, i.Name, i.Summary)).OrderBy(i => i.Id, StringComparer.Ordinal),
            Entry().Matches(html).Select(m => (m.Groups[1].Value, WebUtility.HtmlDecode(m.Groups[3].Value), WebUtility.HtmlDecode(m.Groups[2].Value))).OrderBy(i => i.Item1, StringComparer.Ordinal));
        Assert.Contains($"São {items.Count} componentes e {items.Sum(i => i.Variants.Count)} variações", html);
        Assert.All(Count().Matches(html), m => Assert.Equal(items.Count, int.Parse(m.Groups[1].Value)));
    }

    [Fact]
    public void Cada_componente_tem_a_captura_do_celular_e_da_janela_no_claro_e_no_escuro()
    {
        var missing =
            from item in new ComponentMetadataService(TimeProvider.System).GetAll()
            from device in new[] { "componentes", "janelas" }
            from theme in new[] { "claro", "escuro" }
            where !File.Exists(Path.Combine(Root(), "site", "img", device, theme, item.Id + ".jpg"))
            select $"{device}/{theme}/{item.Id}";
        Assert.Empty(missing);
    }

    // A página promete que o código copiado é o que roda: o trecho dela também precisa ser.
    [Fact]
    public void O_trecho_da_pagina_esta_no_fonte_do_app()
    {
        var html = Html();
        var start = html.IndexOf("<code>", StringComparison.Ordinal) + "<code>".Length;
        var snippet = WebUtility.HtmlDecode(Tag().Replace(html[start..html.IndexOf("</code>", StringComparison.Ordinal)], ""));
        var source = File.ReadAllText(Path.Combine(Root(), "src", "ComponentVault.Lib", "Showcase", "Buttons", "ButtonCustomPreview.xaml"));

        Assert.Contains(Space().Replace(snippet, " ").Trim(), Space().Replace(source, " "));
    }

    private static string Html() => File.ReadAllText(Path.Combine(Root(), "site", "index.html"));

    private static void Compare(string selector, string file, (string Css, string Key)[] pairs)
    {
        var css = File.ReadAllText(Path.Combine(Root(), "site", "estilo.css"));
        var start = css.IndexOf(selector + " {", StringComparison.Ordinal);
        var variables = Variable().Matches(css[start..css.IndexOf('}', start)]).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value.ToUpperInvariant());
        XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";
        var colors = XDocument.Load(Path.Combine(Root(), "src", "ComponentVault.Lib", "Resources", "Theme", file + ".xaml")).Root!.Elements()
            .Where(e => e.Name.LocalName == "Color").ToDictionary(e => e.Attribute(x + "Key")!.Value, e => e.Value.Trim().ToUpperInvariant());

        Assert.Equal(pairs.Select(p => $"{p.Css}: {colors[p.Key]}"), pairs.Select(p => $"{p.Css}: {variables[p.Css]}"));
    }

    private static string Root([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", ".."));

    [GeneratedRegex(@"--([a-z0-9-]+):\s*(#[0-9A-Fa-f]{6,8})\s*;")]
    private static partial Regex Variable();

    [GeneratedRegex("""<button type="button" data-id="([^"]+)" data-resumo="([^"]+)">([^<]+)</button>""")]
    private static partial Regex Entry();

    [GeneratedRegex(@"(\d+) componentes")]
    private static partial Regex Count();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
