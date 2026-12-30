using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.DataGrids;

/// <summary>Uma coluna da tabela: título, largura, alinhamento e como ler o valor (texto e ordenação).</summary>
public sealed record TableColumn<T>(string Title, double Width, Func<T, string> Text, Func<T, IComparable> SortKey, bool AlignEnd = false);

// snippet:control.datatable
/// <summary>
/// Tabela com a primeira coluna fixa: as outras rolam para os lados por baixo dela, como numa planilha,
/// e a coluna fixa ganha uma sombra quando há conteúdo escondido atrás. O cabeçalho ordena ao toque
/// (crescente, decrescente), e tocar numa linha a marca nos dois lados ao mesmo tempo.
/// </summary>
public class DataTable<T> : Grid
{
    private const double RowHeight = 48;
    private const double HeaderHeight = 44;

    private readonly Grid _fixed = new() { RowSpacing = 0 };
    private readonly Grid _scrolling = new() { RowSpacing = 0, ColumnSpacing = 0 };
    private readonly ScrollView _scroll = new() { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never };
    private readonly Grid _edge = new() { WidthRequest = 10, HorizontalOptions = LayoutOptions.Start, Opacity = 0, InputTransparent = true }; // Grid: BoxView ignora degradê
    private readonly Grid _more = new() { WidthRequest = 64, HorizontalOptions = LayoutOptions.End, IsVisible = false };
    private IReadOnlyList<T> _items = [];
    private IReadOnlyList<TableColumn<T>> _columns = [];
    private int _sortColumn;
    private bool _ascending = true;
    private int _selected = -1;

    public DataTable()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
        _scroll.Content = _scrolling;
        _scroll.Scrolled += (_, e) =>
        {
            _edge.Opacity = Math.Clamp(e.ScrollX / 24, 0, 1);
            UpdateMore();
        };
        _scroll.SizeChanged += (_, _) => { FitLastColumn(); UpdateMore(); };
        _scrolling.SizeChanged += (_, _) => UpdateMore();
        Drag.SetAxis(_scroll, DragAxis.Horizontal);
        BuildMore();

