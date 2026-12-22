using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Uploads;

[ShowcasePreview("upload.base")]
public partial class UploadBasePreview : ContentView
{
    public UploadBasePreview() => InitializeComponent();

    // snippet:upload.base.code
    private async void OnPickClicked(object? sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync();
        if (file is null) return; // cancelou
        await using var stream = await file.OpenReadAsync();
        FileLabel.Text = $"{file.FileName} ({stream.Length} bytes)";
    }
    // /snippet:upload.base.code
}

[ShowcasePreview("upload.styled")]
public partial class UploadStyledPreview : ContentView
{
    public UploadStyledPreview()
    {
        InitializeComponent();
        AddFile("relatorio-trimestral.pdf", 2.4 * 1024 * 1024, 1);
        AddFile("captura-da-tela.png", 860 * 1024, 0.45);
    }

    private async void OnPickTapped(object? sender, TappedEventArgs e)
    {
        var picked = await FilePicker.Default.PickMultipleAsync(new PickOptions { PickerTitle = "Arquivos para enviar" });
        foreach (var file in picked ?? [])
        {
            if (file is null) continue;
            await using var stream = await file.OpenReadAsync();
            AddFile(file.FileName, stream.Length, 0);
        }
    }

    // snippet:upload.styled.code
    // Uma linha por arquivo: ícone do tipo, nome, tamanho, barra de envio e o X para tirar.
    private void AddFile(string name, double bytes, double startAt)
    {
        var icon = new MauiIcon { Icon = FileBits.Icon(name), IconSize = 20, VerticalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        var title = new Label { Text = name, FontFamily = "JakartaMedium", FontSize = 15, LineBreakMode = LineBreakMode.MiddleTruncation };
        title.SetThemeColor(Label.TextColorProperty, "Ink");
        var detail = new Label { FontSize = 13 };
        detail.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        var bar = new ProgressBar { Progress = startAt, HeightRequest = 4 };
        bar.SetThemeColor(ProgressBar.ProgressColorProperty, "Accent");

        var remove = new Border
        {
            WidthRequest = 36, HeightRequest = 36, StrokeThickness = 0, BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 18 }, VerticalOptions = LayoutOptions.Center,
            Content = new MauiIcon { Icon = FluentIcons.Dismiss16, IconSize = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        SemanticProperties.SetDescription(remove, $"Tirar {name}");

        var grid = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(14, 12) };
        grid.Add(icon);
        grid.Add(new VerticalStackLayout { Spacing = 6, Children = { title, detail, bar } }, 1);
        grid.Add(remove, 2);
        var row = new Border { StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Padding = 0, Content = grid };
        row.SetThemeBrush(Border.StrokeProperty, "Hairline");
        Files.Add(row);

        var cancelled = false;
        remove.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { cancelled = true; Files.Remove(row); }) });

        // Envio simulado: a barra anda e o texto diz quanto falta; no fim, "Enviado".
        void Show(double progress) => detail.Text = progress >= 1
            ? $"{FileBits.Size(bytes)} · enviado"
            : $"{FileBits.Size(bytes * progress)} de {FileBits.Size(bytes)}";
        Show(startAt);
        if (startAt >= 1) { bar.IsVisible = false; return; }
        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(120), () =>
        {
            if (cancelled || row.Parent is null) return false;
            bar.Progress = Math.Min(1, bar.Progress + 0.035);
            Show(bar.Progress);
            if (bar.Progress < 1) return true;
            bar.IsVisible = false;
            return false;
        });
    }
    // /snippet:upload.styled.code
}

[ShowcasePreview("upload.custom")]
public partial class UploadCustomPreview : ContentView
{
    public UploadCustomPreview()
    {
        InitializeComponent();
        Queue.Add("contrato-assinado.pdf", 1.8 * 1024 * 1024);
        Queue.Add("foto-do-equipamento.jpg", 3.4 * 1024 * 1024, failAt: 0.6);
        Queue.Add("planilha-de-custos.xlsx", 640 * 1024);
    }

    private void OnSummaryChanged(object? sender, string summary) => SummaryLabel.Text = summary;

    private async void OnPickTapped(object? sender, TappedEventArgs e)
    {
        var picked = await FilePicker.Default.PickMultipleAsync();
        foreach (var file in picked ?? [])
        {
            if (file is null) continue;
            await using var stream = await file.OpenReadAsync();
            Queue.Add(file.FileName, stream.Length);
        }
    }

    // snippet:upload.custom.drop
    // Soltar arquivos (Windows): a área se destaca enquanto há algo em cima e, ao soltar, cada
    // arquivo entra na fila com o tamanho real.
    private void OnDragOver(object? sender, DragEventArgs e)
    {
        e.AcceptedOperation = DataPackageOperation.Copy;
        DropZone.SetThemeBrush(Border.StrokeProperty, "Accent");
        DropZone.SetThemeColor(BackgroundColorProperty, "AccentTint");
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => ResetZone();

    private async void OnDrop(object? sender, DropEventArgs e)
    {
        ResetZone();
#if WINDOWS
        var data = e.PlatformArgs?.DragEventArgs.DataView;
        if (data is null || !data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.StorageItems)) return;
        foreach (var item in await data.GetStorageItemsAsync())
        {
            if (item is not Windows.Storage.StorageFile file) continue;
            var properties = await file.GetBasicPropertiesAsync();
            Queue.Add(file.Name, properties.Size);
        }
#else
        await Task.CompletedTask;
#endif
    }

    private void ResetZone()
    {
        DropZone.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");
        DropZone.BackgroundColor = Colors.Transparent;
    }
    // /snippet:upload.custom.drop
}
