using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.PdfViewers;

internal static class SamplePdf
{
    public const string Title = "Guia de trilhas";
    public const string Guide = "guia_de_trilhas.pdf";
    public const string Receipt = "recibo_com_senha.pdf"; // a senha é 1234

    // snippet:pdf.sample
    /// <summary>
    /// O PDF vai dentro do app, mas os leitores do sistema pedem um arquivo em disco: na primeira vez
    /// ele é copiado para a pasta de cache.
    /// </summary>
    public static async Task<string> PathAsync(string file)
    {
        var path = Path.Combine(FileSystem.CacheDirectory, file);
        await using var source = await FileSystem.OpenAppPackageFileAsync(file);
        using var bytes = new MemoryStream();
        await source.CopyToAsync(bytes);
        if (!File.Exists(path) || new FileInfo(path).Length != bytes.Length) await File.WriteAllBytesAsync(path, bytes.ToArray());
        return path;
    }
    // /snippet:pdf.sample
}

[ShowcasePreview("pdf.base")]
public partial class PdfBasePreview : ContentView
{
    public PdfBasePreview() => InitializeComponent();

    // snippet:pdf.base.code
    private async void OnOpenClicked(object? sender, EventArgs e)
    {
        var path = await SamplePdf.PathAsync(SamplePdf.Guide);
        try
        {
            var opened = await Launcher.Default.OpenAsync(new OpenFileRequest("Guia de trilhas", new ReadOnlyFile(path, "application/pdf")));
            StatusLabel.Text = opened ? "Aberto em outro app" : "Nenhum app abre PDF neste aparelho";
        }
        catch (Exception)
        {
            StatusLabel.Text = "Nenhum app abre PDF neste aparelho";
        }
    }
    // /snippet:pdf.base.code
}

[ShowcasePreview("pdf.styled")]
public partial class PdfStyledPreview : ContentView
{
    // snippet:pdf.styled.code
    private PdfPages? _pages;
    private int _index;
    private int _request;

    public PdfStyledPreview()
    {
        InitializeComponent();
        Loaded += async (_, _) => await OpenAsync();
        Unloaded += (_, _) => { _pages?.Dispose(); _pages = null; };

        PrintButton.IsVisible = PdfPrinter.IsSupported;

        // Deslizar vira a página; com a página ampliada, o dedo passa a arrastar dentro dela.
        AddSwipe(SwipeDirection.Left, 1);
        AddSwipe(SwipeDirection.Right, -1);
        Drag.SetAxis(PageImage, DragAxis.Horizontal);
        PageImage.ZoomChanged += (_, zoom) => Drag.SetAxis(PageImage, zoom > 1.05 ? DragAxis.Both : DragAxis.Horizontal);
    }

    private async Task OpenAsync()
    {
        if (_pages is not null) return;
        try
        {
            _pages = await PdfPages.OpenAsync(await SamplePdf.PathAsync(SamplePdf.Guide));
            FitPage();
            await ShowAsync(_index, 0);
            await ShowPapersAsync();
        }
        catch (PdfOpenException error)
        {
            PositionLabel.Text = error.Message;
        }
    }

    private void AddSwipe(SwipeDirection direction, int step)
    {
        var swipe = new SwipeGestureRecognizer { Direction = direction };
        swipe.Swiped += (_, _) => { if (PageImage.Zoom <= 1.05) Turn(step); };
        PageImage.GestureRecognizers.Add(swipe);
    }

    private void OnPreviousTapped(object? sender, TappedEventArgs e) => Turn(-1);

    private void OnNextTapped(object? sender, TappedEventArgs e) => Turn(1);

    private void Turn(int step)
    {
        if (_pages is null || _index + step < 0 || _index + step >= _pages.Count) return;
        _ = ShowAsync(_index + step, step);
    }

