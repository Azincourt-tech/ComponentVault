using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.sidemenupage
/// <summary>
/// O mesmo menu em tela cheia, onde a largura decide a forma: gaveta no celular, faixa de ícones ao deitar ou numa
/// janela média, painel fixo numa janela larga.
/// </summary>
public class SideMenuPage : ContentPage
{
    private readonly SideMenu _menu = new() { Shape = null, PanelWidth = 300 };
    private readonly MenuGlyph _glyph = new();
    private readonly MauiIcon _pin = new() { Icon = FluentIcons.Pin24, IconSize = 22, WidthRequest = 44, HeightRequest = 44 };

    private SideMenuPage()
    {
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);
        this.SetThemeColor(BackgroundColorProperty, "Ground");
        // Dos lados desvia da câmera, e embaixo, do teclado. Em cima e embaixo o menu e a tela vão até o fim, por trás das
        // barras do sistema: quem desvia delas é o que está dentro.
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.SoftInput);

        var close = new Button { Text = "Voltar ao catálogo", VerticalOptions = LayoutOptions.Center };
        close.SetDynamicResource(StyleProperty, "SecondaryButtonSmall");
        close.Clicked += async (_, _) => await Navigation.PopModalAsync(false);
        _pin.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        var pinTap = new TapGestureRecognizer();
        pinTap.Tapped += (_, _) => _menu.IsPinned = _menu.CurrentShape != MenuShape.Fixed;
        _pin.GestureRecognizers.Add(pinTap);

        var body = new ProjectPane(new HorizontalStackLayout { Children = { _glyph, _pin } }, close);
        var menu = new ProjectMenu(_menu);
        menu.Chosen += (_, path) => body.Show(path);
        body.Show(menu.Path);

        // Em tela cheia o gesto começa em qualquer ponto da metade de cá: rente à borda, o Android toma o arrasto
        // como "voltar", e o conteúdo daqui não precisa do deslizar para os lados.
        _menu.SizeChanged += (_, _) => _menu.Edge = _menu.Width / 2;
        _menu.Body = body;
        _menu.Menu = menu;
        _menu.Moved += (_, open) => _glyph.Progress = open;
        _menu.ShapeChanged += (_, shape) => ShowTools(shape);
        _glyph.Tapped += (_, _) => _menu.IsOpen = !_menu.IsOpen;
        Content = _menu;
        ShowTools(_menu.CurrentShape);
    }

    public static Task OpenAsync(INavigation navigation) => Theming.Modal.PushAsync(navigation, new SideMenuPage());

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Theming.Immersive.MatchBars();
    }

    // O voltar fecha primeiro o menu.
    protected override bool OnBackButtonPressed()
    {
        if (_menu.IsOpen) _menu.IsOpen = false;
        else _ = Navigation.PopModalAsync(false);
        return true;
    }

    private void ShowTools(MenuShape shape)
    {
        _glyph.IsVisible = shape != MenuShape.Fixed;
        _pin.IsVisible = shape != MenuShape.Drawer; // numa tela estreita não há como fixar
        _pin.Icon = shape == MenuShape.Fixed ? FluentIcons.PinOff24 : FluentIcons.Pin24;
        SemanticProperties.SetDescription(_pin, shape == MenuShape.Fixed ? "Soltar o menu" : "Fixar o menu aberto");
        ToolTipProperties.SetText(_pin, shape == MenuShape.Fixed ? "Soltar o menu" : "Fixar o menu aberto");
    }
}
// /snippet:control.sidemenupage
