using System.Globalization;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.DataGrids;

/// <summary>Uma linha dos exemplos de tabela.</summary>
public sealed record ComponentStat(string Name, string Tier, int Variants, int Downloads, double SizeKb, DateOnly Updated);

internal static class SampleStats
{
    public static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static IReadOnlyList<ComponentStat> Rows { get; } =
    [
        new("Button", "Base", 5, 18240, 12.4, new DateOnly(2026, 11, 10)),
        new("Seletor de cor", "Custom", 3, 2310, 18.9, new DateOnly(2026, 12, 21)),
        new("Chart", "Biblioteca", 5, 9875, 64.0, new DateOnly(2026, 11, 26)),
        new("Entry", "Estilizado", 5, 15602, 9.7, new DateOnly(2026, 11, 12)),
        new("Timeline", "Custom", 3, 1204, 11.2, new DateOnly(2026, 12, 21)),
        new("DatePicker", "Biblioteca", 6, 7731, 41.5, new DateOnly(2026, 11, 20)),
    ];
}

[ShowcasePreview("datagrid.base")]
public partial class DataGridBasePreview : ContentView
{
    public DataGridBasePreview() => InitializeComponent();
}

[ShowcasePreview("datagrid.styled")]
public partial class DataGridStyledPreview : ContentView
{
    private readonly (string Title, Func<ComponentStat, IComparable> Key, bool End, bool Wide)[] _columns =
    [
        ("Componente", s => s.Name, false, false),
        ("Nível", s => s.Tier, false, false),
        ("Variantes", s => s.Variants, true, false),
        ("Atualizado", s => s.Updated, true, true),
    ];

    private int _sort;
    private bool _ascending = true;
    private int _selected = -1;

    public DataGridStyledPreview()
    {
        InitializeComponent();
        Adaptive.Current.ClassChanged += OnWidthClassChanged;
        Unloaded += (_, _) => Adaptive.Current.ClassChanged -= OnWidthClassChanged;
        Build();
    }

    private void OnWidthClassChanged(object? sender, EventArgs e) => Build();

    // No celular a coluna de data sai: o resto cabe sem rolar para os lados.
    private int ColumnCount => Adaptive.Current.IsCompact ? 3 : 4;