    // A página sai para o lado de onde o dedo foi, e a nova entra do outro.
    private async Task ShowAsync(int index, int step)
    {
        if (_pages is null) return;
        _index = index;
        var request = ++_request;
        PositionLabel.Text = $"Página {index + 1} de {_pages.Count}";
        SemanticProperties.SetDescription(PageImage, PositionLabel.Text);
        PreviousButton.Opacity = index > 0 ? 1 : 0.4;
        NextButton.Opacity = index < _pages.Count - 1 ? 1 : 0.4;

        // Desenhada com o dobro da largura: continua nítida quando ampliada.
        var pixels = (int)Math.Clamp(Paper.WidthRequest * DeviceDisplay.MainDisplayInfo.Density * 2, 800, 2000);
        var animate = step != 0 && !ReducedMotion.IsOn;
        var leaving = animate ? Task.WhenAll(PageImage.FadeToAsync(0, 120), PageImage.TranslateToAsync(-24 * step, 0, 120, Easing.CubicIn)) : Task.CompletedTask;
        var source = await _pages.RenderAsync(index, pixels);
        await leaving;
        if (source is null || request != _request) return;

        PageImage.Reset();
        PageImage.Source = source;
        PageImage.TranslationX = animate ? 24 * step : 0;
        await Task.WhenAll(PageImage.FadeToAsync(1, animate ? 160u : 0u), PageImage.TranslateToAsync(0, 0, animate ? 160u : 0u, Easing.CubicOut));
    }

    // A mesma página nos três papéis, lado a lado.
    private async Task ShowPapersAsync()
    {
        foreach (var (image, paper) in new[] { (WhitePaper, PdfPaper.White), (SepiaPaper, PdfPaper.Sepia), (NightPaper, PdfPaper.Night) })
        {
            if (_pages is null) return;
            image.Source = await _pages.RenderAsync(2, 480, paper);
        }
    }

    // Abre a tela de impressão com o próprio arquivo.
    private void OnPrintClicked(object? sender, EventArgs e)
    {
        if (_pages is not null) PdfPrinter.Print(_pages.FilePath, SamplePdf.Title, _pages.Count);
    }

    private async void OnShareClicked(object? sender, EventArgs e)
    {
        if (_pages is not null) await Share.Default.RequestAsync(new ShareFileRequest(SamplePdf.Title, new ShareFile(_pages.FilePath, "application/pdf")));
    }
    // /snippet:pdf.styled.code

    private void OnPaperSizeChanged(object? sender, EventArgs e)
    {
        if (sender is Border { Width: > 0 } paper && Math.Abs(paper.HeightRequest - paper.Width * 842 / 595) > 1) paper.HeightRequest = paper.Width * 842 / 595;
    }

    private void OnDeskSizeChanged(object? sender, EventArgs e) => FitPage();

    // A folha inteira aparece: enche a largura no celular e para em 600 de altura numa janela larga.
    private void FitPage()
    {
        if (Desk.Width <= 0) return;
        var ratio = _pages is { Count: > 0 } ? _pages.Sizes[_index].Height / _pages.Sizes[_index].Width : 842.0 / 595;
        var width = Math.Round(Math.Min(Desk.Width - 32, 600 / ratio));
        if (Math.Abs(Paper.WidthRequest - width) < 1) return;
        Paper.WidthRequest = width;
        Paper.HeightRequest = Math.Round(width * ratio);
    }
}

[ShowcasePreview("pdf.custom")]
public partial class PdfCustomPreview : ContentView
{
    // snippet:pdf.custom.code
    private PdfPages? _pages;
    private PdfReading _reading = new(SamplePdf.Guide);
    private PdfReading _order = new($"{SamplePdf.Guide}.order");
    private CancellationTokenSource? _marking;
    private string? _path;
    private string _title = SamplePdf.Title;
    private CancellationTokenSource? _searching;
    private bool _busy;

