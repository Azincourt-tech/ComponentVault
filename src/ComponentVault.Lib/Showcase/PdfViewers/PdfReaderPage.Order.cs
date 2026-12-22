using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.PdfViewers;

/// <summary>Como o leitor abre.</summary>
public sealed record PdfReaderOptions
{
    /// <summary>Página inicial, contando do zero.</summary>
    public int Start { get; init; }

    /// <summary>Abre com esta busca feita.</summary>
    public string? Search { get; init; }

    /// <summary>Uma página por vez, em vez da rolagem contínua. A pessoa pode trocar no menu.</summary>
    public bool SinglePage { get; init; }

    /// <summary>Leitura obrigatória: uma página por vez, e a próxima só libera depois do tempo mínimo na atual.</summary>
    public bool InOrder { get; init; }

    public int SecondsPerPage { get; init; } = 5;

    /// <summary>Marca d'água nas páginas; compartilhar, imprimir e baixar levam o arquivo já marcado.</summary>
    public PdfWatermark? Watermark { get; init; }
}

// snippet:control.pdfreader.order
/// <summary>
/// Leitura obrigatória, para contrato, termo ou treinamento. Dá para voltar às páginas lidas, mas não pular:
/// miniaturas, busca e "ir para a página" somem, e um link para a frente espera a vez dele.
/// </summary>
public partial class PdfReaderPage
{
    private readonly ProgressBar _readBar = new() { Style = (Style)Application.Current!.Resources["VaultProgressBar"] };
    private readonly Label _gateHint = new() { FontFamily = "JakartaMedium", FontSize = 14, VerticalOptions = LayoutOptions.Center };
    private readonly Button _next = new() { Style = (Style)Application.Current!.Resources["PrimaryButton"] };
    private IDispatcherTimer? _clock;
    private bool _away;
    private int _secondsLeft;
    private int _released; // última página liberada; igual ao total quando tudo foi lido

    /// <summary>Leu até a última página e tocou em Concluir.</summary>
    public event EventHandler? Finished;

    private void WatchWindow(bool watch)
    {
        if (Window is not { } window || !_options.InOrder) return;
        window.Stopped -= OnAway;
        window.Resumed -= OnBack;
        if (!watch) return;
        window.Stopped += OnAway;
        window.Resumed += OnBack;
    }

    private void OnAway(object? sender, EventArgs e) => _away = true;

    private void OnBack(object? sender, EventArgs e) => _away = false;

    private bool CanOpen(int page) => !_options.InOrder || page <= _released;

    // A página já lida continua liberada; numa página nova, o relógio começa.
    private void BeginPage(int page)
    {
        _clock?.Stop();
        _secondsLeft = page < _released ? 0 : _options.SecondsPerPage;
        UpdateGate();
        if (_secondsLeft == 0) return;

        _clock = Dispatcher.CreateTimer();
        _clock.Interval = TimeSpan.FromSeconds(1);
        _clock.Tick += (_, _) =>
        {
            if (_away) return; // com o app em segundo plano, o tempo não conta
            if (--_secondsLeft > 0) { UpdateGate(); return; }
            _clock.Stop();
            _reading.Released = _released = Math.Max(_released, page + 1);
            UpdateGate();
            SemanticScreenReader.Announce(page == _pages.Count - 1 ? "Leitura completa" : "Próxima página liberada");
        };
        _clock.Start();
    }

    private void UpdateGate()
    {
        var last = _current == _pages.Count - 1;
        var read = _current < _released;
        _gateHint.Text = !read ? $"Libera em {_secondsLeft} s" : last ? "Tudo lido" : "Página lida";
        _next.Text = last ? "Concluir" : "Próxima";
        _next.IsEnabled = read;
        _readBar.Progress = Math.Min(1.0, (double)_released / _pages.Count);
    }

    private async void OnNext(object? sender, EventArgs e)
    {
        if (_current < _pages.Count - 1) { await GoToAsync(_current + 1); return; }
        Finished?.Invoke(this, EventArgs.Empty);
        await CloseAsync();
    }

    private void Refuse()
    {
        _gateHint.Text = _current < _released ? "Uma página de cada vez" : "Termine esta página antes";
        Haptics.Tick();
    }

    private Grid BuildOrderBar()
    {
        _gateHint.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        _next.Clicked += OnNext;
        var bar = Bar(new Thickness(16, 12), LayoutOptions.End);
        bar.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
        bar.RowSpacing = 10;
        bar.Add(_readBar);
        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 8 };
        row.Add(_previousArrow);
        row.Add(_gateHint, 1);
        row.Add(_next, 2);
        bar.Add(row, 0, 1);
        return bar;
    }
}
// /snippet:control.pdfreader.order
