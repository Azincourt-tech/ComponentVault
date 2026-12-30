using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Showcase.PdfViewers;
using ComponentVault.Lib.Showcase.Segmented;
using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.documentreader.tools
/// <summary>As ferramentas do leitor: busca, sumário, letra e papel, ouvir, copiar, compartilhar e baixar.</summary>
public partial class DocumentReaderPage
{
    private readonly List<(TextPiece Piece, int Index, int Start)> _hits = [];
    private List<(int Block, int Nth)> _places = []; // os resultados num documento em lista: em que bloco, e qual dentro dele
    private VaultTextField? _searchField;
    private Label? _searchCount;
    private Grid? _searchBar;
    private Grid? _overlay;
    private CancellationTokenSource? _speaking;
    private string _term = "";
    private int _hit = -1;
    private int _typed;
    private int _searching;
    private int _searched; // quantos trechos da tela já foram olhados
    private int _total; // resultados no arquivo todo, quando nem tudo está montado
    private bool _looking;

    // ----- Busca -----

    private void OpenSearch()
    {
        if (_searchBar is null)
        {
            _searchField = new VaultTextField { Placeholder = "Buscar no documento", ReturnType = ReturnType.Search };
            _searchField.Completed += (_, _) => { if (_hits.Count + _places.Count > 0 && _term == _searchField.Text?.Trim()) NextHit(); else Search(); };
            _searchField.TextChanged += async (_, _) =>
            {
                // Procura enquanto a pessoa digita, com uma pausa para não refazer a cada letra.
                var typed = ++_typed;
                await Task.Delay(300);
                if (typed == _typed) Search();
            };
            _searchCount = Text("", "InkSecondary", 13, "JakartaMedium");
            _searchBar = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container), Padding = new Thickness(8, 4, 8, 4), ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = 4 };
            _searchBar.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
            _searchBar.Add(OnTap(Round(Icon(FluentIcons.Dismiss24), "Fechar busca"), () => CloseSearch()));
            _searchBar.Add(_searchField, 1);
            _searchBar.Add(_searchCount, 2);
            _searchBar.Add(OnTap(Round(Icon(FluentIcons.ChevronUp24), "Resultado anterior"), () => ShowHit(_hit - 1)), 3);
            _searchBar.Add(OnTap(Round(Icon(FluentIcons.ChevronDown24), "Próximo resultado"), NextHit), 4);
            _root.Add(_searchBar);
        }
        _searchBar.IsVisible = true;
        _searchField!.Focus();
    }

    private bool CloseSearch()
    {
        if (_searchBar is not { IsVisible: true }) return false;
        _typed++;
        _searchBar.IsVisible = false;
        _searchField!.Text = "";
        ClearHits();
        _table?.Filter(null);
        return true;
    }

    private async void Search()
    {
        ClearHits();
        _term = _searchField?.Text?.Trim() ?? "";

        // Na planilha, buscar filtra as linhas.
        if (_table is { } table)
        {
            var rows = table.Filter(_term);
            _searchCount!.Text = _term.Length == 0 ? "" : rows == 1 ? "1 linha" : $"{rows} linhas";
            return;
        }
        if (_term.Length == 0) return;

        var version = _searching;
        if (_document is { } document)
        {
            var (blocks, wanted) = (document.Blocks, _term);
            _searchCount!.Text = "…";
            var places = await Task.Run(() => blocks.SelectMany((block, index) =>
                Enumerable.Range(0, DocText.Pieces(block).Sum(text => TextPiece.Find(text, wanted).Count)).Select(nth => (Block: index, Nth: nth))).ToList());
            if (version != _searching || _closing) return;
            _places = places;
            SemanticScreenReader.Announce(places.Count == 0 ? "Nada encontrado" : $"{places.Count} resultados");
            if (places.Count == 0) { _searchCount!.Text = "Nada"; return; }
            // Começa pelo primeiro a partir do que está na tela.
            var here = document.BlockAt(0);
            ShowPlace(Math.Max(0, places.FindIndex(p => p.Block >= here)));
            return;
        }
        _openTree?.Invoke();
        if (!_isComplete())
        {
            // Conta no texto inteiro, fora da tela: montar um arquivo grande só para contar travaria o celular.
            var (text, term) = (_allText(), _term);
            _searchCount!.Text = "…";
            _total = await Task.Run(() => TextPiece.Find(text, term).Count);
            if (version != _searching || _closing) return;
        }

        FindInNew();
        // Começa pelo primeiro a partir do que está na tela; se estiver mais adiante, monta até chegar nele.
        var first = _hits.FindIndex(h => Top(h.Piece.Label) + h.Piece.Label.Height >= _scroll.ScrollY);
        if (first < 0 && _total > _hits.Count)
        {
            var known = _hits.Count;
            if (await FindMoreAsync()) first = known;
            if (version != _searching || _closing) return;
        }
        SemanticScreenReader.Announce(_hits.Count == 0 ? "Nada encontrado" : $"{Math.Max(_total, _hits.Count)} resultados");
        if (_hits.Count == 0) _searchCount!.Text = "Nada";
        else ShowHit(Math.Max(0, first));
    }

    // Procura nos trechos que ainda não foram olhados e pinta o que achar.
    private void FindInNew()
    {
        var pieces = _pieces();
        for (; _searched < pieces.Count; _searched++)
        {
            var piece = pieces[_searched];
            var found = piece.Find(_term);
            for (var i = 0; i < found.Count; i++) _hits.Add((piece, i, found[i].Start));
            if (found.Count > 0) piece.Paint(_term);
        }
    }

    // Monta mais do arquivo, em partes, até aparecer outro resultado. A tela fica livre entre uma parte e outra.
    private async Task<bool> FindMoreAsync()
    {
        var (version, known) = (_searching, _hits.Count);
        FindInNew(); // a pessoa pode ter tocado em "Mostrar mais"
        while (_hits.Count == known && _showMore())
        {
            FindInNew();
            await Task.Delay(32);
            if (version != _searching || _closing) return false;
        }
        return _hits.Count > known;
    }

    private async void NextHit()
    {
        if (_places.Count > 0) { ShowPlace(_hit + 1); return; }
        if (_hits.Count == 0 || _looking) return;
        if (_hit + 1 < _hits.Count || _isComplete()) { ShowHit(_hit + 1); return; }
        _looking = true;
        var version = _searching;
        var more = await FindMoreAsync();
        _looking = false;
        if (version == _searching && !_closing) ShowHit(more ? _hit + 1 : 0);
    }

    // O filtro ou a quebra de linha mudou o que está na tela.
    private void SearchAgain()
    {
        if (_searchBar is { IsVisible: true }) Search();
        else ClearHits();
    }

    private async void ShowHit(int index)
    {
        if (_places.Count > 0) { ShowPlace(index); return; }
        if (_hits.Count == 0) return;
        var before = _hit;
        _hit = index = (index + _hits.Count) % _hits.Count;
        var (piece, inside, start) = _hits[_hit];
        if (before >= 0 && _hits[before].Piece != piece) _hits[before].Piece.Paint(_term);
        piece.Paint(_term, inside);
        var total = _isComplete() ? _hits.Count : Math.Max(_total, _hits.Count);
        _searchCount!.Text = $"{_hit + 1} de {total}{(_file.Truncated ? "+" : "")}"; // "+": o arquivo é maior do que o que foi lido

        // No código, um Label tem várias linhas: a altura sai da linha do resultado.
        var lines = piece.Text.AsSpan().Count('\n');
        var part = lines > 0 ? (double)piece.Text.AsSpan(0, start).Count('\n') / (lines + 1) : (double)start / Math.Max(1, piece.Text.Length);
        for (var wait = 0; wait < 40 && piece.Label.Height <= 0; wait++) await Task.Delay(25); // acabou de entrar: espera ter lugar na tela
        await Task.Delay(16);
        if (_hit != index) return;
        await ScrollToAsync(Top(piece.Label) + part * piece.Label.Height - _scroll.Height / 3);
    }

    private void ShowPlace(int index)
    {
        if (_document is not { } document) return;
        _hit = (index + _places.Count) % _places.Count;
        var (block, nth) = _places[_hit];
        _searchCount!.Text = $"{_hit + 1} de {_places.Count}{(_file.Truncated ? "+" : "")}";
        document.Mark(_term, block, nth);
        _ = document.GoToHitAsync(block, nth, document.Height / 3);
    }

    private void ClearHits()
    {
        if (_places.Count > 0) _document?.Mark(null);
        _places = [];
        _searching++; // para uma busca que ainda esteja montando o resto
        foreach (var piece in _hits.Select(h => h.Piece).Distinct()) piece.Paint();
        _hits.Clear();
        _hit = -1;
        _searched = _total = 0;
        if (_searchCount is not null) _searchCount.Text = "";
    }

    // ----- Painéis -----

    private void OpenOverlay(View content, LayoutOptions horizontal, LayoutOptions vertical, Thickness margin, double width)
    {
        CloseOverlay();
        var panel = new Border
        {
            Content = content,
            Padding = 0,
            Margin = margin,
            HorizontalOptions = horizontal,
            VerticalOptions = vertical,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
        };
        if (width > 0) panel.WidthRequest = Math.Min(width, _root.Width - margin.HorizontalThickness);
        panel.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        panel.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");
        panel.GestureRecognizers.Add(new TapGestureRecognizer()); // tocar no painel não fecha
        AutomationProperties.SetIsInAccessibleTree(panel, false);

        _overlay = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), BackgroundColor = Color.FromArgb("#4003071E"), Children = { panel } };
        _overlay.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => CloseOverlay()) });
        SemanticProperties.SetDescription(_overlay, "Fechar o painel");
        Accessible.SetIsLayer(_overlay, true);
        Accessible.SetClose(_overlay, () => CloseOverlay());
        Grid.SetRowSpan(_overlay, 2);
        _root.Add(_overlay);
        if (ReducedMotion.IsOn) return;
        _overlay.Opacity = 0;
        _ = _overlay.FadeToAsync(1, 140);
    }

    private bool CloseOverlay()
    {
        if (_overlay is null) return false;
        _root.Remove(_overlay);
        _overlay = null;
        return true;
    }

    // Os títulos do documento, com o da parte em que a leitura está em destaque.
    private void OpenOutline()
    {
        if (_document is not { } document) return;
        var here = document.BlockAt(document.Height / 3);
        var current = Math.Max(0, document.Headings.Count(h => h.Block <= here) - 1);
        var least = document.Headings.Min(h => h.Heading.Level);
        // Um livro tem centenas de títulos: a lista só monta os que aparecem.
        var rows = new CollectionView
        {
            ItemsSource = Enumerable.Range(0, document.Headings.Count).ToList(),
            ItemTemplate = new DataTemplate(() =>
            {
                var cell = new ContentView();
                cell.BindingContextChanged += (_, _) => { if (cell.BindingContext is int index) cell.Content = Row(index); };
                return cell;
            }),
            Margin = new Thickness(0, 10),
            HeightRequest = Math.Min(document.Headings.Count * 44, _root.Height * 0.65),
        };
        OpenOverlay(rows, LayoutOptions.End, LayoutOptions.Start, new Thickness(12, _top.Height + 4, 12, 12), 320);
        rows.Loaded += (_, _) => rows.ScrollTo(current, position: ScrollToPosition.Center, animate: false);

        Grid Row(int index)
        {
            var (heading, block) = document.Headings[index];
            var on = index == current;
            var label = Text(DocText.Plain(heading.Runs), on ? "AccentText" : heading.Level - least > 1 ? "InkSecondary" : "Ink", 15, on || heading.Level == least ? "JakartaSemiBold" : "JakartaRegular");
            var row = new Grid { HeightRequest = 44, Padding = new Thickness(20 + (heading.Level - least) * 16, 0, 20, 0), BackgroundColor = Colors.Transparent, Children = { label } };
            SemanticProperties.SetDescription(row, label.Text);
            if (on) Accessible.SetState(row, "parte atual");
            OnTap(row, () => { CloseOverlay(); _ = document.GoToBlockAsync(block); });
            return row;
        }
    }

    private void OpenMenu()
    {
        var rows = new VerticalStackLayout { Padding = new Thickness(0, 6) };
        if (HasSource)
            Row(FluentIcons.Code24, _source ? "Ver formatado" : "Ver o texto original", () => { _source = !_source; Rebuild(); return Task.CompletedTask; });
        if (_document is not null)
            Row(_speaking is null ? FluentIcons.Speaker224 : FluentIcons.SpeakerOff24, _speaking is null ? "Ouvir a partir daqui" : "Parar de ouvir", SpeakAsync);
        if (HasText)
            Row(FluentIcons.Copy24, "Copiar o texto", async () => { await Clipboard.Default.SetTextAsync(_file.Text); SemanticScreenReader.Announce("Texto copiado"); });
        Row(FluentIcons.Share24, "Compartilhar", () => Share.Default.RequestAsync(new ShareFileRequest(_file.Name, new ShareFile(_file.FilePath))));
        Row(FluentIcons.ArrowDownload24, "Baixar", () => PdfExport.DownloadAsync(_file.FilePath));
        Row(FluentIcons.Open24, "Abrir em outro app", OpenElsewhereAsync);
        var details = Text(_file.Details, "InkSecondary", 13);
        details.LineBreakMode = LineBreakMode.WordWrap;
        details.Margin = new Thickness(20, 8, 20, 10);
        rows.Add(details);
        OpenOverlay(rows, LayoutOptions.End, LayoutOptions.Start, new Thickness(12, _top.Height + 4, 12, 12), 270);

        void Row(FluentIcons icon, string text, Func<Task> action)
        {
            var row = new Grid { Padding = new Thickness(18, 0), HeightRequest = 48, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14, BackgroundColor = Colors.Transparent };
            row.Add(Icon(icon));
            row.Add(Text(text, "Ink", 15, "JakartaMedium"), 1);
            SemanticProperties.SetDescription(row, text);
            rows.Add(OnTap(row, () => { CloseOverlay(); _ = RunAsync(text, action); }));
        }
    }

    private async Task RunAsync(string name, Func<Task> action)
    {
        try { await action(); }
        catch (Exception error) { await DisplayAlertAsync(name, error.Message, "OK"); }
        if (!_closing) Immersive.Set(true); // as janelas do sistema trazem as barras de volta
    }

    private async Task OpenElsewhereAsync()
    {
        if (!await Launcher.Default.OpenAsync(new OpenFileRequest(_file.Name, new ReadOnlyFile(_file.FilePath))))
            await DisplayAlertAsync("Abrir em outro app", "Nenhum app deste aparelho abre esse tipo de arquivo.", "OK");
    }

    // ----- Letra e papel -----

    private void OpenLook()
    {
        var size = Text($"{_look.Size:0}", "Ink", 16, "JakartaSemiBold");
        size.HorizontalTextAlignment = TextAlignment.Center;
        SemanticProperties.SetDescription(size, $"Tamanho da letra: {size.Text}");
        var sizes = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
        sizes.Add(OnTap(Letter("A", 15, "Letra menor"), () => Resize(-1)));
        sizes.Add(size, 1);
        sizes.Add(OnTap(Letter("A", 24, "Letra maior"), () => Resize(1)), 2);

        var fonts = new SegmentedControl { Items = ["Padrão", "Serifada", "Mono"], SelectedIndex = (int)_look.Font };
        fonts.SelectionChanged += (_, i) => Change(_look with { Font = (DocFont)i });
        double[] steps = [1.25, 1.45, 1.75];
        var spacing = new SegmentedControl { Items = ["Justa", "Normal", "Solta"], SelectedIndex = Math.Max(0, Array.IndexOf(steps, _look.Spacing)) };
        spacing.SelectionChanged += (_, i) => Change(_look with { Spacing = steps[i] });

        var papers = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star), new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 8 };
        var swatches = new List<Border>();
        foreach (var paper in Enum.GetValues<DocPaper>())
        {
            var colors = (_look with { Paper = paper }).Colors();
            var sample = new Label { Text = "Aa", FontFamily = "JakartaSemiBold", FontSize = 17, TextColor = (Color)colors["Ink"], HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            var swatch = new Border { HeightRequest = 52, Padding = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, BackgroundColor = (Color)colors["Ground"], Content = sample };
            var name = Text(paper switch { DocPaper.White => "Branco", DocPaper.Sepia => "Sépia", DocPaper.Night => "Noturno", _ => "Do app" }, "InkSecondary", 13);
            name.HorizontalTextAlignment = TextAlignment.Center;
            SemanticProperties.SetDescription(swatch, $"Papel {name.Text}");
            Accessible.SetRole(swatch, TouchRole.Choice);
            Accessible.Hide(name);
            swatches.Add(swatch);
            papers.Add(new VerticalStackLayout { Spacing = 6, Children = { OnTap(swatch, () => { Change(_look with { Paper = paper }); Mark(); }), name } }, (int)paper);
        }
        Mark();

        var stack = new VerticalStackLayout { Padding = new Thickness(20, 18, 20, 22), Spacing = 16, Children = { sizes, papers, fonts, spacing } };
        OpenOverlay(stack, _root.Width < 600 ? LayoutOptions.Fill : LayoutOptions.End, LayoutOptions.End, new Thickness(12), _root.Width < 600 ? 0 : 380);
        _overlay!.BackgroundColor = Colors.Transparent; // o documento aparece como vai ficar

        void Mark()
        {
            for (var i = 0; i < swatches.Count; i++)
            {
                Accessible.SetIsOn(swatches[i], i == (int)_look.Paper);
                swatches[i].StrokeThickness = i == (int)_look.Paper ? 2.5 : 1;
                swatches[i].SetThemeBrush(Border.StrokeProperty, i == (int)_look.Paper ? "Accent" : "HairlineStrong");
            }
        }

        void Resize(int step)
        {
            var next = Math.Clamp(_look.Size + step, DocLook.MinSize, DocLook.MaxSize);
            if (next == _look.Size) return;
            size.Text = $"{next:0}";
            SemanticProperties.SetDescription(size, $"Tamanho da letra: {size.Text}");
            SemanticScreenReader.Announce(size.Text);
            Haptics.Tick();
            Change(_look with { Size = next });
        }

        Border Letter(string letter, double letterSize, string description)
        {
            var button = new Border { WidthRequest = 72, HeightRequest = 48, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 } };
            var label = Text(letter, "Ink", letterSize, "JakartaSemiBold");
            label.HorizontalOptions = LayoutOptions.Center;
            button.Content = label;
            button.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
            Motion.SetPress(button, true);
            SemanticProperties.SetDescription(button, description);
            return button;
        }
    }

    private void Change(DocLook look)
    {
        _look = look;
        look.Save();
        ApplyLook();
    }

    private void ApplyLook()
    {
        if (_closing) return;
        Resources = _look.Colors();
        if (_document is { } document) document.Restyle(_look); // só o que está montado, sem sair do lugar
        else Rebuild();
    }

    // Refaz o documento e volta para a mesma parte dele.
    private async void Rebuild()
    {
        var place = Place;
        Build();
        await Task.Delay(48);
        await ReturnToAsync(place);
    }

    // ----- Ouvir -----

    // Lê parágrafo por parágrafo, a partir do que está na tela, e marca o que está sendo lido.
    private async Task SpeakAsync()
    {
        if (_speaking is not null) { StopReading(); return; }
        if (_document is not { } document) return;
        var speaking = _speaking = new CancellationTokenSource();
        try
        {
            var voices = await TextToSpeech.Default.GetLocalesAsync();
            var voice = voices.FirstOrDefault(v => v.Language.StartsWith("pt", StringComparison.OrdinalIgnoreCase));
            for (var block = document.FirstWhole; block < document.Blocks.Count; block++)
            {
                foreach (var (piece, text) in DocText.Pieces(document.Blocks[block]).Index())
                {
                    if (speaking.IsCancellationRequested) return;
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    document.Speak(block, piece);
                    await document.GoToPieceAsync(block, piece, document.Height / 3);
                    await TextToSpeech.Default.SpeakAsync(text, new SpeechOptions { Locale = voice }, speaking.Token);
                }
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            if (_speaking is null || _speaking == speaking) document.Speak(); // outra leitura pode já ter começado
            if (_speaking == speaking) _speaking = null;
        }
    }

    private void StopReading()
    {
        _speaking?.Cancel();
        _speaking = null;
    }
}
// /snippet:control.documentreader.tools