    public PdfCustomPreview()
    {
        InitializeComponent();
        SearchArea.IsVisible = PdfPages.ReadsText;
        NoSearchLabel.IsVisible = !PdfPages.ReadsText;
        ShowMarkNote();
        // Enquanto o leitor está aberto por cima, o documento continua aberto: é o mesmo que ele usa.
        Loaded += async (_, _) => { if (_pages is null) await LoadAsync(_path ?? await SamplePdf.PathAsync(SamplePdf.Guide), _title); };
        Unloaded += (_, _) => { if (!Modal.IsOpen) CloseDocument(); };
    }

    // ----- Continuar lendo -----

    private async Task LoadAsync(string path, string title)
    {
        try
        {
            var pages = await PdfPages.OpenAsync(path);
            CloseDocument();
            (_pages, _path, _title, _reading) = (pages, path, title, new PdfReading(Path.GetFileName(path)));
            _order = new PdfReading($"{Path.GetFileName(path)}.order");
            ErrorLabel.IsVisible = false;
            TitleLabel.Text = title;
            Results.Clear();
            UpdateProgress();
            Cover.Source = await pages.RenderAsync(0, 480);
            await BuildGridAsync(pages);
            await ShowMarkAsync();
        }
        catch (PdfOpenException error)
        {
            // O documento que já estava aberto continua na tela.
            ErrorLabel.Text = error.Message;
            ErrorLabel.IsVisible = true;
        }
    }

    // Já leu tudo: recomeça do início.
    private void OnReadClicked(object? sender, EventArgs e) =>
        _ = ReadAsync(_pages, _title, _reading, new() { Start = ResumePage });

    private int ResumePage => _reading.Page >= _pages?.Count - 1 ? 0 : _reading.Page;

    // ----- Três jeitos de ler -----

    private void OnContinuousTapped(object? sender, EventArgs e) => _ = ReadAsync(_pages, _title, _reading, new() { Start = ResumePage });

    private void OnSingleTapped(object? sender, EventArgs e) => _ = ReadAsync(_pages, _title, _reading, new() { Start = ResumePage, SinglePage = true });

    // A leitura obrigatória guarda o próprio andamento, separado da leitura livre.
    private void OnOrderTapped(object? sender, EventArgs e)
    {
        if (_pages is null) return;
        if (_order.Released >= _pages.Count) _order.Released = 0; // concluída: tocar recomeça
        _ = ReadAsync(_pages, _title, _order, new() { Start = _order.Released, InOrder = true, SecondsPerPage = 4 });
    }

    private void UpdateOrder(int count) => OrderLabel.Text = _order.Released switch
    {
        0 => "Quatro segundos por página, sem pular",
        var read when read >= count => TapWord.Say("Leitura concluída. Toque para recomeçar"),
        var read => $"{read} de {count} páginas lidas",
    };

    private async Task ReadAsync(PdfPages? pages, string title, PdfReading reading, PdfReaderOptions options, Action? closed = null)
    {
        if (_busy || pages is null || Popups.PageLocator.FindPage(this) is not { } host) return;
        _busy = true;
        var reader = new PdfReaderPage(pages, title, reading, options);
        reader.Closed += (_, _) => { UpdateProgress(); closed?.Invoke(); };
        await Modal.PushAsync(host.Navigation, reader);
        _busy = false;
    }

