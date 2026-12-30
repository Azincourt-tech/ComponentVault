using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using ComponentVault.Lib.Controls;

namespace ComponentVault.Tests.Services;

/// <summary>Acertos do visual que uma troca de arquivo desfaria sem ninguém notar.</summary>
public class LookTests
{
    private static string Root([CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", ".."));

    /// <summary>
    /// A Plus Jakarta sai de fábrica com o espaço em 0,17 da letra, e as palavras quase se colavam. Ao trocar o arquivo,
    /// alargue de novo: na tabela hmtx, o avanço dos glifos U+0020 e U+00A0 é um quarto do unitsPerEm.
    /// </summary>
    [Theory]
    [InlineData("src/ComponentVault.App/Resources/Fonts")]
    [InlineData("site/letras")]
    public void O_espaco_entre_palavras_tem_um_quarto_da_letra(string folder)
    {
        var fonts = Directory.GetFiles(Path.Combine(Root(), folder), "PlusJakartaSans-*.ttf");
        Assert.Equal(4, fonts.Length);
        foreach (var font in fonts)
        {
            Assert.Equal(0.25, Advance(File.ReadAllBytes(font), ' '), 3);
            Assert.Equal(0.25, Advance(File.ReadAllBytes(font), '\u00A0'), 3);
        }
    }

    /// <summary>A abertura do Android termina na cor em que a primeira tela começa, sem um clarão no meio.</summary>
    [Theory]
    [InlineData("values", "Light")]
    [InlineData("values-night", "Dark")]
    public void A_abertura_tem_o_fundo_do_tema(string folder, string palette)
    {
        var resources = File.ReadAllText(Path.Combine(Root(), "src", "ComponentVault.App", "Platforms", "Android", "Resources", folder, "splash.xml"));
        var splash = Regex.Match(resources, "maui_splash_color\">(#\\w+)<").Groups[1].Value;
        var theme = File.ReadAllText(Path.Combine(Root(), "src", "ComponentVault.Lib", "Resources", "Theme", palette + "Palette.xaml"));
        Assert.Equal(Regex.Match(theme, "x:Key=\"Ground\">(#\\w+)<").Groups[1].Value, splash);
        Assert.NotEmpty(splash);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_mancha_de_luz_guarda_a_cor_media_e_nao_tem_degraus(bool blueFirst)
    {
        AmbientGrain.Stop[] stops = [new(0, 244, 140, 6, 48), new(0.5, 244, 140, 6, 17), new(1, 244, 140, 6, 0)];
        var pixels = AmbientGrain.Render(stops, blueFirst);
        const double middle = (AmbientGrain.Side - 1) / 2.0;

        // Num anel fino, a transparência média é a do degradê, e os pontos se dividem entre os dois níveis vizinhos.
        foreach (var (radius, exact) in new[] { (0.25, 32.5), (0.45, 20.1), (0.75, 8.5), (0.9, 3.4) })
        {
            var ring = (from y in Enumerable.Range(0, AmbientGrain.Side)
                        from x in Enumerable.Range(0, AmbientGrain.Side)
                        let distance = Math.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle)) / (AmbientGrain.Side / 2.0)
                        where Math.Abs(distance - radius) < 0.008
                        select (y * AmbientGrain.Side + x) * 4).ToArray();
            Assert.Equal(exact, ring.Average(at => pixels[at + 3]), 0.45);
            Assert.True(ring.Select(at => pixels[at + 3]).Distinct().Count() > 1);

            var red = blueFirst ? 2 : 0;
            Assert.Equal(exact * 244 / 255, ring.Average(at => pixels[at + red]), 0.45);
            Assert.All(ring, at => Assert.True(pixels[at + red] <= pixels[at + 3])); // senão a cor estoura na tela
        }

        // As bordas somem: a mancha não pode terminar numa linha reta.
        for (var i = 0; i < AmbientGrain.Side; i++)
        {
            Assert.InRange(pixels[i * 4 + 3], 0, 1);
            Assert.InRange(pixels[(i * AmbientGrain.Side) * 4 + 3], 0, 1);
        }
    }

    // Largura de um caractere em relação à letra, lida das tabelas cmap (formato 4) e hmtx.
    private static double Advance(ReadOnlySpan<byte> font, char character)
    {
        var tables = new Dictionary<string, int>();
        for (var i = 0; i < U16(font, 4); i++)
        {
            var at = 12 + i * 16;
            tables[Encoding.ASCII.GetString(font.Slice(at, 4))] = (int)BinaryPrimitives.ReadUInt32BigEndian(font[(at + 8)..]);
        }
        var cmap = tables["cmap"];
        for (var i = 0; i < U16(font, cmap + 2); i++)
        {
            var map = cmap + (int)BinaryPrimitives.ReadUInt32BigEndian(font[(cmap + 4 + i * 8 + 4)..]);
            if (U16(font, map) != 4) continue;
            var segments = U16(font, map + 6) / 2;
            for (var s = 0; s < segments; s++)
            {
                if (character > U16(font, map + 14 + s * 2)) continue;
                var first = U16(font, map + 16 + segments * 2 + s * 2);
                Assert.True(character >= first, "A letra não tem o caractere.");
                var delta = U16(font, map + 16 + segments * 4 + s * 2);
                var rangeAt = map + 16 + segments * 6 + s * 2;
                var range = U16(font, rangeAt);
                var glyph = (range == 0 ? character + delta : U16(font, rangeAt + range + (character - first) * 2) + delta) & 0xFFFF;
                return U16(font, tables["hmtx"] + Math.Min(glyph, U16(font, tables["hhea"] + 34) - 1) * 4) / (double)U16(font, tables["head"] + 18);
            }
        }
        throw new InvalidDataException("Sem tabela de caracteres no formato 4.");
    }

    private static int U16(ReadOnlySpan<byte> bytes, int at) => BinaryPrimitives.ReadUInt16BigEndian(bytes[at..]);
}