        Add(_fixed);
        this.Add(_scroll, 1);
        this.Add(_edge, 1);
        this.Add(_more, 1);
        PaintEdge();
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; PaintEdge(); };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>Uma linha foi tocada.</summary>
    public event EventHandler<T>? RowSelected;

    /// <summary>A ordenação mudou: título da coluna e se é crescente.</summary>
    public event EventHandler<(string Column, bool Ascending)>? Sorted;

    public void Load(IReadOnlyList<TableColumn<T>> columns, IReadOnlyList<T> items)
    {
        _columns = columns;
        _items = items;
        Build();
    }

    /// <summary>Começa na ordem em que os dados vieram, até alguém tocar num cabeçalho.</summary>
    protected void KeepOrder() => _sortColumn = -1;

    private void Sort(int column)
    {
        _ascending = column != _sortColumn || !_ascending;
        _sortColumn = column;
        _selected = -1;
        Build();
        Sorted?.Invoke(this, (_columns[column].Title, _ascending));
    }

    private void Build()
    {
        var sorted = _sortColumn < 0 ? [.. _items] : (_ascending
            ? _items.OrderBy(_columns[_sortColumn].SortKey)
            : _items.OrderByDescending(_columns[_sortColumn].SortKey)).ToList();

        foreach (var grid in new[] { _fixed, _scrolling })
        {
            grid.Clear();
            grid.RowDefinitions = [new(HeaderHeight), .. sorted.Select(_ => new RowDefinition(RowHeight))];
        }
        _fixed.ColumnDefinitions = [new(_columns[0].Width)];
        _scrolling.ColumnDefinitions = [.. _columns.Skip(1).Select(c => new ColumnDefinition(c.Width))];
        FitLastColumn();

        for (var c = 0; c < _columns.Count; c++)
        {
            var (grid, column) = c == 0 ? (_fixed, 0) : (_scrolling, c - 1);
            grid.Add(HeaderCell(c), column, 0);
            for (var r = 0; r < sorted.Count; r++) grid.Add(Cell(sorted, r, c), column, r + 1);
        }
    }

    // Colunas escondidas à direita: em vez de a última aparecer cortada no meio, a borda esmaece e uma
    // seta (a mesma do seletor de nível) diz que há mais e rola quase uma tela para o lado.
    private void BuildMore()
    {
        var chevron = new MauiIcons.Core.MauiIcon
        {
            Icon = MauiIcons.Fluent.FluentIcons.ChevronRight20,
            IconSize = 16,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        };
        chevron.SetThemeColor(MauiIcons.Core.MauiIcon.IconColorProperty, "Ink");
        var circle = new Border
        {
            WidthRequest = 32,
            HeightRequest = 32,
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 6, 8, 0),
            Content = chevron,
        };
        circle.SetThemeColor(BackgroundColorProperty, "Chrome");
        circle.SetThemeBrush(Border.StrokeProperty, "ChromeStroke");
        _more.Add(circle);
        // O toque vai no círculo e no esmaecimento: no Android, o círculo (com o efeito de toque) fica
        // com o toque, e um reconhecedor só no Grid de fora nunca dispararia em cima dele.
        var scrollMore = new Command(() => _ = _scroll.ScrollToAsync(_scroll.ScrollX + _scroll.Width * 0.7, 0, true));
        _more.GestureRecognizers.Add(new TapGestureRecognizer { Command = scrollMore });
        circle.GestureRecognizers.Add(new TapGestureRecognizer { Command = scrollMore });
        Accessible.Hide(_more); // para quem ouve, a linha inteira já é lida na primeira coluna
        Motion.SetPress(circle, true);
    }

    private void UpdateMore()
    {
        var hidden = _scrolling.Width - (_scroll.ScrollX + _scroll.Width);
        _more.IsVisible = _scroll.Width > 0 && hidden > 4;
    }

    // Numa tela larga, as colunas não enchem a área que rola: a última ganha a sobra, para o fundo das
    // linhas ir até a borda em vez de parar no meio.
    private void FitLastColumn()
    {
        if (_columns.Count < 2 || _scrolling.ColumnDefinitions.Count == 0) return;
        var natural = _columns.Skip(1).Sum(c => c.Width);
        var extra = Math.Max(0, _scroll.Width - natural);
        _scrolling.ColumnDefinitions[^1].Width = new GridLength(_columns[^1].Width + extra);
    }

    private View HeaderCell(int index)
    {
        var column = _columns[index];
        var arrow = index == _sortColumn ? (_ascending ? " ↑" : " ↓") : "";
        var label = new Label
        {
            Text = column.Title + arrow,
            FontFamily = "JakartaMedium",
            FontSize = 13,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = column.AlignEnd ? LayoutOptions.End : LayoutOptions.Start,
        };
        label.SetThemeColor(Label.TextColorProperty, index == _sortColumn ? "Ink" : "InkSecondary");
        var cell = new Grid { Padding = new Thickness(16, 0), Children = { label } };
        cell.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Sort(index)) });
        var direction = _ascending ? "crescente" : "decrescente";
        SemanticProperties.SetDescription(cell, $"Ordenar por {column.Title}");
        if (index == _sortColumn) Accessible.SetState(cell, $"ordem {direction}");
        return cell;
    }

    private View Cell(List<T> rows, int row, int index)
    {
        var column = _columns[index];
        var label = new Label
        {
            Text = column.Text(rows[row]),
            FontFamily = index == 0 ? "JakartaMedium" : "JakartaRegular",
            FontSize = 15,
            LineBreakMode = LineBreakMode.TailTruncation,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = column.AlignEnd ? LayoutOptions.End : LayoutOptions.Start,
        };
        label.SetThemeColor(Label.TextColorProperty, index == 0 ? "Ink" : "InkSecondary");

        // Linhas alternadas; a selecionada fica no tom de destaque.
        var cell = new Grid { Padding = new Thickness(16, 0), Children = { label } };
        var tint = row == _selected ? "AccentTint" : row % 2 == 1 ? "SurfaceAlt" : null;
        if (tint is not null) cell.SetThemeColor(BackgroundColorProperty, tint);

        // A coluna fixa tem uma base sólida embaixo do tom: senão as células que rolam por baixo dela
        // apareceriam através (os tons são translúcidos no Vidro).
        View view = cell;
        if (index == 0)
        {
            var solid = new Grid { Children = { cell } };
            solid.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
            view = solid;
        }

        // Lida célula por célula, a tabela diria "5" sem dizer de quê nem de quem.
        if (index == 0)
        {
            SemanticProperties.SetDescription(view, string.Join(", ", _columns.Select((c, i) => i == 0 ? c.Text(rows[row]) : $"{c.Title}: {c.Text(rows[row])}")));
            if (row == _selected) Accessible.SetIsOn(view, true);
        }
        else Accessible.Hide(view);

        var item = rows[row];
        view.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _selected = row;
                Build();
                RowSelected?.Invoke(this, item);
            }),
        });
        return view;
    }

    // A sombra da coluna fixa: do tom do chão para transparente, só quando a tabela rolou.
    private void PaintEdge()
    {
        var shade = ThemeColors.ResolveFrom(this, "Ink", Colors.Black).WithAlpha(0.14f);
        _edge.Background = new LinearGradientBrush(
            [new GradientStop(shade, 0), new GradientStop(shade.WithAlpha(0), 1)], new Point(0, 0.5), new Point(1, 0.5));

        // Esmaecimento da borda direita na cor da moldura (sólida), para as células sumirem nela.
        var surface = ThemeColors.ResolveFrom(this, "SurfaceOpaque", Colors.White);
        _more.Background = new LinearGradientBrush(
            [new GradientStop(surface.WithAlpha(0), 0), new GradientStop(surface, 0.7f)], new Point(0, 0.5), new Point(1, 0.5));
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        PaintEdge();
        Build();
    }
}
// /snippet:control.datatable