    private async void OnPickClicked(object? sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "PDF para ler", FileTypes = FilePickerFileType.Pdf });
        if (file is not null) await LoadAsync(file.FullPath, Path.GetFileNameWithoutExtension(file.FileName));
    }

    private void UpdateProgress()
    {
        if (_pages is not { } pages) return;
        var page = _reading.Page;
        var marks = _reading.Marks;
        var last = pages.Count - 1;
        InfoLabel.Text = (pages.Count == 1 ? "1 página" : $"{pages.Count} páginas")
            + marks.Count switch { 0 => "", 1 => " · 1 marcada", var n => $" · {n} marcadas" };
        ProgressLabel.Text = page == 0 ? "Ainda não começou" : page >= last ? "Leitura concluída" : $"Parou na página {page + 1}";
        ReadButton.Text = page == 0 ? "Ler" : page >= last ? "Ler de novo" : "Continuar";
        UpdateOrder(pages.Count);
        ReadProgress.Progress = page == 0 ? 0 : (page + 1.0) / pages.Count;
        for (var i = 0; i < PageGrid.Children.Count; i++)
        {
            if (PageGrid.Children[i] is VerticalStackLayout { Children: [_, Label number] }) number.Text = marks.Contains(i) ? $"{i + 1} · marcada" : $"{i + 1}";
        }
    }

    // ----- Buscar sem abrir o documento -----

    private async void OnSearch(object? sender, EventArgs e)
    {
        _searching?.Cancel();
        Results.Clear();
        if (_pages is not { } pages || string.IsNullOrWhiteSpace(SearchField.Text)) return;

        var search = _searching = new CancellationTokenSource();
        var text = SearchField.Text.Trim();
        var total = 0;
        await pages.SearchAsync(text, matches =>
        {
            total += matches.Count;
            AddResult(pages, matches[0].Page, matches.Count, text);
        }, search.Token);
        if (!search.IsCancellationRequested && total == 0) Results.Add(new Label { Style = (Style)Application.Current!.Resources["Caption"], Text = $"Nada sobre “{text}”." });
    }

    private void AddResult(PdfPages pages, int page, int count, string text)
    {
        var title = new Label { Text = $"Página {page + 1}", FontFamily = "JakartaSemiBold", FontSize = 15, VerticalOptions = LayoutOptions.Center };
        title.SetThemeColor(Label.TextColorProperty, "Ink");
        var hits = new Label { Text = count == 1 ? "1 trecho" : $"{count} trechos", FontFamily = "JakartaRegular", FontSize = 14, VerticalOptions = LayoutOptions.Center };
        hits.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        row.Add(title);
        row.Add(hits, 1);
        var frame = new Border { Content = row, Padding = new Thickness(16, 0), HeightRequest = 48, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 } };
        frame.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        frame.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = ReadAsync(pages, _title, _reading, new() { Start = page, Search = text })) });
        Motion.SetPress(frame, true);
        SemanticProperties.SetDescription(frame, $"{title.Text}, {hits.Text}");
        Results.Add(frame);
    }

    // ----- Todas as páginas numa grade -----

    private async Task BuildGridAsync(PdfPages pages)
    {
        const int limit = 12; // num documento longo, a grade mostra o começo; o resto está no leitor
        var columns = Adaptive.Current.IsCompact ? 3 : 6;
        PageGrid.Clear();
        PageGrid.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        PageGrid.RowDefinitions = [.. Enumerable.Range(0, (Math.Min(pages.Count, limit) + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var i = 0; i < Math.Min(pages.Count, limit); i++)
        {
            var page = i;
            var ratio = pages.Sizes[i].Height / pages.Sizes[i].Width;
            var image = new Image { Aspect = Aspect.AspectFill };
            var paper = new Border { Content = image, Padding = 0, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 6 }, BackgroundColor = Colors.White };
            paper.SetThemeBrush(Border.StrokeProperty, "Hairline");
            paper.SizeChanged += (_, _) => { if (Math.Abs(paper.HeightRequest - paper.Width * ratio) > 1) paper.HeightRequest = paper.Width * ratio; };
            paper.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = ReadAsync(pages, _title, _reading, new() { Start = page })) });
            Motion.SetPress(paper, true);
            SemanticProperties.SetDescription(paper, $"Abrir na página {i + 1}");
            var number = new Label { Style = (Style)Application.Current!.Resources["Caption"], HorizontalOptions = LayoutOptions.Center };
            PageGrid.Add(new VerticalStackLayout { Spacing = 6, Children = { paper, number } }, i % columns, i / columns);
        }
        UpdateProgress();
        for (var i = 0; i < PageGrid.Children.Count && ReferenceEquals(pages, _pages); i++)
        {
            if (PageGrid.Children[i] is VerticalStackLayout { Children: [Border { Content: Image image }, _] }) image.Source = await pages.RenderAsync(i, 360);
        }
    }

    // ----- Marca d'água -----

    private PdfWatermark Mark => new((MarkField.Text ?? "").Trim(), MarkStyle.SelectedIndex == 1, MarkKind.SelectedIndex == 1);

    // Espera a pessoa parar de digitar: cada letra redesenharia a página.
    private async void OnMarkChanged(object? sender, EventArgs e)
    {
        _marking?.Cancel();
        var marking = _marking = new CancellationTokenSource();
        await Task.Delay(250);
        if (!marking.IsCancellationRequested) await ShowMarkAsync();
    }

    private void OnMarkStyleChanged(object? sender, int index) => _ = ShowMarkAsync();

    private void OnMarkKindChanged(object? sender, int index) => ShowMarkNote();

    // A escolha é uma troca, e quem baixa precisa saber qual.
    private void ShowMarkNote() => MarkNote.Text = MarkKind.SelectedIndex == 1
        ? "A marca faz parte da foto da página e não sai mais. O texto não se seleciona nem se busca, e os links param de funcionar."
        : TapWord.Say("Dá para selecionar, buscar e tocar nos links. Num editor de PDF, a marca pode ser retirada.");

    private async Task ShowMarkAsync()
    {
        if (_pages is not { } pages) return;
        var page = Math.Min(2, pages.Count - 1);
        if (await pages.RenderAsync(page, 760, watermark: Mark) is { } image) MarkPreview.Source = image;
        MarkDownload.IsEnabled = MarkRead.IsEnabled = Mark.Text.Length > 0;
    }

    private async void OnMarkDownload(object? sender, EventArgs e)
    {
        if (_pages is not { } pages) return;
        MarkDownload.IsEnabled = false;
        try
        {
            var mark = Mark;
            (MarkStatus.IsVisible, MarkStatus.Text) = (true, "Marcando…");
            var copy = await PdfExport.MarkAsync(pages, _title, mark, i => MarkStatus.Text = $"Marcando página {i + 1} de {pages.Count}…");
            var kilobytes = new FileInfo(copy.Path).Length / 1024d;
            var size = kilobytes < 1000 ? $"{kilobytes:0} KB" : $"{kilobytes / 1024:0.0} MB";
            var kept = copy.KeepsText ? "com o texto" : mark.AsImage ? "em imagem" : "em imagem, porque este PDF não se deixa editar";
            MarkStatus.Text = await PdfExport.DownloadAsync(copy.Path) is { } saved ? $"Salvo: {Path.GetFileName(saved)}, {size}, {kept}." : "Download cancelado";
        }
        catch (Exception error)
        {
            MarkStatus.Text = $"Não foi possível salvar: {error.Message}";
        }
        MarkDownload.IsEnabled = true;
    }

    private void OnMarkRead(object? sender, EventArgs e) =>
        _ = ReadAsync(_pages, _title, _reading, new() { Start = ResumePage, Watermark = Mark });

    // ----- Documento com senha -----

    private async void OnUnlock(object? sender, EventArgs e)
    {
        try
        {
            var pages = await PdfPages.OpenAsync(await SamplePdf.PathAsync(SamplePdf.Receipt), PasswordField.Text);
            PasswordField.State = FieldState.Normal;
            PasswordField.Hint = "Aberto. A senha não fica guardada.";
            PasswordField.Text = "";
            await ReadAsync(pages, "Recibo de reserva", new PdfReading(SamplePdf.Receipt), new(), closed: pages.Dispose);
        }
        catch (PdfOpenException error)
        {
            PasswordField.State = FieldState.Error;
            PasswordField.Hint = error.Message;
        }
    }

    private void CloseDocument()
    {
        _searching?.Cancel();
        _marking?.Cancel();
        _pages?.Dispose();
        _pages = null;
    }
    // /snippet:pdf.custom.code
}
