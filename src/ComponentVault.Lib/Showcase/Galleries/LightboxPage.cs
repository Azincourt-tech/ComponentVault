using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Galleries;

// snippet:control.lightbox
/// <summary>
/// Foto em tela cheia sobre o app: abre como página modal, desliza para as outras fotos, mostra
/// "2 de 5" e fecha pelo X, pelo voltar do sistema ou arrastando a foto para baixo. No arrasto o
/// fundo clareia junto, para dizer que soltar fecha; soltar antes do limite volta a foto ao lugar.
/// </summary>
public class LightboxPage : ContentPage
{
    private const double DismissDistance = 140;

    private readonly IReadOnlyList<string> _photos;
    private readonly CarouselView _carousel;
    private readonly Label _counter = new() { TextColor = Colors.White, FontFamily = "JakartaMedium", FontSize = 15, VerticalOptions = LayoutOptions.Center };
    private readonly Grid _backdrop = new() { BackgroundColor = Colors.Black };
    private bool _closing;

    public LightboxPage(IReadOnlyList<string> photos, int start)
    {
        _photos = photos;
        BackgroundColor = Colors.Black;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None); // o preto vai até as bordas da tela
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);

        _carousel = new CarouselView
        {
            ItemsSource = photos,
            Loop = false,
            Position = start,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
            ItemTemplate = new DataTemplate(BuildPhoto),
        };
        _carousel.PositionChanged += (_, e) =>
        {
            UpdateCounter(e.CurrentPosition);
            SemanticScreenReader.Announce(SemanticProperties.GetDescription(_counter));
        };

        var close = new Border
        {
            WidthRequest = 44,
            HeightRequest = 44,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            BackgroundColor = Color.FromArgb("#33FFFFFF"),
            Content = new Label { Text = "✕", TextColor = Colors.White, FontSize = 19, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        close.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = Close()) });
        SemanticProperties.SetDescription(close, "Fechar foto");

        var top = new Grid
        {
            Padding = new Thickness(20, 16),
            ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)],
            VerticalOptions = LayoutOptions.Start,
        };
        top.Add(_counter);
        top.Add(close, 1);

        var root = new Grid { Children = { _backdrop, _carousel, top } };

        // No Windows o CarouselView não desliza com o mouse: setas nas laterais passam as fotos.
        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            root.Add(Arrow("‹", "Foto anterior", LayoutOptions.Start, -1));
            root.Add(Arrow("›", "Próxima foto", LayoutOptions.End, 1));
        }

        Content = root;
        UpdateCounter(start);
    }

    private Border Arrow(string glyph, string description, LayoutOptions side, int step)
    {
        var arrow = new Border
        {
            WidthRequest = 48,
            HeightRequest = 48,
            Margin = new Thickness(16, 0),
            HorizontalOptions = side,
            VerticalOptions = LayoutOptions.Center,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 24 },
            BackgroundColor = Color.FromArgb("#33FFFFFF"),
            Content = new Label { Text = glyph, TextColor = Colors.White, FontSize = 26, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        arrow.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                var next = Math.Clamp(_carousel.Position + step, 0, _photos.Count - 1);
                _carousel.ScrollTo(next, animate: true);
            }),
        });
        SemanticProperties.SetDescription(arrow, description);
        return arrow;
    }

    protected override void OnDisappearing()
    {
        SetImmersive(false);
        base.OnDisappearing();
    }

    // Preto de ponta a ponta: no Android as barras do sistema somem enquanto a foto está aberta
    // (voltam por um instante deslizando da borda), como num visualizador de fotos.
    private static void SetImmersive(bool on) => Immersive.Set(on);

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        SetImmersive(true);
        // Entrada: o fundo escurece e a foto cresce um pouco até o tamanho certo.
        if (ReducedMotion.IsOn) return;
        _backdrop.Opacity = 0;
        _carousel.Scale = 0.92;
        _carousel.Opacity = 0;
        await Task.WhenAll(_backdrop.FadeToAsync(1, 200), _carousel.FadeToAsync(1, 200), _carousel.ScaleToAsync(1, 260, Easing.CubicOut));
    }

    protected override bool OnBackButtonPressed()
    {
        _ = Close();
        return true;
    }

    private View BuildPhoto()
    {
        var image = new Image { Aspect = Aspect.AspectFit };
        SemanticProperties.SetDescription(image, "Foto"); // qual delas, o contador diz ao passar
        image.SetBinding(Image.SourceProperty, new Binding("."));
        var holder = new Grid { Children = { image } };

        // Arrastar para baixo fecha: a foto acompanha o dedo e o fundo clareia na mesma medida.
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += async (_, e) =>
        {
            if (_closing) return;
            switch (e.StatusType)
            {
                case GestureStatus.Running when Math.Abs(e.TotalY) > Math.Abs(e.TotalX):
                    holder.TranslationY = e.TotalY;
                    _backdrop.Opacity = 1 - Math.Min(0.7, Math.Abs(e.TotalY) / 400);
                    break;
                case GestureStatus.Completed:
                case GestureStatus.Canceled:
                    if (Math.Abs(holder.TranslationY) > DismissDistance) await Close(holder);
                    else
                    {
                        _ = holder.TranslateToAsync(0, 0, 200, Easing.CubicOut);
                        _ = _backdrop.FadeToAsync(1, 200);
                    }
                    break;
            }
        };
        holder.GestureRecognizers.Add(pan);
        Drag.SetAxis(holder, DragAxis.Vertical);
        return holder;
    }

    private void UpdateCounter(int position)
    {
        _counter.Text = $"{position + 1} de {_photos.Count}";
        SemanticProperties.SetDescription(_counter, $"Foto {position + 1} de {_photos.Count}");
    }

    private async Task Close(View? photo = null)
    {
        if (_closing) return;
        _closing = true;
        if (!ReducedMotion.IsOn)
        {
            var away = photo is null ? Task.CompletedTask : photo.TranslateToAsync(0, Math.Sign(photo.TranslationY) * Height, 180, Easing.CubicIn);
            await Task.WhenAll(away, _backdrop.FadeToAsync(0, 180), _carousel.FadeToAsync(0, 180));
        }
        await Navigation.PopModalAsync(false);
    }
}
// /snippet:control.lightbox