    private ColumnDefinitionCollection Definitions()
    {
        var columns = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto), new(new GridLength(80)) };
        if (ColumnCount == 4) columns.Add(new ColumnDefinition(new GridLength(100)));
        return columns;
    }

    private void Build()
    {
        Header.Clear();
        Header.ColumnDefinitions = Definitions();
        Header.ColumnSpacing = 16;
        for (var c = 0; c < ColumnCount; c++)
        {
            var index = c;
            var (title, _, end, _) = _columns[c];
            var label = new Label
            {
                Text = title + (c == _sort ? (_ascending ? " ↑" : " ↓") : ""),
                FontFamily = "JakartaMedium", FontSize = 13, VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = end ? LayoutOptions.End : LayoutOptions.Start,
            };
            label.SetThemeColor(Label.TextColorProperty, c == _sort ? "Ink" : "InkSecondary");
            // O toque vale na célula inteira do cabeçalho, não só no texto: alvo da altura da linha.
            var cell = new Grid { BackgroundColor = Colors.Transparent, Children = { label } };
            cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Sort(index)) });
            SemanticProperties.SetDescription(cell, $"Ordenar por {title}");
            if (c == _sort) Accessible.SetState(cell, _ascending ? "ordem crescente" : "ordem decrescente");
            Header.Add(cell, c);
        }

        var key = _columns[_sort].Key;
        var rows = (_ascending ? SampleStats.Rows.OrderBy(key) : SampleStats.Rows.OrderByDescending(key)).ToList();
        Rows.Clear();
        for (var r = 0; r < rows.Count; r++) Rows.Add(Row(rows[r], r));
    }

    private Grid Row(ComponentStat stat, int index)
    {
        var row = new Grid { ColumnDefinitions = Definitions(), ColumnSpacing = 16, Padding = new Thickness(16, 0), HeightRequest = 48 };
        var tint = index == _selected ? "AccentTint" : index % 2 == 1 ? "SurfaceAlt" : null;
        if (tint is not null) row.SetThemeColor(BackgroundColorProperty, tint);

        row.Add(Text(stat.Name, "Ink", false, "JakartaMedium"), 0);
        row.Add(TierCell(stat.Tier), 1);
        row.Add(Text(stat.Variants.ToString(SampleStats.PtBr), "InkSecondary", true), 2);
        if (ColumnCount == 4) row.Add(Text(stat.Updated.ToString("dd/MM", SampleStats.PtBr), "InkSecondary", true), 3);

        SemanticProperties.SetDescription(row, $"{stat.Name}, {stat.Tier}, {stat.Variants} variantes, atualizado em {stat.Updated.ToString("dd/MM", SampleStats.PtBr)}");
        if (index == _selected) Accessible.SetIsOn(row, true);
        row.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                _selected = index;
                StatusLabel.Text = $"{stat.Name}: {stat.Variants} variantes, {stat.Downloads.ToString("N0", SampleStats.PtBr)} cópias de código.";
                Build();
            }),
        });
        return row;
    }

    private static Label Text(string text, string color, bool end, string font = "JakartaRegular")
    {
        var label = new Label
        {
            Text = text, FontFamily = font, FontSize = 15, VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = end ? LayoutOptions.End : LayoutOptions.Start, LineBreakMode = LineBreakMode.TailTruncation,
        };
        label.SetThemeColor(Label.TextColorProperty, color);
        return label;
    }

    // Nível com o ponto na cor do nível, como no resto do app.
    private static View TierCell(string tier)
    {
        var color = tier switch
        {
            "Base" => "#8B93A1",
            "Estilizado" => "#E85D04",
            "Custom" => "#14A394",
            _ => "#FFBA08",
        };
        var dot = new Microsoft.Maui.Controls.Shapes.Ellipse { WidthRequest = 7, HeightRequest = 7, Fill = Color.FromArgb(color), VerticalOptions = LayoutOptions.Center };
        return new HorizontalStackLayout { Spacing = 6, VerticalOptions = LayoutOptions.Center, Children = { dot, Text(tier, "InkSecondary", false) } };
    }

    private void Sort(int column)
    {
        _ascending = column != _sort || !_ascending;
        _sort = column;
        _selected = -1;
        StatusLabel.Text = $"Ordenado por {_columns[column].Title.ToLowerInvariant()}, {(_ascending ? "crescente" : "decrescente")}.";
        Build();
    }
}

[ShowcasePreview("datagrid.custom")]
public partial class DataGridCustomPreview : ContentView
{
    public DataGridCustomPreview()
    {
        InitializeComponent();

        // snippet:datagrid.custom.columns
        var table = new DataTable<ComponentStat>();
        table.Load(
        [
            new("Componente", 150, s => s.Name, s => s.Name),
            new("Nível", 120, s => s.Tier, s => s.Tier),
            new("Variantes", 104, s => s.Variants.ToString(SampleStats.PtBr), s => s.Variants, AlignEnd: true),
            new("Cópias", 104, s => s.Downloads.ToString("N0", SampleStats.PtBr), s => s.Downloads, AlignEnd: true),
            new("Tamanho", 104, s => $"{s.SizeKb.ToString("0.0", SampleStats.PtBr)} KB", s => s.SizeKb, AlignEnd: true),
            new("Atualizado", 120, s => s.Updated.ToString("dd/MM/yyyy", SampleStats.PtBr), s => s.Updated, AlignEnd: true),
        ], SampleStats.Rows);
        // /snippet:datagrid.custom.columns

        table.RowSelected += (_, stat) => StatusLabel.Text = $"Selecionado: {stat.Name}.";
        table.Sorted += (_, sort) => StatusLabel.Text = $"Ordenado por {sort.Column.ToLowerInvariant()}, {(sort.Ascending ? "crescente" : "decrescente")}.";
        TableFrame.Content = table;
    }
}
