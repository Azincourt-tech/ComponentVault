namespace ComponentVault.Lib.Showcase.Timelines;

[ShowcasePreview("timeline.base")]
public partial class TimelineBasePreview : ContentView
{
    public TimelineBasePreview() => InitializeComponent();
}

[ShowcasePreview("timeline.styled")]
public partial class TimelineStyledPreview : ContentView
{
    public TimelineStyledPreview() => InitializeComponent();
}

[ShowcasePreview("timeline.custom")]
public partial class TimelineCustomPreview : ContentView
{
    public TimelineCustomPreview()
    {
        InitializeComponent();
        // snippet:timeline.custom.steps
        Timeline.Steps =
        [
            new("Pedido confirmado", "Pagamento aprovado no cartão", "Seg, 09:12"),
            new("Separado no estoque", "3 volumes, 4,2 kg", "Seg, 16:40"),
            new("Saiu para entrega", "Motorista a 6 paradas de você", "Ter, 07:55"),
            new("Entregue", "Previsto até as 18h", "Hoje"),
        ];
        // /snippet:timeline.custom.steps
        UpdateButtons();
    }

    private void OnAdvanceClicked(object? sender, EventArgs e)
    {
        Timeline.CurrentIndex++;
        UpdateButtons();
    }

    private void OnRestartClicked(object? sender, EventArgs e)
    {
        Timeline.CurrentIndex = 0;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var last = Timeline.CurrentIndex >= Timeline.Steps.Count; // entregue: todas as etapas feitas
        AdvanceButton.IsEnabled = !last;
        EtaLabel.Text = last ? "Entregue hoje às 14:20" : "Chega hoje até as 18h";
    }
}
