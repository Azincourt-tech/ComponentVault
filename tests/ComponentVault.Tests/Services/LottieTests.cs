using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ComponentVault.Lib.Showcase.Lotties;

namespace ComponentVault.Tests.Services;

public class LottieTests
{
    private const string Tiny = """{"v":"5.9.0","fr":60,"ip":10,"op":130,"w":100,"h":50,"layers":[],"markers":[{"cm":"um","tm":10,"dr":60},{"cm":"dois","tm":70,"dr":60}]}""";

    private static LottieClock Clock(LottieRepeat repeat, double speed = 1)
    {
        var clock = new LottieClock { Repeat = repeat, Speed = speed };
        clock.Play(1, 3);
        return clock;
    }

    private static string Raw([CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", "..", "src", "ComponentVault.App", "Resources", "Raw"));

    public static TheoryData<string> Files => [.. Directory.GetFiles(Raw(), "lottie_*.json").Select(f => Path.GetFileName(f)!)];

    [Fact]
    public void Uma_vez_para_no_fim()
    {
        var clock = Clock(LottieRepeat.Once);
        clock.Advance(5);
        Assert.Equal((3, true, 1), (clock.Position, clock.IsEnded, clock.Progress));
    }

    [Fact]
    public void De_tras_para_a_frente_comeca_no_fim_e_para_no_comeco()
    {
        var clock = Clock(LottieRepeat.Once, -1);
        Assert.Equal(3, clock.Position);
        clock.Advance(5);
        Assert.Equal((1, true), (clock.Position, clock.IsEnded));
    }

    [Theory]
    [InlineData(1, 2.5, 1.5)]
    [InlineData(1, 4.5, 1.5)]
    [InlineData(-1, 2.5, 2.5)]
    public void Sem_parar_recomeca_sem_perder_o_que_passou(double speed, double seconds, double expected)
    {
        var clock = Clock(LottieRepeat.Loop, speed);
        clock.Advance(seconds);
        Assert.Equal(expected, clock.Position, 6);
        Assert.False(clock.IsEnded);
    }

    [Theory]
    [InlineData(2.5, 2.5)] // bateu no fim e está voltando
    [InlineData(4.5, 1.5)] // foi, voltou e está indo de novo
    [InlineData(6.5, 2.5)]
    public void Vai_e_volta_bate_e_retorna(double seconds, double expected)
    {
        var (once, steps) = (Clock(LottieRepeat.PingPong), Clock(LottieRepeat.PingPong));
        once.Advance(seconds);
        for (var i = 0; i < 100; i++) steps.Advance(seconds / 100);
        Assert.Equal(expected, once.Position, 6);
        Assert.Equal(expected, steps.Position, 6); // um quadro atrasado chega ao mesmo lugar que cem em dia
    }

    [Fact]
    public void O_dedo_nao_sai_do_trecho()
    {
        var clock = Clock(LottieRepeat.Loop);
        clock.Progress = 1.8;
        Assert.Equal(3, clock.Position);
        clock.Progress = -1;
        Assert.Equal(1, clock.Position);
    }

    [Fact]
    public void Le_a_ficha_e_os_trechos_em_segundos()
    {
        var file = LottieFile.Parse(Tiny);
        Assert.Equal((100, 50, 60, 2), (file.Width, file.Height, file.Fps, file.Duration));
        Assert.Equal(["um", "dois"], file.Markers.Select(m => m.Name));
        Assert.Equal(0, file.Find("UM")!.Start);
        Assert.InRange(file.Find("um")!.End, 0.99, 0.99999); // antes do primeiro quadro do trecho seguinte
        Assert.Equal(1, file.Find("dois")!.Start);
    }

    [Theory]
    [InlineData("isto não é json")]
    [InlineData("[1, 2]")]
    [InlineData("""{"nome":"outro json"}""")]
    [InlineData("""{"fr":0,"ip":0,"op":10,"layers":[]}""")]
    public void Arquivo_errado_vira_aviso(string json) => Assert.Throws<InvalidDataException>(() => LottieFile.Parse(json));

    [Theory]
    [InlineData("animations/uma.json")]
    [InlineData("a/uma.json")]
    public async Task Abre_o_pacote_lottie(string path)
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry(path).Open());
            writer.Write(Tiny);
        }
        stream.Position = 0;
        Assert.Equal(2, (await LottieFile.ReadAsync(stream)).Duration);
    }

    [Fact]
    public async Task Pacote_danificado_ou_que_se_abre_em_gigabytes_vira_aviso()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() => LottieFile.ReadAsync(new MemoryStream(Encoding.ASCII.GetBytes("PK quebrado"))));

        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = zip.CreateEntry("animations/bomba.json").Open();
            var zeros = new byte[1024 * 1024];
            for (var i = 0; i < 21; i++) entry.Write(zeros);
        }
        stream.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => LottieFile.ReadAsync(stream));
    }

    [Fact]
    public void So_troca_a_cor_do_que_tem_o_nome_marcado()
    {
        const string json = """{"a":[{"ty":"fl","nm":"tema:Accent","c":{"a":1,"k":[]}},{"ty":"fl","nm":"cor","c":{"a":0,"k":[1,1,1,1]}},{"ty":"fl","nm":"tema:NaoExiste","c":{"a":0,"k":[1,0,0,1]}}]}""";
        using var result = JsonDocument.Parse(LottieTint.Apply(json, key => key == "Accent" ? (0.5, 0.25, 0) : null));
        var colors = result.RootElement.GetProperty("a").EnumerateArray().Select(s => s.GetProperty("c").GetRawText()).ToArray();
        Assert.Equal("""{"a":0,"k":[0.5,0.25,0,1]}""", colors[0]);
        Assert.Equal(["""{"a":0,"k":[1,1,1,1]}""", """{"a":0,"k":[1,0,0,1]}"""], colors[1..]);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void Os_arquivos_do_catalogo_abrem_e_as_cores_marcadas_existem_no_tema(string name)
    {
        var json = File.ReadAllText(Path.Combine(Raw(), name));
        Assert.True(LottieFile.Parse(json).Duration > 0);

        var theme = Path.Combine(Raw(), "..", "..", "..", "ComponentVault.Lib", "Resources", "Theme");
        var keys = new[] { "Colors.xaml", "LightPalette.xaml" }.SelectMany(f => Regex.Matches(File.ReadAllText(Path.Combine(theme, f)), "x:Key=\"(\\w+)\"")).Select(m => m.Groups[1].Value).ToHashSet();
        Assert.All(Regex.Matches(json, LottieTint.Prefix + "(\\w+)").Select(m => m.Groups[1].Value), key => Assert.Contains(key, keys));
    }

    [Fact]
    public void Os_trechos_que_as_telas_pedem_existem()
    {
        foreach (var (file, marks) in new[] { ("lottie_enviar.json", new[] { "carregando", "certo", "errado" }), ("lottie_curtir.json", ["ligar", "desligar"]) })
            Assert.All(marks, mark => Assert.NotNull(LottieFile.Parse(File.ReadAllText(Path.Combine(Raw(), file))).Find(mark)));
    }
}
