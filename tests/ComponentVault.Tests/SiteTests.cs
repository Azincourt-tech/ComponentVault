using System.Buffers.Binary;
using System.IO.Compression;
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
        Assert.Contains($"São {items.Count} componentes e {items.Sum(i => i.Variants.Count)} variantes", html);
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

    // Sem uma destas imagens, a cena do começo não aparece, e a página cai na versão parada.
    [Fact]
    public void As_imagens_da_cena_existem()
    {
        var img = Path.Combine(Root(), "site", "img");
        var levels =
            from component in Swap().Matches(Html()).Select(m => m.Groups[1].Value)
            from level in new[] { "base", "estilizado", "custom", "biblioteca" }
            select $"niveis/{component}-{level}.jpg";
        var screens = from theme in new[] { "claro", "escuro", "vidro" } from device in new[] { "celular", "janela" } select $"{device}-{theme}.jpg";
        var needed = levels.Concat(screens).Append("icone.svg").ToList();

        var missing = from file in needed where !File.Exists(Path.Combine(img, file)) select file;

        Assert.True(needed.Count > 7, "A página não tem mais os botões de trocar o componente.");
        Assert.Empty(missing);
    }

    // O navegador baixa a .woff2, feita da .ttf pelo tools/fontes-woff2.mjs. Trocou uma sem a outra, a letra nova não aparece.
    [Fact]
    public void Cada_fonte_compactada_tem_as_mesmas_letras_da_original()
    {
        var fonts = Directory.GetFiles(Path.Combine(Root(), "site", "letras"), "*.ttf");
        Assert.NotEmpty(fonts);
        foreach (var font in fonts)
        {
            var original = File.ReadAllBytes(font);
            var packed = File.ReadAllBytes(Path.ChangeExtension(font, ".woff2"));
            var size = (int)BinaryPrimitives.ReadUInt32BigEndian(packed.AsSpan(20)); // o fim do arquivo é o Brotli, com até 3 bytes de sobra
            var start = Enumerable.Range(0, 4).Select(rest => packed.Length - rest - size).First(at => at > 48 && Unpack(packed, at, size).Length > 0);
            var tables = Unpack(packed, start, size);
            for (var i = 0; i < BinaryPrimitives.ReadUInt16BigEndian(original.AsSpan(4)); i++)
            {
                var entry = original.AsSpan(12 + i * 16, 16);
                if (entry[..4].SequenceEqual("DSIG"u8)) continue;
                var table = original.AsSpan((int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]), (int)BinaryPrimitives.ReadUInt32BigEndian(entry[12..]));
                Assert.True(tables.AsSpan().IndexOf(table) >= 0, $"{Path.GetFileName(font)} mudou: rode node tools/fontes-woff2.mjs");
            }
        }
    }

    private static byte[] Unpack(byte[] file, int start, int size)
    {
        try
        {
            using var brotli = new BrotliStream(new MemoryStream(file, start, size), CompressionMode.Decompress);
            using var output = new MemoryStream();
            brotli.CopyTo(output);
            return output.ToArray();
        }
        catch (InvalidOperationException)
        {
            return [];
        }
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

    [GeneratedRegex("""data-troca="([^"]+)""")]
    private static partial Regex Swap();

    [GeneratedRegex(@"(\d+) componentes")]
    private static partial Regex Count();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
