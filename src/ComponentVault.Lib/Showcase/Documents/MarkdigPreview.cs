using System.Globalization;
using System.Text;
using ComponentVault.Lib.Showcase.PdfViewers;
using ComponentVault.Lib.Theming;
using Markdig;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.Documents;

[ShowcasePreview("docviewer.markdig")]
public partial class DocumentMarkdigPreview : ContentView
{
    // snippet:docviewer.markdig.code
    // DisableHtml: o HTML escrito no meio do Markdown vira texto. Sem isso, um documento de fora poderia
    // trazer scripts para dentro do app.
    private static readonly MarkdownPipeline Full = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions() // tabelas, notas, tarefas, definições, abreviações, figuras, sumários...
        .UseEmojiAndSmiley()
        .UseSmartyPants()        // aspas curvas, travessões e reticências
        .DisableHtml()
        .Build();

    private static readonly MarkdownPipeline Standard = new MarkdownPipelineBuilder().DisableHtml().Build();

    public DocumentMarkdigPreview()
    {
        InitializeComponent();
        Render();
    }

    // O título dos avisos vem em inglês, sem opção de trocar.
    private string Html => new[] { ("Note", "Nota"), ("Tip", "Dica"), ("Important", "Importante"), ("Warning", "Atenção"), ("Caution", "Cuidado") }
        .Aggregate(Markdown.ToHtml(Sample, Mode.SelectedIndex == 0 ? Full : Standard), (html, name) => html.Replace($"</svg>{name.Item1}</p>", $"</svg>{name.Item2}</p>"));

    private void Render() => Browser.Source = new HtmlWebViewSource { Html = Document(Html) };

    private void OnModeChanged(object? sender, int index) => Render();

    // A WebView não cresce com o conteúdo: a altura vem da própria página.
    private async void OnNavigated(object? sender, WebNavigatedEventArgs e)
    {
        for (var i = 0; i < 3; i++)
        {
            var height = await Browser.EvaluateJavaScriptAsync("document.body.offsetHeight.toString()");
            if (double.TryParse(height?.Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels) && pixels > 0) Browser.HeightRequest = pixels;
            await Task.Delay(200); // as letras podem mudar a altura depois da primeira medida
        }
    }

    // Link do documento abre no navegador, não dentro do quadro.
    private void OnNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return;
        e.Cancel = true;
        _ = Launcher.Default.OpenAsync(uri);
    }

    // O estilo usa os tokens do tema. A política de conteúdo proíbe scripts, inclusive em links.
    private static string Document(string body)
    {
        static string Css(string key)
        {
            var c = ThemeColors.Resolve(key, Colors.Gray);
            return string.Create(CultureInfo.InvariantCulture, $"rgba({c.Red * 255:0},{c.Green * 255:0},{c.Blue * 255:0},{c.Alpha:0.##})");
        }

        return $$"""
            <!DOCTYPE html><html lang="pt-BR"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; img-src data:">
            <style>
            html{background:{{Css("SurfaceOpaque")}};color:{{Css("Ink")}};font:16px/1.55 system-ui,sans-serif;overflow-x:hidden}
            body{margin:0;padding:4px 20px 20px;overflow-wrap:anywhere;display:flow-root}
            h1,h2,h3{line-height:1.25;margin:1.3em 0 .5em}h1{font-size:1.6em}h2{font-size:1.25em}h3{font-size:1.1em}
            a{color:{{Css("AccentText")}}}
            code{font:.88em ui-monospace,monospace;background:{{Css("SurfaceAlt")}};padding:.1em .35em;border-radius:5px}
            pre{background:{{Css("SurfaceAlt")}};padding:14px;border-radius:12px;overflow-x:auto}pre code{background:none;padding:0}
            table{border-collapse:collapse;display:block;overflow-x:auto;overflow-wrap:normal}
            th,td{padding:8px 12px;border:1px solid {{Css("HairlineStrong")}}}th{background:{{Css("SurfaceAlt")}}}
            blockquote,.markdown-alert{margin:1em 0;padding:.1em 16px;border-left:3px solid {{Css("Accent")}};color:{{Css("InkSecondary")}}}
            .markdown-alert{border:0;border-radius:12px;background:{{Css("InfoTint")}};color:{{Css("Ink")}}}
            .markdown-alert-tip{background:{{Css("SuccessTint")}}}.markdown-alert-warning{background:{{Css("WarningTint")}}}
            .markdown-alert-title{font-weight:600}.markdown-alert svg{width:16px;height:16px;fill:currentColor;vertical-align:-3px;margin-right:6px}
            mark{background:{{Css("WarningTint")}};color:{{Css("WarningText")}}}
            dt{font-weight:600}dd{margin:0 0 .6em 1.2em}figure{margin:1em 0}figcaption,.footnotes{color:{{Css("InkSecondary")}};font-size:.88em}
            input[type=checkbox]{accent-color:{{Css("Accent")}};width:17px;height:17px;vertical-align:-3px}
            .contains-task-list{list-style:none;padding-left:0}hr{border:0;border-top:1px solid {{Css("HairlineStrong")}}}
            abbr{text-decoration:underline dotted}
            </style></head><body>{{body}}</body></html>
            """;
    }

    private async void OnCopyClicked(object? sender, EventArgs e)
    {
        await Clipboard.Default.SetTextAsync(Html);
        StatusLabel.Text = "HTML copiado";
    }

    private async void OnDownloadClicked(object? sender, EventArgs e)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, "documento.html");
        await File.WriteAllTextAsync(path, Document(Html), Encoding.UTF8);
        try { StatusLabel.Text = await PdfExport.DownloadAsync(path) is null ? "Nada foi salvo" : "Arquivo salvo"; }
        catch (Exception error) { StatusLabel.Text = $"Não deu para salvar: {error.Message}"; }
    }
    // /snippet:docviewer.markdig.code

    // snippet:docviewer.markdig.sample
    private const string Sample = """
        ## Tabela

        | Dia | Trecho | Distância |
        |:---:|:-------|----------:|
        | 1 | Portaria até o Lajedo | 12 km |
        | 2 | Lajedo até o Vale Seco | 18 km |

        ## Tarefas e avisos

        - [x] Avisar alguém do roteiro
        - [ ] Baixar o mapa

        > [!TIP]
        > Encha as garrafas na nascente.

        > [!WARNING]
        > O trecho da crista não tem abrigo.

        ## Marcas no texto

        ==Destaque==, ++inserido++, ~~riscado~~, H~2~O, 10 m^2^ e "aspas curvas"... :sunrise_over_mountains: :boot:

        ## Definições

        Crista
        :   A linha mais alta de uma serra.

        Lajedo
        :   Área de pedra lisa, sem mata.

        ## Abreviação e nota de rodapé

        *[ICMBio]: Instituto Chico Mendes de Conservação da Biodiversidade

        A visita segue as regras do ICMBio[^regras].

        [^regras]: Confira antes de sair: elas mudam na seca.

        ## Lista com letras

        a. Mochila
        b. Barraca
        c. Comida

        ## Figura com legenda

        ^^^
        ```
           /\      /\
          /  \  /\/  \
         /    \/      \
        ```
        ^^^ Perfil da travessia, da portaria à vila

        ## Código

        ```python
        print(tempo_de_trilha(18, 910))  # 6.0
        ```
        """;
    // /snippet:docviewer.markdig.sample
}
