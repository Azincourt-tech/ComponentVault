using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Paginations;

[ShowcasePreview("pagination.base")]
public partial class PaginationBasePreview : ContentView
{
    private const int Pages = 12;
    private int _page = 3;

    public PaginationBasePreview()
    {
        InitializeComponent();
        Show();
    }

    private void OnPreviousClicked(object? sender, EventArgs e) { _page--; Show(); }

    private void OnNextClicked(object? sender, EventArgs e) { _page++; Show(); }

    private void Show()
    {
        PageLabel.Text = $"Página {_page} de {Pages}";
        PreviousButton.IsEnabled = _page > 1;
        NextButton.IsEnabled = _page < Pages;
    }
}

[ShowcasePreview("pagination.styled")]
public partial class PaginationStyledPreview : ContentView
{
    private const int Total = 118;
    private const int PerPage = 10;
    private const double EllipsisWidth = 20;
    private static readonly int Pages = (Total + PerPage - 1) / PerPage;
    private int _page = 3;

    public PaginationStyledPreview()
    {
        InitializeComponent();
        Adaptive.Current.ClassChanged += OnWidthClassChanged;
        Unloaded += (_, _) => Adaptive.Current.ClassChanged -= OnWidthClassChanged;
        SizeChanged += (_, _) => FitCells();
        Build();
    }

    private void OnWidthClassChanged(object? sender, EventArgs e) => Build();

    // No celular, as peças de 40 não cabem todas no card: elas cedem um pouco na largura, e a altura fica.
    private void FitCells()
    {
        const double card = 42; // respiro e contorno, dos dois lados
        var cells = Pager.Children.OfType<Border>().ToList();
        if (Width <= card || cells.Count == 0) return;
        var room = Width - card - (Pager.Count - 1) * Pager.Spacing - (Pager.Count - cells.Count) * EllipsisWidth;
        foreach (var cell in cells) cell.WidthRequest = Math.Clamp(Math.Floor(room / cells.Count), 28, 40);
    }

    // snippet:pagination.styled.pages
    // Quais números mostrar: sempre a primeira e a última, a atual com os vizinhos e reticências (0) no
    // que fica escondido. No celular, só a atual no meio, para tudo caber numa linha.
    internal static List<int> Visible(int page, int pages, bool compact)
    {
        var around = compact ? 0 : 1;
        var shown = new SortedSet<int> { 1, pages };
        for (var p = page - around; p <= page + around; p++) if (p >= 1 && p <= pages) shown.Add(p);

        var result = new List<int>();
        var last = 0;
        foreach (var p in shown)
        {
            if (p - last == 2) result.Add(p - 1);   // um só escondido: vale mais mostrar o número
            else if (p - last > 2) result.Add(0);
            result.Add(p);
            last = p;
        }
        return result;
    }
    // /snippet:pagination.styled.pages

    private void Build()
    {
        Pager.Clear();
        Pager.Add(Arrow("‹", "Página anterior", _page > 1, () => Go(_page - 1)));
        foreach (var p in Visible(_page, Pages, Adaptive.Current.IsCompact))
        {
            Pager.Add(p == 0 ? Ellipsis() : Number(p));
        }
        Pager.Add(Arrow("›", "Próxima página", _page < Pages, () => Go(_page + 1)));

        var first = (_page - 1) * PerPage + 1;
        RangeLabel.Text = $"Mostrando {first}–{Math.Min(Total, _page * PerPage)} de {Total} componentes";
        FitCells();
    }

    private void Go(int page)
    {
        _page = Math.Clamp(page, 1, Pages);
        Build();
    }

    private View Number(int page)
    {
        var current = page == _page;
        var label = new Label
        {
            Text = page.ToString(),
            FontFamily = current ? "JakartaSemiBold" : "JakartaMedium",
            FontSize = 15,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        var cell = Cell(label);
        if (current)
        {
            cell.SetThemeColor(BackgroundColorProperty, "Accent");
            label.SetThemeColor(Label.TextColorProperty, "OnAccent");
            SemanticProperties.SetDescription(cell, $"Página {page}");
            Accessible.SetState(cell, "página atual");
        }
        else
        {
            label.SetThemeColor(Label.TextColorProperty, "Ink");
            cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Go(page)) });
            Motion.SetPress(cell, true);
            SemanticProperties.SetDescription(cell, $"Página {page}");
        }
        return cell;
    }

    private Border Arrow(string glyph, string description, bool enabled, Action go)
    {
        var label = new Label { Text = glyph, FontSize = 19, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        label.SetThemeColor(Label.TextColorProperty, enabled ? "Ink" : "InkTertiary");
        var cell = Cell(label);
        cell.SetThemeBrush(Border.StrokeProperty, "Hairline");
        cell.StrokeThickness = 1;
        cell.Opacity = enabled ? 1 : 0.5;
        SemanticProperties.SetDescription(cell, description);
        if (enabled)
        {
            cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(go) });
            Motion.SetPress(cell, true);
        }
        return cell;
    }

    private static View Ellipsis()
    {
        var label = new Label { Text = "…", FontSize = 15, WidthRequest = EllipsisWidth, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
        label.SetThemeColor(Label.TextColorProperty, "InkTertiary");
        return label;
    }

    private static Border Cell(View content) => new()
    {
        WidthRequest = 40,
        HeightRequest = 40,
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 10 },
        BackgroundColor = Colors.Transparent,
        Content = content,
    };
}

/// <summary>Um slide da galeria do preview.</summary>
public sealed record GallerySlide(string Photo, string Title, string Text);

[ShowcasePreview("pagination.custom")]
public partial class PaginationCustomPreview : ContentView
{
    public PaginationCustomPreview()
    {
        InitializeComponent();
        Gallery.ItemsSource = new List<GallerySlide>
        {
            new("cena_por_do_sol.jpg", "Pôr do sol", "Trilha até o mirante, às 18h"),
            new("cena_cidade.jpg", "Centro à noite", "A pé pelos prédios antigos"),
            new("cena_serra.jpg", "Serra", "Duas noites em cabana"),
            new("cena_noite.jpg", "Acampamento", "Sob a lua, longe das luzes"),
            new("cena_mar.jpg", "Mar", "Primeiro mergulho do dia"),
        };
    }

    // snippet:pagination.custom.code
    // A posição com frações vem do deslocamento do carrossel dividido pela largura de um item.
    private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (Gallery.Width <= 0) return;
        Indicator.Position = Math.Max(0, e.HorizontalOffset / Gallery.Width);
    }

    private void OnPositionChanged(object? sender, PositionChangedEventArgs e)
    {
        Indicator.Position = e.CurrentPosition; // acerta no lugar exato quando o carrossel para
        CounterLabel.Text = $"{e.CurrentPosition + 1} de {Indicator.Count}";
    }

    private void OnPageRequested(object? sender, int page) => Gallery.ScrollTo(page, position: ScrollToPosition.Center);
    // /snippet:pagination.custom.code
}
