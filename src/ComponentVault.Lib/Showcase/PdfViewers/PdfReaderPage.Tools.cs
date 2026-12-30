using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfreader.tools
/// <summary>As ferramentas do leitor: busca com destaque, ler em voz alta, copiar, compartilhar e imprimir.</summary>
public partial class PdfReaderPage
{
    private readonly List<(int Page, Rect Area, BoxView Box)> _hits = [];
    private CancellationTokenSource? _searching;
    private CancellationTokenSource? _speaking;
    private VaultTextField? _searchField;
    private Label? _searchCount;
    private Grid? _searchBar;
    private Grid? _menu;
    private int _hit = -1;
    private string? _marked;

    // ----- Busca -----

    private void OpenSearch(string text)
    {
        if (_searchBar is null)
        {
            _searchField = new VaultTextField { Placeholder = "Buscar no documento", ReturnType = ReturnType.Search };
            _searchField.Completed += (_, _) => _ = SearchAsync(_searchField.Text);
            _searchCount = new Label { FontFamily = "JakartaMedium", FontSize = 13, VerticalOptions = LayoutOptions.Center };
            _searchCount.SetThemeColor(Label.TextColorProperty, "InkSecondary");

            _searchBar = Bar(new Thickness(8), LayoutOptions.Start);
            _searchBar.SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container);
            _searchBar.ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)];
            _searchBar.ColumnSpacing = 4;
            _searchBar.Add(Round(Icon(FluentIcons.Dismiss24), "Fechar busca", () => CloseSearch()));
            _searchBar.Add(_searchField, 1);
            _searchBar.Add(_searchCount, 2);
            _searchBar.Add(Round(Icon(FluentIcons.ChevronUp24), "Resultado anterior", () => ShowHit(_hit - 1)), 3);
            _searchBar.Add(Round(Icon(FluentIcons.ChevronDown24), "Próximo resultado", () => ShowHit(_hit + 1)), 4);
            _root.Add(_searchBar);
        }

        SetBars(true);
        _searchBar.IsVisible = true;
        _searchCount!.Text = "";
        _searchField!.Text = text;
        if (text.Length > 0) _ = SearchAsync(text);
        else _searchField.Focus();
    }

    private bool CloseSearch()
    {
        if (_searchBar is not { IsVisible: true }) return false;
        _searching?.Cancel();
        ClearHits();
        _searchBar.IsVisible = false;
        return true;
    }

    // Os resultados aparecem conforme as páginas são lidas; a leitura vai para o primeiro a partir daqui.
    private async Task SearchAsync(string? text)
    {
        _searching?.Cancel();
        ClearHits();
        if (string.IsNullOrWhiteSpace(text)) return;

        var search = _searching = new CancellationTokenSource();
        var from = Math.Max(_current, 0);
        _searchCount!.Text = "…";
        await _pages.SearchAsync(text.Trim(), matches =>
        {
            foreach (var match in matches)
            {
                // Um trecho quebrado em duas linhas tem duas áreas, mas conta como um resultado.
                for (var i = 0; i < match.Areas.Count; i++)
                {
                    var box = Highlight(match.Page, match.Areas[i]);
                    if (i == 0) _hits.Add((match.Page, match.Areas[i], box));
                }
            }
            if (_hit < 0 && _hits.FindIndex(h => h.Page >= from) is >= 0 and var first) ShowHit(first);
            else UpdateCount();
        }, search.Token);

        if (search.IsCancellationRequested) return;
        if (_hits.Count == 0) _searchCount.Text = "Nada";
        else if (_hit < 0) ShowHit(0);
        SemanticScreenReader.Announce(_hits.Count == 0 ? "Nada encontrado" : $"{_hits.Count} resultados");
    }

    // As áreas vão de 0 a 1 na página: o destaque acompanha qualquer ampliação sem refazer a conta.
    private BoxView Highlight(int page, Rect area)
    {
        var box = new BoxView { Color = Color.FromArgb("#FFBA08"), Opacity = 0.42, CornerRadius = 2 };
        AbsoluteLayout.SetLayoutFlags(box, AbsoluteLayoutFlags.SizeProportional | AbsoluteLayoutFlags.PositionProportional);
        // Na posição proporcional do AbsoluteLayout, 1 é "encostado no fim", já descontado o tamanho.
        AbsoluteLayout.SetLayoutBounds(box, new Rect(
            area.Width < 1 ? area.X / (1 - area.Width) : 0, area.Height < 1 ? area.Y / (1 - area.Height) : 0, area.Width, area.Height));
        _items[page].Marks.Add(box);
        return box;
    }

    private async void ShowHit(int index)
    {
        if (_hits.Count == 0) return;
        if (_hit >= 0) { _hits[_hit].Box.Color = Color.FromArgb("#FFBA08"); _hits[_hit].Box.Opacity = 0.42; }
        _hit = (index + _hits.Count) % _hits.Count;
        var (page, area, box) = _hits[_hit];
        box.Color = Color.FromArgb("#E85D04");
        box.Opacity = 0.5;
        UpdateCount();
        if (_single && page != _shown) await GoToAsync(page, false);

        // O resultado para no terço de cima, longe das barras e do teclado; ampliado, também na largura.
        var view = _items[page].View;
        var y = SheetTop(page) + area.Y * view.HeightRequest - _scroll.Height / 3;
        var x = _zoom > 1.05 ? (_content.Width - view.WidthRequest) / 2 + area.Center.X * view.WidthRequest - _scroll.Width / 2 : _scroll.ScrollX;
        await _scroll.ScrollToAsync(Math.Max(0, x), Math.Max(0, y), !ReducedMotion.IsOn);
    }

    private void UpdateCount() => _searchCount!.Text = $"{_hit + 1} de {_hits.Count}";

    private void ClearHits()
    {
        foreach (var sheet in _items) sheet.Marks.Clear();
        _hits.Clear();
        _hit = -1;
    }

    // ----- Menu -----

    private void OpenMenu()
    {
        var rows = new VerticalStackLayout { Padding = new Thickness(0, 6) };
        if (!_options.InOrder)
        {
            AddRow(rows, FluentIcons.DocumentOnePage24, "Ir para a página…", AskPageAsync);
            AddRow(rows, FluentIcons.BookOpen24, _single ? "Rolagem contínua" : "Uma página por vez", ToggleFlowAsync);
        }
        else AddRow(rows, FluentIcons.DarkTheme24, "Trocar o papel", () => { NextPaper(); return Task.CompletedTask; });
        AddRow(rows, FluentIcons.PageFit24, _wholePage ? "Ajustar à largura" : "Ver a página inteira", ToggleFitAsync);
        if (PdfPages.ReadsText)
        {
            AddRow(rows, _speaking is null ? FluentIcons.Speaker224 : FluentIcons.SpeakerOff24, _speaking is null ? "Ouvir esta página" : "Parar de ouvir", SpeakAsync);
            AddRow(rows, FluentIcons.Copy24, "Copiar o texto da página", CopyAsync);
        }
        AddRow(rows, FluentIcons.Share24, "Compartilhar", async () => await Share.Default.RequestAsync(new ShareFileRequest(_title, new ShareFile(await FileAsync(), "application/pdf"))));
        AddRow(rows, FluentIcons.ArrowDownload24, "Baixar", async () => await PdfExport.DownloadAsync(await FileAsync()));
        if (PdfPrinter.IsSupported)
            AddRow(rows, FluentIcons.Print24, "Imprimir", async () => PdfPrinter.Print(await FileAsync(), _title, _pages.Count));
        AddRow(rows, FluentIcons.Open24, "Abrir em outro app", async () => await Launcher.Default.OpenAsync(new OpenFileRequest(_title, new ReadOnlyFile(await FileAsync(), "application/pdf"))));

        var panel = new Border
        {
            Content = rows,
            Padding = 0,
            WidthRequest = 260,
            Margin = new Thickness(0, _top.Height + 4, 12, 0),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
        };
        panel.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        panel.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");

        // Tocar fora fecha.
        _menu = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), BackgroundColor = Color.FromArgb("#4003071E"), Children = { panel } };
        _menu.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => CloseMenu()) });
        SemanticProperties.SetDescription(_menu, "Fechar o menu");
        Accessible.SetIsLayer(_menu, true);
        Accessible.SetClose(_menu, () => CloseMenu());
        _root.Add(_menu);
        if (ReducedMotion.IsOn) return;
        _menu.Opacity = 0;
        _ = _menu.FadeToAsync(1, 140);
    }

    private bool CloseMenu()
    {
        if (_menu is null) return false;
        _root.Remove(_menu);
        _menu = null;
        return true;
    }

    private void AddRow(VerticalStackLayout rows, FluentIcons icon, string text, Func<Task> action)
    {
        var label = new Label { Text = text, FontFamily = "JakartaMedium", FontSize = 15, VerticalOptions = LayoutOptions.Center };
        label.SetThemeColor(Label.TextColorProperty, "Ink");
        var row = new Grid { Padding = new Thickness(16, 0), HeightRequest = 48, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14, BackgroundColor = Colors.Transparent };
        row.Add(Icon(icon));
        row.Add(label, 1);
        row.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () =>
            {
                CloseMenu();
                try { await action(); }
                catch (Exception error) { await DisplayAlertAsync(text, error.Message, "OK"); }
            }),
        });
        SemanticProperties.SetDescription(row, text);
        rows.Add(row);
    }

    private async Task AskPageAsync()
    {
        var answer = await DisplayPromptAsync("Ir para a página", $"De 1 a {_pages.Count}", "Ir", "Cancelar", keyboard: Keyboard.Numeric, maxLength: 5);
        Immersive.Set(true); // a caixa de diálogo traz as barras do sistema de volta
        if (int.TryParse(answer, out var page)) await GoToAsync(Math.Clamp(page, 1, _pages.Count) - 1);
    }

    // Com marca d'água, o arquivo que sai do leitor também sai marcado.
    private async Task<string> FileAsync() =>
        _options.Watermark is { } mark ? _marked ??= (await PdfExport.MarkAsync(_pages, _title, mark)).Path : _pages.FilePath;

    private Task ToggleFlowAsync()
    {
        _single = _wholePage = !_single;
        _previousArrow.IsVisible = _nextArrow.IsVisible = _single;
        _zoom = 1;
        return RelayoutAsync(_current);
    }

    private Task ToggleFitAsync()
    {
        _wholePage = !_wholePage;
        _zoom = 1;
        return RelayoutAsync(_current);
    }

    private async Task CopyAsync()
    {
        var text = await _pages.TextAsync(_current);
        if (text.Length > 0) await Clipboard.Default.SetTextAsync(text);
        SemanticScreenReader.Announce(text.Length > 0 ? "Texto copiado" : "Esta página não tem texto");
        if (text.Length == 0) await DisplayAlertAsync("Sem texto", "Esta página é só imagem.", "OK");
    }

    // Lê em voz alta, em português quando o aparelho tem a voz. O menu troca para "Parar de ouvir".
    private async Task SpeakAsync()
    {
        if (_speaking is not null) { StopReading(); return; }
        var text = await _pages.TextAsync(_current);
        if (text.Length == 0) { await DisplayAlertAsync("Sem texto", "Esta página é só imagem.", "OK"); return; }

        var speaking = _speaking = new CancellationTokenSource();
        try
        {
            var voices = await TextToSpeech.Default.GetLocalesAsync();
            var voice = voices.FirstOrDefault(v => v.Language.StartsWith("pt", StringComparison.OrdinalIgnoreCase));
            await TextToSpeech.Default.SpeakAsync(text, new SpeechOptions { Locale = voice }, speaking.Token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (_speaking == speaking) _speaking = null;
        }
    }

    private void StopReading()
    {
        _speaking?.Cancel();
        _speaking = null;
    }
}
// /snippet:control.pdfreader.tools
