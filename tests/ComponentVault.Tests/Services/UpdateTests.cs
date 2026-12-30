using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ComponentVault.Core.Services.Updates;
using ComponentVault.Core.ViewModels;
using ComponentVault.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

public class AppReleaseTests
{
    [Theory]
    [InlineData("v0.2.0", "0.2.0")]
    [InlineData("1.12.3", "1.12.3")]
    [InlineData("v0.2", null)] // com dois números, 0.2 seria menor que 0.2.0
    [InlineData("v0.2.0.1", null)]
    [InlineData("v0.2.0-beta", null)]
    [InlineData("nightly", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void So_vale_etiqueta_com_tres_numeros(string? tag, string? expected) =>
        Assert.Equal(expected, AppRelease.ReadVersion(tag)?.ToString());

    [Fact]
    public void O_app_so_mostra_a_secao_do_que_mudou_e_sem_marcacao()
    {
        const string body = "Uma vitrine.\r\n\r\n## O que mudou na 0.2.0\r\n\r\n- **Busca** por `propriedade`,\r\n  com o nome no resultado.\r\n* Veja a [página](https://exemplo.com/a).\r\n\r\n## Como instalar\r\n\r\n- Abra o APK.";
        Assert.Equal(["Busca por propriedade, com o nome no resultado.", "Veja a página."], AppRelease.ReadChanges(body));
        Assert.Empty(AppRelease.ReadChanges("## Como instalar\n- Abra o APK."));
        Assert.Empty(AppRelease.ReadChanges(null));
    }

    [Theory]
    [InlineData("<html>Entre no Wi-Fi do hotel</html>")]
    [InlineData("[]")]
    [InlineData("""{ "message": "oi" }""")]
    [InlineData("""{ "tag_name": "v0.2.0", "html_url": "https://exemplo.com" }""")]
    [InlineData("""{ "tag_name": "v0.2.0", "html_url": "sem endereço", "assets": [] }""")]
    public void Resposta_que_nao_e_um_release_tem_um_erro_so(string text) => Assert.ThrowsAny<JsonException>(() => AppRelease.Read(text));

    /// <summary>O texto do Release é escrito à mão, e o app o mostra a quem vai atualizar.</summary>
    [Fact]
    public void O_texto_do_release_diz_o_que_mudou_na_versao_de_agora()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", ".."));
        var version = Regex.Match(File.ReadAllText(Path.Combine(root, "Directory.Build.props")), "<AppVersion>(.+)</AppVersion>").Groups[1].Value;
        var notes = File.ReadAllText(Path.Combine(root, ".github", "release-notes.md"));

        Assert.Matches($@"(?m)^## O que mudou na {Regex.Escape(version)}\r?$", notes);
        Assert.NotEmpty(AppRelease.ReadChanges(notes));

        // Os nomes que o app procura são os que o CI publica.
        var workflow = File.ReadAllText(Path.Combine(root, ".github", "workflows", "release.yml"));
        Assert.Contains(AppRelease.SumsName, workflow);
        Assert.Contains("ComponentGallery-android-${{ matrix.arch }}.apk", workflow);
        Assert.Contains("ComponentGallery-windows-x64.zip", workflow);
    }

    private static string Here([CallerFilePath] string file = "") => file;
}

public sealed class UpdateViewModelTests : IDisposable
{
    private static readonly byte[] s_app = RandomNumberGenerator.GetBytes(300_000);

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2027, 1, 5, 14, 2, 0, TimeSpan.Zero));
    private readonly TempDirectory _temp = new();
    private readonly InMemoryPreferenceStore _preferences = new();
    private readonly FakeLinks _links = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeInstaller _installer;
    private readonly GitHub _web = new();

    public UpdateViewModelTests() => _installer = new FakeInstaller(Path.Combine(_temp.AppDataDirectory, "atualizacao"));

    public void Dispose() => _temp.Dispose();

    private UpdateViewModel Open(string version = "0.1.0") => new(new FakeAppInfo(version), _installer,
        new UpdateFeed(new HttpClient(_web), new Uri(GitHub.Latest)), _preferences, _navigation, _links, _clock);

    private string Saved => Path.Combine(_installer.Folder, "0.2.0", "app.apk");

    private async Task<UpdateViewModel> FindAsync(string version = "0.1.0")
    {
        var vm = Open(version);
        await vm.ActCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public async Task Acha_a_versao_nova_e_mostra_o_que_mudou_antes_de_baixar()
    {
        var vm = Open();
        Assert.Equal("Você tem a versão 0.1.0.", vm.Detail);
        Assert.False(vm.HasSide);

        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal(UpdateStage.Available, vm.Stage);
        Assert.False(vm.HasManualSteps);
        Assert.Equal("Versão 0.2.0 disponível", vm.Headline);
        Assert.Equal("Publicada ontem, você tem a 0.1.0.", vm.Detail);
        Assert.Equal("Baixar (0,3 MB)", vm.ActionText);
        Assert.Equal(["Busca nova."], vm.Changes);
        Assert.True(vm.IsOffered);
        Assert.False(vm.HasTrouble);
        Assert.Equal([GitHub.Latest], _web.Asked); // nada é baixado sem a pessoa mandar
        Assert.Equal("ComponentGallery", _web.Agent);
    }

    [Theory]
    [InlineData("0.2.0")]
    [InlineData("0.3.0")] // quem compilou a versão do dia
    public async Task Versao_igual_ou_mais_nova_nao_recebe_aviso(string current)
    {
        var vm = await FindAsync(current);
        Assert.Equal(UpdateStage.UpToDate, vm.Stage);
        Assert.Equal("Conferido hoje às 14:02.", vm.Detail);
        Assert.False(vm.IsOffered);
        Assert.Empty(vm.Changes);
    }

    [Fact]
    public async Task Sem_nenhum_release_o_app_esta_em_dia()
    {
        _web.Answers[GitHub.Latest] = () => new(HttpStatusCode.NotFound);
        Assert.Equal(UpdateStage.UpToDate, (await FindAsync()).Stage);
    }

    [Fact]
    public async Task Baixa_confere_e_so_entao_oferece_instalar()
    {
        var vm = await FindAsync();
        var seen = new List<UpdateStage>();
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.Stage)) seen.Add(vm.Stage); };

        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal([UpdateStage.Downloading, UpdateStage.Ready], seen);
        Assert.Equal(1, vm.Progress);
        Assert.Equal(s_app, await File.ReadAllBytesAsync(Saved, TestContext.Current.CancellationToken));
        Assert.Equal(Saved, Assert.Single(Directory.GetFiles(_installer.Folder, "*", SearchOption.AllDirectories)));
        Assert.Empty(_installer.Installed); // a instalação também espera a pessoa

        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal([Saved], _installer.Installed);
        Assert.Equal(UpdateStage.Ready, vm.Stage); // desistiu na tela do Android: dá para tocar de novo
    }

    [Fact]
    public async Task Arquivo_trocado_no_caminho_e_apagado_e_nunca_chega_a_instalacao()
    {
        var other = (byte[])s_app.Clone();
        other[1000] ^= 1;
        _web.Answers[GitHub.App] = () => GitHub.Bytes(other);

        var vm = await FindAsync();
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal((UpdateStage.Available, UpdateTrouble.Damaged), (vm.Stage, vm.Trouble));
        Assert.Empty(Directory.GetFiles(_installer.Folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Conexao_que_cai_no_meio_nao_vira_arquivo_estragado()
    {
        _web.Answers[GitHub.App] = () => GitHub.Bytes(s_app[..1000]);
        var vm = await FindAsync();
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal((UpdateStage.Available, UpdateTrouble.Offline), (vm.Stage, vm.Trouble));

        _web.Answers.Remove(GitHub.App);
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal((UpdateStage.Ready, UpdateTrouble.None), (vm.Stage, vm.Trouble));
    }

    [Fact]
    public async Task Servidor_que_para_de_mandar_nao_prende_a_tela()
    {
        var server = new Stalled();
        _web.Answers[GitHub.App] = () => new(HttpStatusCode.OK) { Content = new StreamContent(server) };
        var vm = await FindAsync();
        var download = vm.ActCommand.ExecuteAsync(null);
        await UntilAsync(() => server.IsWaiting);
        Assert.Equal(UpdateStage.Downloading, vm.Stage);

        _clock.Advance(UpdateDownload.Stall);
        await download;
        Assert.Equal((UpdateStage.Available, UpdateTrouble.Offline), (vm.Stage, vm.Trouble));
    }

    [Fact]
    public async Task Cancelar_volta_atras_sem_reclamar_e_sem_deixar_sobra()
    {
        var server = new Stalled();
        _web.Answers[GitHub.App] = () => new(HttpStatusCode.OK) { Content = new StreamContent(server) };
        var vm = await FindAsync();
        var download = vm.ActCommand.ExecuteAsync(null);
        await UntilAsync(() => server.IsWaiting);
        Assert.Equal(("Cancelar", true, false), (vm.SideText, vm.HasSide, vm.CanAct));

        await vm.SideCommand.ExecuteAsync(null);
        await download;
        Assert.Equal((UpdateStage.Available, UpdateTrouble.None), (vm.Stage, vm.Trouble));
        Assert.Empty(Directory.GetFiles(_installer.Folder, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Sem_a_lista_de_conferencia_ou_sem_arquivo_para_o_aparelho_resta_a_pagina()
    {
        _installer.FileName = null;
        var vm = await FindAsync();
        Assert.Equal(("Abrir no GitHub", false, _installer.HowTo), (vm.ActionText, vm.HasSide, vm.ManualSteps));
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal(["https://github.com/a/b/releases/tag/v0.2.0"], _links.Opened);

        _links.Works = false;
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Contains("https://github.com/a/b/releases/tag/v0.2.0", vm.TroubleText);

        _installer.FileName = "app.apk";
        _web.Answers[GitHub.Latest] = () => GitHub.Text(GitHub.Release().Replace(AppRelease.SumsName, "outro.txt"));
        Assert.Equal("Abrir no GitHub", (await FindAsync()).ActionText);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, UpdateTrouble.Limited)]
    [InlineData(HttpStatusCode.TooManyRequests, UpdateTrouble.Limited)]
    [InlineData(HttpStatusCode.BadGateway, UpdateTrouble.Server)]
    public async Task Quem_pediu_a_consulta_fica_sabendo_por_que_nao_deu(HttpStatusCode status, UpdateTrouble expected)
    {
        _web.Answers[GitHub.Latest] = () => new(status);
        var vm = await FindAsync();
        Assert.Equal((UpdateStage.Unknown, expected), (vm.Stage, vm.Trouble));
        Assert.DoesNotContain("update.checked", _preferences.Values.Keys); // não conta como consulta feita

        _web.Answers[GitHub.Latest] = () => throw new WebException("sem rede"); // como no Android
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal(UpdateTrouble.Offline, vm.Trouble);

        _web.Answers[GitHub.Latest] = () => GitHub.Text("<html>Entre no Wi-Fi</html>");
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal(UpdateTrouble.Server, vm.Trouble);
    }

    [Fact]
    public async Task Ao_abrir_o_app_a_consulta_espera_a_tela_assentar_e_falha_calada()
    {
        _web.Answers[GitHub.Latest] = () => throw new HttpRequestException("sem rede");
        var vm = Open();
        var start = vm.StartAsync();
        Assert.Empty(_web.Asked);

        await RunAsync(start);
        Assert.Single(_web.Asked);
        Assert.Equal((UpdateStage.Unknown, UpdateTrouble.None), (vm.Stage, vm.Trouble));
    }

    [Fact]
    public async Task Consulta_uma_vez_por_dia_e_entre_uma_e_outra_lembra_o_que_achou()
    {
        await StartAsync(Open());
        Assert.Single(_web.Asked);

        _clock.Advance(TimeSpan.FromHours(23));
        var again = Open();
        await StartAsync(again);
        Assert.Single(_web.Asked);
        Assert.True(again.IsOffered);
        Assert.Equal("Baixar (0,3 MB)", again.ActionText);

        _clock.Advance(TimeSpan.FromHours(1));
        await StartAsync(Open());
        Assert.Equal(2, _web.Asked.Count);
    }

    [Fact]
    public void Relogio_que_voltou_no_tempo_nao_cala_a_consulta()
    {
        var now = _clock.GetUtcNow();
        Assert.True(UpdateViewModel.IsDue(null, now));
        Assert.True(UpdateViewModel.IsDue(now.AddDays(300), now));
        Assert.False(UpdateViewModel.IsDue(now.AddHours(-1), now));
    }

    [Fact]
    public async Task Desligada_a_consulta_automatica_nao_volta_na_proxima_abertura()
    {
        var vm = Open();
        vm.ChecksAlone = false;
        await StartAsync(vm);

        var next = Open();
        await StartAsync(next);
        Assert.False(next.ChecksAlone);
        Assert.Empty(_web.Asked);

        await next.ActCommand.ExecuteAsync(null); // procurar por conta própria continua valendo
        Assert.True(next.HasUpdate);
    }

    [Fact]
    public async Task Na_play_store_o_app_nem_pergunta()
    {
        _installer.IsSupported = false;
        var vm = Open();
        await StartAsync(vm);
        Assert.False(vm.IsSupported);
        Assert.Empty(_web.Asked);
    }

    [Fact]
    public async Task Agora_nao_vale_para_aquela_versao_e_so_no_inicio()
    {
        var vm = await FindAsync();
        await vm.DismissCommand.ExecuteAsync(null);
        Assert.False(vm.IsOffered);
        Assert.True(vm.HasUpdate);

        var next = Open();
        await StartAsync(next);
        Assert.False(next.IsOffered);

        _web.Answers[GitHub.Latest] = () => GitHub.Text(GitHub.Release().Replace("0.2.0", "0.2.1"));
        await FindAgainAsync(next);
        Assert.True(next.IsOffered);
    }

    [Fact]
    public async Task O_que_foi_baixado_espera_a_proxima_abertura_e_some_depois_de_atualizar()
    {
        var vm = await FindAsync();
        await vm.ActCommand.ExecuteAsync(null);

        var next = Open();
        await StartAsync(next);
        Assert.Equal(UpdateStage.Ready, next.Stage);

        var updated = Open("0.2.0");
        await StartAsync(updated);
        Assert.False(updated.HasUpdate);
        Assert.False(updated.HasTrouble);
        Assert.False(Directory.Exists(_installer.Folder));
    }

    [Fact]
    public async Task Arquivo_que_o_sistema_apagou_e_baixado_de_novo()
    {
        var vm = await FindAsync();
        await vm.ActCommand.ExecuteAsync(null);
        File.Delete(Saved);
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Empty(_installer.Installed);
        Assert.Equal(UpdateStage.Ready, vm.Stage);
        Assert.True(File.Exists(Saved));
    }

    [Fact]
    public async Task Instalacao_que_nem_abriu_deixa_tentar_de_novo()
    {
        _installer.Works = false;
        var vm = await FindAsync();
        await vm.ActCommand.ExecuteAsync(null);
        await vm.ActCommand.ExecuteAsync(null);
        Assert.Equal((UpdateStage.Ready, UpdateTrouble.NotOpened), (vm.Stage, vm.Trouble));

        _installer.Works = true;
        await vm.ActCommand.ExecuteAsync(null);
        Assert.False(vm.HasTrouble);
    }

    [Fact]
    public async Task Resposta_guardada_que_nao_se_le_mais_nao_cala_a_proxima_consulta()
    {
        _preferences.Values["update.latest"] = "{ quebrado";
        var vm = Open();
        await StartAsync(vm);
        Assert.True(vm.HasUpdate);
    }

    [Fact]
    public async Task O_aviso_do_inicio_leva_a_tela_sobre()
    {
        var vm = await FindAsync();
        Assert.Equal("Busca nova.", vm.Teaser);
        await vm.OpenDetailsCommand.ExecuteAsync(null);
        Assert.Equal("about", Assert.Single(_navigation.Calls).Route);
    }

    private Task StartAsync(UpdateViewModel vm) => RunAsync(vm.StartAsync());

    private async Task RunAsync(Task start)
    {
        for (var i = 1; i < 200 && !start.IsCompleted; i++) // a limpeza da pasta passa por outra thread antes da espera
        {
            await Task.Delay(5, TestContext.Current.CancellationToken);
            if (i % 10 == 0) _clock.Advance(UpdateViewModel.Settle);
        }
        await start.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    private async Task FindAgainAsync(UpdateViewModel vm)
    {
        _clock.Advance(UpdateViewModel.CheckEvery);
        var fresh = Open();
        await StartAsync(fresh);
        Assert.Equal("0.2.1", fresh.Release!.Version.ToString());
        Assert.True(fresh.IsOffered);
        // A mesma instância só pergunta de novo na próxima abertura: aqui vale o que a nova achou.
        vm.Release = fresh.Release;
    }

    private static async Task UntilAsync(Func<bool> done)
    {
        for (var i = 0; i < 400 && !done(); i++) await Task.Delay(5, TestContext.Current.CancellationToken);
        Assert.True(done());
    }

    /// <summary>Manda um pouco e se cala.</summary>
    private sealed class Stalled() : MemoryStream(new byte[10])
    {
        private bool _sent;

        public bool IsWaiting { get; private set; }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default)
        {
            if (!_sent)
            {
                _sent = true;
                return 10;
            }
            var forever = Task.Delay(Timeout.Infinite, token);
            IsWaiting = true;
            await forever;
            return 0;
        }
    }

    private sealed class GitHub : HttpMessageHandler
    {
        public const string Latest = "https://api.exemplo/latest";
        public const string App = "https://github.com/a/b/releases/download/v0.2.0/app.apk";
        private const string Sums = "https://github.com/a/b/releases/download/v0.2.0/SHA256SUMS.txt";

        public Dictionary<string, Func<HttpResponseMessage>> Answers { get; } = [];

        public List<string> Asked { get; } = [];

        public string? Agent { get; private set; }

        public static string Release() => $$"""
            { "tag_name": "v0.2.0", "html_url": "https://github.com/a/b/releases/tag/v0.2.0", "published_at": "2027-01-04T20:00:00Z",
              "body": "Intro\n## O que mudou na 0.2.0\n- Busca nova.\n## Como instalar\n- Abra.",
              "assets": [ { "name": "app.apk", "size": {{s_app.Length}}, "browser_download_url": "{{App}}" },
                          { "name": "SHA256SUMS.txt", "size": 90, "browser_download_url": "{{Sums}}" } ] }
            """;

        public static HttpResponseMessage Text(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };

        public static HttpResponseMessage Bytes(byte[] bytes) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var address = request.RequestUri!.AbsoluteUri;
            Agent = request.Headers.UserAgent.ToString();
            Asked.Add(address);
            return Task.FromResult(Answers.TryGetValue(address, out var answer) ? answer() : address switch
            {
                Latest => Text(Release()),
                App => Bytes(s_app),
                Sums => Text($"{new string('0', 64)}  outro.zip\n{Convert.ToHexStringLower(SHA256.HashData(s_app))}  app.apk\n"),
                _ => new(HttpStatusCode.NotFound),
            });
        }
    }
}
