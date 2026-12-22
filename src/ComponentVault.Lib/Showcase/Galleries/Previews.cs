using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Galleries;

internal static class SamplePhotos
{
    public static readonly string[] All = ["cena_por_do_sol.jpg", "cena_cidade.jpg", "cena_serra.jpg", "cena_noite.jpg", "cena_mar.jpg"];
}

[ShowcasePreview("gallery.base")]
public partial class GalleryBasePreview : ContentView
{
    public GalleryBasePreview()
    {
        InitializeComponent();
        Grid3.ItemsSource = SamplePhotos.All;
    }
}

[ShowcasePreview("gallery.styled")]
public partial class GalleryStyledPreview : ContentView
{
    public GalleryStyledPreview() => InitializeComponent();

    // A altura do mosaico acompanha a largura (a foto grande fica perto de quadrada no celular), com
    // teto de 380: numa tela larga, sem teto, o mosaico ocupava a tela inteira.
    private void OnMosaicSizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(Math.Min(Mosaic.Width * 0.62, 380));
        if (Mosaic.Width > 0 && Math.Abs(Mosaic.HeightRequest - height) > 1) Mosaic.HeightRequest = height;
    }

    private void OnTileTapped(object? sender, TappedEventArgs e) => StatusLabel.Text = $"Abrir: {e.Parameter}";
}

[ShowcasePreview("gallery.custom")]
public partial class GalleryCustomPreview : ContentView
{
    private bool _opening;

    public GalleryCustomPreview()
    {
        InitializeComponent();
        Thumbs.SizeChanged += (_, _) => BuildThumbs();
        Adaptive.Current.ClassChanged += OnWidthClassChanged;
        Unloaded += (_, _) => Adaptive.Current.ClassChanged -= OnWidthClassChanged;
        BuildThumbs();
    }

    private void OnWidthClassChanged(object? sender, EventArgs e) => BuildThumbs();

    // Três colunas no celular e cinco com mais espaço; as miniaturas são quadradas pela largura.
    private void BuildThumbs()
    {
        var columns = Adaptive.Current.IsCompact ? 3 : 5;
        var side = Thumbs.Width > 0 ? Math.Floor((Thumbs.Width - (columns - 1) * Thumbs.ColumnSpacing) / columns) : 100;
        if (Thumbs.Children.Count == SamplePhotos.All.Length && Thumbs.ColumnDefinitions.Count == columns
            && Thumbs.Children[0] is View first && Math.Abs(first.HeightRequest - side) < 1) return;

        Thumbs.Clear();
        Thumbs.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        Thumbs.RowDefinitions = [.. Enumerable.Range(0, (SamplePhotos.All.Length + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var i = 0; i < SamplePhotos.All.Length; i++)
        {
            var index = i;
            var tile = new Border
            {
                HeightRequest = side,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new Image { Source = SamplePhotos.All[i], Aspect = Aspect.AspectFill },
            };
            tile.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
            Motion.SetPress(tile, true);
            SemanticProperties.SetDescription(tile, $"Foto {i + 1} de {SamplePhotos.All.Length}");
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Open(index)) });
            Thumbs.Add(tile, i % columns, i / columns);
        }
    }

    // snippet:gallery.custom.code
    private async void Open(int index)
    {
        if (_opening || Popups.PageLocator.FindPage(this) is not { } page) return;
        _opening = true;
        await Theming.Modal.PushAsync(page.Navigation, new LightboxPage(SamplePhotos.All, index));
        _opening = false;
    }
    // /snippet:gallery.custom.code
}
