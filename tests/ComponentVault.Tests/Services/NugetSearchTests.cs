using System.Net;
using System.Net.Http;
using ComponentVault.Lib.Showcase.ScreenStates;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

/// <summary>A busca no NuGet, com respostas gravadas: nenhum teste vai à internet.</summary>
public class NugetSearchTests
{
    private const string IndexJson = """
        { "resources": [
          { "@id": "https://outro.exemplo/", "@type": "PackagePublish/2.0.0" },
          { "@id": "https://busca.exemplo/query", "@type": "SearchQueryService" } ] }
        """;

    private const string FoundJson = """
        { "totalHits": 2, "data": [
          { "id": "sqlite-net-pcl", "version": "1.9.172", "description": "SQLite-net\n   é uma  biblioteca.", "totalDownloads": 25400000 },
          { "id": "Novo", "version": "0.1.0-beta" } ] }
        """;

    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));

    private sealed class Web(Func<string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Asked.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(answer(request.RequestUri.AbsoluteUri));
        }
    }

    private static HttpResponseMessage Json(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };

    [Fact]
    public async Task O_endereco_da_busca_vem_do_indice_uma_vez_so_e_o_texto_vai_protegido()
    {
        var web = new Web(address => Json(address == NugetSearch.Index ? IndexJson : FoundJson));
        var nuget = new NugetSearch(new HttpClient(web));

        var found = await nuget.FindAsync("c# & sqlite", TestContext.Current.CancellationToken);
        await nuget.FindAsync("outra", TestContext.Current.CancellationToken);

        Assert.Equal([NugetSearch.Index, "https://busca.exemplo/query?q=c%23%20%26%20sqlite&take=6", "https://busca.exemplo/query?q=outra&take=6"], web.Asked);
        Assert.Equal([new Package("sqlite-net-pcl", "1.9.172", "SQLite-net é uma biblioteca.", 25_400_000), new Package("Novo", "0.1.0-beta", "", 0)], found);
    }

    [Theory]
    [InlineData(0, "0 downloads")]
    [InlineData(1, "1 download")]
    [InlineData(1_499, "1 mil downloads")]
    [InlineData(25_400_000, "25,4 mi de downloads")]
    [InlineData(2_000_000_000, "2 bi de downloads")]
    public void Downloads_se_leem_de_relance(long total, string expected) => Assert.Equal(expected, new Package("a", "1", "", total).DownloadsText);

    [Fact]
    public async Task Servidor_com_erro_e_falha_e_sem_resposta_e_falta_de_rede()
    {
        var failed = await Search(new Web(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        Assert.Equal(ScreenState.Failed, failed.State);

        var offline = await Search(new Web(_ => throw new HttpRequestException("sem rede")));
        Assert.Equal(ScreenState.Offline, offline.State);

        // É assim que o Android avisa que não há rede.
        var phone = await Search(new Web(_ => throw new WebException("Unable to resolve host", WebExceptionStatus.UnknownError)));
        Assert.Equal(ScreenState.Offline, phone.State);

        var strange = await Search(new Web(_ => Json("<html>entre na rede do hotel</html>")));
        Assert.Equal(ScreenState.Failed, strange.State);
    }

    [Fact]
    public async Task So_busca_quando_a_pessoa_para_de_digitar()
    {
        List<string> asked = [];
        var screen = new PackageScreen((words, _) => { asked.Add(words); return Task.FromResult<IReadOnlyList<Package>>([new Package(words, "1", "", 1)]); }, _clock);

        screen.Words = "s"; // uma letra só não busca
        _clock.Advance(PackageScreen.Pause);
        foreach (var words in new[] { "sq", "sql", "sqlite " })
        {
            screen.Words = words;
            _clock.Advance(PackageScreen.Pause / 2);
        }
        Assert.Empty(asked);

        _clock.Advance(PackageScreen.Pause);
        await Until(() => screen.State == ScreenState.Ready);
        Assert.Equal(["sqlite"], asked);

        screen.Words = ""; // campo limpo: volta ao convite, sem a lista antiga
        Assert.Equal(ScreenState.Waiting, screen.State);
        Assert.Empty(screen.Items);
    }

    private async Task<PackageScreen> Search(Web web)
    {
        var screen = new PackageScreen(new NugetSearch(new HttpClient(web)).FindAsync, _clock) { Words = "sqlite" };
        _clock.Advance(PackageScreen.Pause);
        await Until(() => screen.State is ScreenState.Failed or ScreenState.Offline or ScreenState.Ready);
        return screen;
    }

    private static async Task Until(Func<bool> done)
    {
        for (var i = 0; i < 400 && !done(); i++) await Task.Delay(5, TestContext.Current.CancellationToken);
        Assert.True(done());
    }
}
