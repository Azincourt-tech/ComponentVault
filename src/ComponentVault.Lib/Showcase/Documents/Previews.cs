using ComponentVault.Lib.Showcase.PdfViewers;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.Documents;

internal static class SampleDocuments
{
    public const string Note = "bilhete.txt";
    public const string Route = "roteiro_de_trilha.md";
    public const string Minutes = "ata_da_reuniao.docx";
    public const string Expenses = "gastos_da_viagem.csv";
    public const string Forecast = "previsao_do_tempo.json";
    public const string Script = "tempo_de_trilha.py";
    public const string Log = "estacao.log";

    public static readonly string[] All = [Route, Minutes, SamplePdf.Guide, Expenses, Forecast, Script, Log, Note];

    public static async Task<string> TextAsync(string file)
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync(file);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}

[ShowcasePreview("docviewer.base")]
public partial class DocumentBasePreview : ContentView
{
    // snippet:docviewer.base.code
    public DocumentBasePreview()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            PlainLabel.Text = (await SampleDocuments.TextAsync(SampleDocuments.Note)).TrimEnd();
            MarkdownLabel.Text = await SampleDocuments.TextAsync(SampleDocuments.Route);
        };
    }

    private async void OnOpenClicked(object? sender, EventArgs e)
    {
        var path = await SamplePdf.PathAsync(SampleDocuments.Minutes); // copia do app para um arquivo em disco
        try
        {
            StatusLabel.Text = await Launcher.Default.OpenAsync(new OpenFileRequest("Ata da reunião", new ReadOnlyFile(path)))
                ? "Aberto em outro app" : "Nenhum app abre Word neste aparelho";
        }
        catch (Exception)
        {
            StatusLabel.Text = "Nenhum app abre Word neste aparelho";
        }
    }
    // /snippet:docviewer.base.code
}

[ShowcasePreview("docviewer.styled")]
public partial class DocumentStyledPreview : ContentView
{
    // snippet:docviewer.styled.code
    private const string Story =
        "A trilha sobe pela mata até o Lajedo, onde a vista se abre de uma vez. Dali em diante o caminho segue pela crista, com o vale de um lado e o mar de serras do outro. No fim da tarde o vento vira e a neblina chega depressa: quem conhece o lugar monta a barraca antes das cinco e guarda o último café para ver a cidade acender lá embaixo.";

    public DocumentStyledPreview()
    {
        InitializeComponent();
        Reading.Text = Preview.Text = Story;
        SizeSlider.Value = 17;
        LineSlider.Value = 1.5;
        HtmlLabel.Text = "<h3>Regras do abrigo</h3><p>O silêncio começa às <b>22h</b>. Quem chega depois entra <i>sem acender a luz</i>.</p>"
            + "<ul><li>&nbsp;Bota fica do lado de fora</li><li>&nbsp;Lixo desce com quem subiu</li></ul>";
    }

    private void OnSizeChanged(object? sender, ValueChangedEventArgs e)
    {
        Reading.FontSize = Math.Round(e.NewValue);
        SizeLabel.Text = $"{Reading.FontSize:0}";
    }

    private void OnLineChanged(object? sender, ValueChangedEventArgs e)
    {
        Reading.LineHeight = Math.Round(e.NewValue, 1);
        LineLabel.Text = $"{Reading.LineHeight:0.0}";
    }

    // A letra serifada é a do próprio sistema, então não aumenta o app.
    private void OnFontChanged(object? sender, int index) => Reading.FontFamily = index switch
    {
        1 => DeviceInfo.Platform == DevicePlatform.WinUI ? "Georgia" : "serif",
        2 => "JetBrainsMono",
        _ => "JakartaRegular",
    };

    private void OnAlignChanged(object? sender, int index) => Reading.HorizontalTextAlignment = index switch
    {
        1 => TextAlignment.Center,
        2 => TextAlignment.Justify,
        _ => TextAlignment.Start,
    };

    private void OnSpanTapped(object? sender, TappedEventArgs e) => SpanStatus.Text = "Confirmados: Nina, Rui e Célia.";

    private void OnMoreClicked(object? sender, EventArgs e)
    {
        var open = Preview.MaxLines == 3;
        Preview.MaxLines = open ? int.MaxValue : 3;
        Preview.LineBreakMode = open ? LineBreakMode.WordWrap : LineBreakMode.TailTruncation;
        MoreButton.Text = open ? "Ler menos" : "Ler mais";
    }
    // /snippet:docviewer.styled.code
}

[ShowcasePreview("docviewer.custom")]
public partial class DocumentCustomPreview : ContentView
{
    // snippet:docviewer.custom.code
    private bool _loaded;

