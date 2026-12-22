using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.MediaCarousels;

/// <summary>Um slide: a foto de fundo e o texto por cima.</summary>
public sealed record MediaSlide(string Image, string Title, string Text);

internal static class SampleSlides
{
    public static readonly MediaSlide[] All =
    [
        new("cena_por_do_sol.jpg", "Trilha do pôr do sol", "Seis quilômetros, com chegada no mirante às 18h."),
        new("cena_cidade.jpg", "Uma noite no centro", "Roteiro a pé pelos prédios antigos e cafés."),
        new("cena_serra.jpg", "Fim de semana na serra", "Duas noites em cabana, com café da manhã."),
        new("cena_noite.jpg", "Acampar sob a lua", "Céu limpo e longe das luzes da cidade."),
        new("cena_mar.jpg", "Primeiro mergulho do dia", "Saída de barco às 6h, equipamento incluso."),
    ];
}

[ShowcasePreview("mediacarousel.base")]
public partial class MediaCarouselBasePreview : ContentView
{
    public MediaCarouselBasePreview()
    {
        InitializeComponent();
        Slides.ItemsSource = SampleSlides.All;
    }
}

[ShowcasePreview("mediacarousel.styled")]
public partial class MediaCarouselStyledPreview : ContentView
{
    // snippet:mediacarousel.styled.code
    private bool _paused;

    public MediaCarouselStyledPreview()
    {
        InitializeComponent();
        Slides.ItemsSource = SampleSlides.All;
        Progress.Count = SampleSlides.All.Length;
        Progress.Completed += (_, _) => GoTo(Progress.Index + 1);

        // Arrastar pausa enquanto o dedo está na foto; o slide novo começa do zero.
        Slides.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CarouselView.IsDragging)) UpdatePlayback(); };
        Slides.PositionChanged += (_, e) => Show(e.CurrentPosition);
        Loaded += (_, _) => UpdatePlayback();

        // Com "reduzir movimento" nada passa sozinho, então não há o que pausar.
        PlayButton.IsVisible = !ReducedMotion.IsOn;
        Show(0);
    }

    private void OnPreviousTapped(object? sender, TappedEventArgs e) => GoTo(Progress.Index - 1);

    private void OnNextTapped(object? sender, TappedEventArgs e) => GoTo(Progress.Index + 1);

    // O toque na foto e o botão fazem o mesmo: pausam até a pessoa tocar de novo.
    private void OnPauseTapped(object? sender, TappedEventArgs e)
    {
        _paused = !_paused;
        PlayIcon.Icon = _paused ? FluentIcons.Play24 : FluentIcons.Pause24;
        SemanticProperties.SetDescription(PlayButton, _paused ? "Tocar" : "Pausar");
        UpdatePlayback();
    }

    // Depois do último volta ao primeiro, sem rebobinar a fila inteira na tela.
    private void GoTo(int index)
    {
        var count = SampleSlides.All.Length;
        var target = (index + count) % count;
        Slides.ScrollTo(target, animate: target == index && !ReducedMotion.IsOn);
        Show(target);
        UpdatePlayback();
    }

    private void Show(int index)
    {
        if (index != Progress.Index) Progress.Show(index);
        PositionLabel.Text = $"{index + 1} de {SampleSlides.All.Length}";
    }

    private void UpdatePlayback()
    {
        if (_paused || Slides.IsDragging || !IsLoaded) Progress.Pause();
        else Progress.Play();
    }
    // /snippet:mediacarousel.styled.code

    // 16:9 pela largura, com teto: numa janela larga a foto não ocupa a tela inteira.
    private void OnFrameSizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(Math.Clamp(PhotoFrame.Width * 9 / 16, 210, 380));
        if (PhotoFrame.Width > 0 && Math.Abs(PhotoFrame.HeightRequest - height) > 1) PhotoFrame.HeightRequest = height;
    }
}

[ShowcasePreview("mediacarousel.custom")]
public partial class MediaCarouselCustomPreview : ContentView
{
    public MediaCarouselCustomPreview()
    {
        InitializeComponent();
        PauseButton.IsVisible = !ReducedMotion.IsOn;
        Story.Changed += (_, _) => UpdateLabels();
        Story.Slides = SampleSlides.All;
    }

    private void UpdateLabels()
    {
        CounterLabel.Text = $"{Story.CurrentIndex + 1} de {Story.Slides.Count}";
        PauseButton.Text = Story.IsPaused ? "Tocar" : "Pausar";
    }

    private void OnPreviousClicked(object? sender, EventArgs e) => Story.Previous();

    private void OnNextClicked(object? sender, EventArgs e) => Story.Next();

    private void OnPauseClicked(object? sender, EventArgs e) => Story.IsPaused = !Story.IsPaused;

    // Em pé, como um story, no celular; na janela larga o teto de 440 deixa a foto deitada.
    private void OnStorySizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(Math.Min(Story.Width * 1.2, 440));
        if (Story.Width > 0 && Math.Abs(Story.HeightRequest - height) > 1) Story.HeightRequest = height;
    }
}
