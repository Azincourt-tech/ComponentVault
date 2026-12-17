namespace ComponentVault.Lib.Showcase.Segmented;

[ShowcasePreview("segmented.custom")]
public partial class SegmentedCustomPreview : ContentView
{
    private static readonly (string Value, string Delta)[] Metrics =
    [
        ("214", "+4% vs. ontem"),
        ("1.284", "+12% vs. semana anterior"),
        ("5.902", "−3% vs. mês anterior"),
        ("61.340", "+38% vs. ano anterior"),
    ];

    public SegmentedCustomPreview() => InitializeComponent();

    private void OnPeriodChanged(object? sender, int index)
    {
        if (MetricLabel is null || DeltaLabel is null || index < 0 || index >= Metrics.Length) return;
        (MetricLabel.Text, DeltaLabel.Text) = Metrics[index];
    }
}

[ShowcasePreview("segmented.sharpnado")]
public partial class SegmentedSharpnadoPreview : ContentView
{
    public SegmentedSharpnadoPreview() => InitializeComponent();
}

[ShowcasePreview("segmented.syncfusion")]
public partial class SegmentedSyncfusionPreview : ContentView
{
    private static readonly string[] Periods = ["o dia de hoje", "a semana atual", "o mês atual", "o ano atual"];

    public SegmentedSyncfusionPreview()
    {
        InitializeComponent();
        PeriodSegments.ItemsSource = Items("Dia", "Semana", "Mês", "Ano");
        PeriodSegments.SelectedIndex = 1;
        SectionSegments.ItemsSource = Items("Visão geral", "Atividade", "Membros");
        SectionSegments.SelectedIndex = 0;
    }

    private static List<Syncfusion.Maui.Toolkit.SegmentedControl.SfSegmentItem> Items(params string[] texts) =>
        [.. texts.Select(text => new Syncfusion.Maui.Toolkit.SegmentedControl.SfSegmentItem { Text = text })];

    private void OnSelectionChanged(object? sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e)
    {
        // No Android o SelectedIndex do XAML dispara o evento durante a montagem, antes de o rótulo existir.
        if (PeriodLabel is null) return;
        var index = PeriodSegments.SelectedIndex ?? -1;
        if (index >= 0 && index < Periods.Length) PeriodLabel.Text = $"Mostrando {Periods[index]}.";
    }
}

[ShowcasePreview("segmented.styled")]
public partial class SegmentedStyledPreview : ContentView
{
    public SegmentedStyledPreview()
    {
        InitializeComponent();
        Show("Semana");
    }

    private void OnPeriodChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (e.Value && sender is RadioButton { Value: string period }) Show(period);
    }

    private void Show(string period)
    {
        if (MetricLabel is null) return;
        (MetricLabel.Text, DeltaLabel.Text) = period switch
        {
            "Dia" => ("312", "+4% vs. ontem"),
            "Mês" => ("8.940", "+21% vs. outubro"),
            _ => ("2.176", "+12% vs. semana anterior"),
        };
    }
}