    public DocumentCustomPreview()
    {
        InitializeComponent();
        TextSample.Markdown = """
            ## Travessia da Serra Azul

            São **42 km** em três dias, com um *único* ponto de água no segundo. A saída das ~~8h~~ 6h30 vale para todos, e o grupo se identifica por `SA-42`.

            As regras do Markdown estão em [commonmark.org](https://commonmark.org).
            """;
        ListSample.Markdown = """
            - [x] Avisar alguém do roteiro
            - [ ] Baixar o mapa
            - [ ] Carregar a bateria

            1. Mochila de 40 litros
               - capa de chuva
               - saco estanque
            2. Barraca para vento
            """;
        AlertSample.Markdown = """
            > A serra não tem pressa. Quem tem é a chuva.

            > [!NOTE]
            > O parque abre às 6h.

            > [!TIP]
            > Encha as garrafas na nascente do Lajedo.

            > [!IMPORTANT]
            > Leve documento com foto.

            > [!WARNING]
            > O trecho da crista não tem abrigo.

            > [!CAUTION]
            > Não acenda fogueira: a mata seca queima depressa.
            """;
        TableSample.Markdown = """
            | Dia | Trecho | Distância | Subida |
            |:---:|:-------|----------:|-------:|
            | 1 | Portaria até o Lajedo | 12 km | 640 m |
            | 2 | Lajedo até o Vale Seco | 18 km | 910 m |
            | 3 | Vale Seco até a Vila | 12 km | 220 m |
            """;
        var (added, removed) = Diff.Show(
            "Saída às 8h, na portaria norte.\nCada um leva 2 litros de água.\nO almoço é na cachoeira.\nVolta no domingo.",
            "Saída às 6h30, na portaria norte.\nCada um leva 3 litros de água.\nVolta no domingo.\nQuem atrasar encontra o grupo no Lajedo.");
        DiffLabel.Text = $"{added} linhas entraram e {removed} saíram.";
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_loaded) return;
        _loaded = true;
        Code.Show(await SampleDocuments.TextAsync(SampleDocuments.Script), "py");
        Json.Show(await SampleDocuments.TextAsync(SampleDocuments.Forecast));
        Table.Show(await SampleDocuments.TextAsync(SampleDocuments.Expenses));
        Log.Show(await SampleDocuments.TextAsync(SampleDocuments.Log));

        foreach (var name in SampleDocuments.All)
        {
            var path = await SamplePdf.PathAsync(name);
            if (Files.Count > 0) Files.Add(new BoxView { Style = (Style)Application.Current!.Resources["Divider"], Margin = new Thickness(64, 0, 0, 0) });
            Files.Add(Row(await DocumentFile.OpenAsync(path)));
        }
    }

    // Cada arquivo diz o que é e quanto há dentro, antes de abrir.
    private Grid Row(DocumentFile file)
    {
        var icon = new MauiIcon { Icon = file.Icon, IconSize = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        var tile = new Border { WidthRequest = 40, HeightRequest = 40, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, Content = icon };
        tile.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        var name = new Label { Text = file.Name, Style = (Style)Application.Current!.Resources["CardTitle"], LineBreakMode = LineBreakMode.MiddleTruncation };
        var details = new Label { Text = file.Details, Style = (Style)Application.Current.Resources["Caption"], LineBreakMode = LineBreakMode.TailTruncation };
        var arrow = new MauiIcon { Icon = FluentIcons.ChevronRight24, IconSize = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
        arrow.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");

        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(12, 10), BackgroundColor = Colors.Transparent };
        row.Add(tile);
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, details } }, 1);
        row.Add(arrow, 2);
        row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = OpenAsync(file.FilePath)) });
        Motion.SetPress(row, true);
        SemanticProperties.SetDescription(row, $"{file.Name}, {file.Details}");
        return row;
    }

    private async void OnPickClicked(object? sender, EventArgs e)
    {
        if (await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Documento para ler" }) is { } file) await OpenAsync(file.FullPath);
    }

    private async Task OpenAsync(string path)
    {
        try
        {
            await DocumentReaderPage.OpenAsync(Navigation, path);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Xml.XmlException or PdfOpenException)
        {
            if (Window?.Page is { } page) await page.DisplayAlertAsync("Não deu para abrir", $"{Path.GetFileName(path)} pode estar danificado ou protegido.", "OK");
        }
    }

    private void OnTasksChanged(object? sender, (int Done, int Total) tasks) => TasksLabel.Text = $"{tasks.Done} de {tasks.Total} feitas";

    private void OnExpandClicked(object? sender, EventArgs e) => Json.SetAll(true);

    private void OnCollapseClicked(object? sender, EventArgs e) => Json.SetAll(false);
    // /snippet:docviewer.custom.code
}
