using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Tooltips;

[ShowcasePreview("tooltip.base")]
public partial class TooltipBasePreview : ContentView
{
    public TooltipBasePreview() => InitializeComponent();
}

[ShowcasePreview("tooltip.styled")]
public partial class TooltipStyledPreview : ContentView
{
    private CancellationTokenSource? _autoHide;

    public TooltipStyledPreview()
    {
        InitializeComponent();
        Accessible.SetClose(Menu, HideAll);
    }

    private void OnInfoTapped(object? sender, TappedEventArgs e)
    {
        Show(Bubble, InfoButton, above: true);
        SemanticScreenReader.Announce(BubbleText.Text); // o balão some logo: quem ouve recebe o texto na hora
        // A dica some sozinha depois de 4 segundos, se ninguém tocar fora antes.
        _autoHide?.Cancel();
        _autoHide = new CancellationTokenSource();
        var token = _autoHide.Token;
        Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(4), () => { if (!token.IsCancellationRequested) HideAll(); });
    }

    private void OnMoreTapped(object? sender, TappedEventArgs e) => Show(Menu, MoreButton, above: false);

    private void OnMenuItemTapped(object? sender, TappedEventArgs e)
    {
        ResultLabel.Text = $"Escolhido: {e.Parameter}";
        HideAll();
    }

    private void OnOutsideTapped(object? sender, TappedEventArgs e) => HideAll();

    // snippet:tooltip.styled.code
    // Mostra o balão (ou o menu) junto do botão: em cima ou embaixo, alinhado ao botão e sem sair do palco.
    private void Show(Border popup, VisualElement anchor, bool above)
    {
        HideAll();
        Catcher.IsVisible = true;
        popup.IsVisible = true;
        Dispatcher.Dispatch(() =>
        {
            var target = Anchor.BoundsIn(anchor, Stage);
            var size = popup.Measure(Stage.Width, double.PositiveInfinity);
            var x = above ? target.Center.X - 24 : target.Right - size.Width;
            popup.TranslationX = Math.Clamp(x, 8, Math.Max(8, Stage.Width - size.Width - 8));
            popup.TranslationY = above ? target.Top - size.Height - 6 : target.Bottom + 4;
            popup.Scale = 0.96;
            _ = popup.FadeToAsync(1, ReducedMotion.IsOn ? 0u : 120u);
            _ = popup.ScaleToAsync(1, ReducedMotion.IsOn ? 0u : 120u, Easing.CubicOut);
        });
    }

    private void HideAll()
    {
        _autoHide?.Cancel();
        Catcher.IsVisible = false;
        foreach (var popup in new[] { Bubble, Menu })
        {
            popup.IsVisible = false;
            popup.Opacity = 0;
        }
    }
    // /snippet:tooltip.styled.code
}

[ShowcasePreview("tooltip.custom")]
public partial class TooltipCustomPreview : ContentView
{
    private bool _played;

    public TooltipCustomPreview()
    {
        InitializeComponent();
        // Abre sozinho na primeira vez, para o preview já mostrar o tour.
        Loaded += (_, _) =>
        {
            if (_played) return;
            _played = true;
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), StartTour);
        };
    }

    // snippet:tooltip.custom.steps
    private void StartTour()
    {
        ReplayButton.IsEnabled = false;
        Tour.Start(
        [
            new(SearchBox, "Busque pelo nome", "Ou por tag e biblioteca: \"gráfico\", \"syncfusion\", \"senha\"."),
            new(CustomChip, "Filtre pela origem", "Custom mostra só o que foi desenhado à mão, sem biblioteca."),
            new(Fab, "Sugira um componente", TapWord.Say("Falta algum? Toque aqui e conte o que precisa.")),
        ]);
    }
    // /snippet:tooltip.custom.steps

    private void OnTourFinished(object? sender, EventArgs e) => ReplayButton.IsEnabled = true;

    private void OnReplayClicked(object? sender, EventArgs e) => StartTour();
}
