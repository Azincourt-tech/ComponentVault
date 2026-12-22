using System.Globalization;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Images;

[ShowcasePreview("image.base")]
public partial class ImageBasePreview : ContentView
{
    public ImageBasePreview() => InitializeComponent();
}

[ShowcasePreview("image.styled")]
public partial class ImageStyledPreview : ContentView
{
    public ImageStyledPreview()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
    }

    // snippet:image.styled.code
    // Altura pela largura: a moldura fica em 16:9 em qualquer tela, sem altura fixa.
    private void OnFrameSizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(PhotoFrame.Width * 9 / 16);
        if (PhotoFrame.Width > 0 && Math.Abs(PhotoFrame.HeightRequest - height) > 1) PhotoFrame.HeightRequest = height;
    }

    // Enquanto a foto não chega, o bloco pulsa; quando chega, a foto entra com fade por cima.
    private async void Load()
    {
        Photo.Opacity = 0;
        Photo.Source = null;
        Placeholder.Opacity = 1;
        var pulse = new Animation(v => Placeholder.Opacity = v, 1, 0.45);
        if (!ReducedMotion.IsOn) pulse.Commit(this, "Pulse", length: 700, easing: Easing.SinInOut, repeat: () => true);

        await Task.Delay(1100); // simula a rede; num app, é o tempo do download
        Photo.Source = "cena_serra.jpg";
        this.AbortAnimation("Pulse");
        await Photo.FadeToAsync(1, ReducedMotion.IsOn ? 0u : 260u);
        Placeholder.Opacity = 0;
    }
    // /snippet:image.styled.code

    private void OnReloadClicked(object? sender, EventArgs e) => Load();
}

[ShowcasePreview("image.custom")]
public partial class ImageCustomPreview : ContentView
{
    public ImageCustomPreview() => InitializeComponent();

    // A moldura fica em 4:3 pela largura.
    private void OnFrameSizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(PhotoFrame.Width * 3 / 4);
        if (PhotoFrame.Width > 0 && Math.Abs(PhotoFrame.HeightRequest - height) > 1) PhotoFrame.HeightRequest = height;
    }

    private void OnZoomChanged(object? sender, double zoom) =>
        ZoomLabel.Text = zoom.ToString("0.0", CultureInfo.GetCultureInfo("pt-BR")) + "×";

    private void OnZoomInClicked(object? sender, EventArgs e) => Viewer.ZoomBy(1.5);

    private void OnZoomOutClicked(object? sender, EventArgs e) => Viewer.ZoomBy(1 / 1.5);

    private void OnResetClicked(object? sender, EventArgs e) => Viewer.Reset();
}
