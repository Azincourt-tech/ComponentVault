using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Navigation;
using ComponentVault.Core.Services.Credits;
using ComponentVault.Core.ViewModels;
using ComponentVault.Tests.Fakes;

namespace ComponentVault.Tests.Services;

public partial class CreditsTests
{
    private readonly FakeNavigation _navigation = new();
    private readonly FakeLinks _links = new();

    private static string Root([CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", ".."));

    [GeneratedRegex("""<PackageReference Include="([^"]+)"\s*/?>""")]
    private static partial Regex PackageRegex();

    private static HashSet<string> UsedPackages() =>
        [.. Directory.GetDirectories(Path.Combine(Root(), "src")).SelectMany(d => Directory.GetFiles(d, "*.csproj"))
            .SelectMany(f => PackageRegex().Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))];

    [Fact]
    public void Todo_pacote_do_projeto_esta_creditado_e_nenhum_credito_sobrou()
    {
        var used = UsedPackages();
        var credited = CreditList.All.SelectMany(c => c.Packages).ToHashSet();
        Assert.NotEmpty(used);
        Assert.True(used.IsSubsetOf(credited), "Sem crédito na tela Sobre: " + string.Join(", ", used.Except(credited)));
        Assert.True(credited.IsSubsetOf(used), "Creditado, mas fora do projeto: " + string.Join(", ", credited.Except(used)));
    }

    [Fact]
    public void Todo_credito_abre_com_o_texto_e_os_autores_no_lugar()
    {
        Assert.All(CreditList.All.Append(CreditList.App), credit =>
        {
            Assert.StartsWith("https://", credit.Url);
            Assert.NotEmpty(credit.Copyright);
            var text = CreditList.TextOf(credit);
            if (credit.TextName is null) Assert.Null(text);
            else
            {
                Assert.True(text!.Length > 500);
                Assert.DoesNotContain("{copyright}", text);
            }
            // MIT, BSD e OFL mandam levar o aviso de autoria junto do texto.
            if (credit.TextName is "mit" or "bsd-2-clause" or "bsd-3-clause" or "ofl-1.1") Assert.StartsWith(credit.Copyright, text);
        });
    }

    [Fact]
    public void Os_ids_nao_se_repetem() =>
        Assert.Equal(CreditList.All.Count, CreditList.All.Select(c => c.Id).Distinct().Count());

    [Fact]
    public void Toda_letra_do_app_tem_credito()
    {
        var fonts = Directory.GetFiles(Path.Combine(Root(), "src", "ComponentVault.App", "Resources", "Fonts"), "*.ttf").Select(f => Path.GetFileName(f).Split('-')[0]).Distinct();
        Assert.All(fonts, font => Assert.Contains(CreditList.All, c => c.Name.Replace(" ", "") == font));
    }

    [Fact]
    public async Task Sobre_mostra_todos_os_creditos_e_abre_a_licenca()
    {
        var about = new AboutViewModel(new FakeAppInfo(), _navigation, _links);
        Assert.Equal("Versão 1.2.3", about.VersionText);
        Assert.Equal(CreditList.All.Count, about.Groups.Sum(g => g.Items.Count));

        await about.OpenCreditCommand.ExecuteAsync(CreditList.Find("markdig"));
        var (route, parameters) = Assert.Single(_navigation.Calls);
        Assert.Equal((Routes.License, "markdig"), (route, parameters![Routes.Params.ComponentId]));
    }

    [Fact]
    public async Task Licenca_carrega_pelo_id_e_abre_o_site()
    {
        var license = new LicenseViewModel(_links);
        license.OnNavigatedTo(new Dictionary<string, object> { [Routes.Params.ComponentId] = "pdfsharp" });
        Assert.Equal("PDFsharp", license.Title);
        Assert.True(license.HasText && license.HasNote);

        await license.OpenSiteCommand.ExecuteAsync(null);
        Assert.Equal(["https://github.com/empira/PDFsharp"], _links.Opened);
        Assert.False(license.HasError);
    }

    [Fact]
    public async Task Sem_navegador_a_tela_mostra_o_endereco()
    {
        _links.Works = false;
        var about = new AboutViewModel(new FakeAppInfo(), _navigation, _links);
        await about.OpenCodeCommand.ExecuteAsync(null);
        Assert.Contains(CreditList.App.Url, about.ErrorMessage);
    }

    private sealed class FakeAppInfo : IAppInfoService
    {
        public string Version => "1.2.3";
    }

    private sealed class FakeLinks : ILinkService
    {
        public bool Works { get; set; } = true;
        public List<string> Opened { get; } = [];

        public Task<bool> OpenAsync(string url)
        {
            Opened.Add(url);
            return Task.FromResult(Works);
        }
    }
}
