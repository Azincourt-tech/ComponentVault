using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Signatures;

[ShowcasePreview("signature.custom")]
public partial class SignatureCustomPreview : ContentView
{
    public SignatureCustomPreview() => InitializeComponent();

    private void OnPadChanged(object? sender, EventArgs e)
    {
        var hasInk = !Pad.IsEmpty;
        UndoButton.IsEnabled = ClearButton.IsEnabled = ConfirmButton.IsEnabled = hasInk;
        if (!hasInk) StatusLabel.Text = "Nenhuma assinatura ainda.";
    }

    private void OnUndoClicked(object? sender, EventArgs e) => Pad.Undo();

    private void OnClearClicked(object? sender, EventArgs e) => Pad.Clear();

    private void OnConfirmClicked(object? sender, EventArgs e)
    {
        StatusLabel.Text = $"Recebimento confirmado às {DateTime.Now:HH:mm}.";
        Haptics.Confirm();
    }
}

[ShowcasePreview("signature.toolkit")]
public partial class SignatureToolkitPreview : ContentView
{
    private readonly List<Border> _swatches = [];

    public SignatureToolkitPreview()
    {
        InitializeComponent();
        Drag.SetAxis(Drawing, DragAxis.Both); // a rolagem da página não toma o traço (Android)

        // Cores da tinta: a do tema e três da paleta. A escolhida ganha um anel.
        AddSwatch(ThemeColors.Resolve("Ink", Colors.Black), "Tinta do tema");
        AddSwatch(Color.FromArgb("#E85D04"), "Tinta Cayenne");
        AddSwatch(Color.FromArgb("#14A394"), "Tinta verde-água");
        AddSwatch(Color.FromArgb("#9D0208"), "Tinta vermelha");
        Select(_swatches[0]);
    }

    private void AddSwatch(Color color, string name)
    {
        var swatch = new Border { Style = (Style)Resources["InkSwatch"], BackgroundColor = color };
        // O ponto tem 32, e o toque pega 44 em volta dele.
        var cell = new Grid { WidthRequest = 44, HeightRequest = 44, BackgroundColor = Colors.Transparent, Children = { swatch } };
        SemanticProperties.SetDescription(cell, name);
        Accessible.SetRole(cell, TouchRole.Choice);
        cell.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Select(swatch)) });
        _swatches.Add(swatch);
        Swatches.Add(cell);
    }

    private void Select(Border chosen)
    {
        Drawing.LineColor = chosen.BackgroundColor;
        var ring = ThemeColors.Resolve("Ink", Colors.Black);
        foreach (var swatch in _swatches)
        {
            var on = ReferenceEquals(swatch, chosen);
            swatch.Stroke = on ? ring.WithAlpha(0.85f) : Colors.Transparent;
            if (swatch.Parent is Grid cell) Accessible.SetIsOn(cell, on);
        }
    }

    private void OnLineCompleted(object? sender, CommunityToolkit.Maui.Core.DrawingLineCompletedEventArgs e) =>
        ExportLabel.Text = $"{Drawing.Lines.Count} {(Drawing.Lines.Count == 1 ? "linha" : "linhas")} no desenho.";

    private void OnClearClicked(object? sender, EventArgs e)
    {
        Drawing.Clear();
        ExportFrame.IsVisible = false;
        ExportLabel.Text = "Desenhe algo e exporte.";
    }

    // snippet:signature.toolkit.export
    private async void OnExportClicked(object? sender, EventArgs e)
    {
        if (Drawing.Lines.Count == 0)
        {
            ExportLabel.Text = "Nada para exportar: desenhe primeiro.";
            return;
        }

        // A imagem sai só com as linhas, em PNG com fundo transparente.
        await using var stream = await Drawing.GetImageStream(600, 300);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy);
        var bytes = copy.ToArray();

        ExportImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
        ExportFrame.IsVisible = true;
        ExportLabel.Text = $"PNG de {bytes.Length / 1024.0:0.#} KB, pronto para salvar ou enviar.";
    }
    // /snippet:signature.toolkit.export
}
