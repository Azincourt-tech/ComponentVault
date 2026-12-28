using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.PlatformConfiguration.WindowsSpecific;
using Microsoft.Maui.Platform;
using FlyoutPage = Microsoft.Maui.Controls.FlyoutPage;
using WindowsFlyout = Microsoft.Maui.Controls.PlatformConfiguration.WindowsSpecific.FlyoutPage;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:sidemenu.styled.page
/// <summary>
/// O <see cref="FlyoutPage"/> com o visual do app. A gaveta, o arrasto pela borda, o escurecer e as três linhas que viram
/// seta são do sistema; daqui vêm as cores, o menu com marca que desliza e a forma que muda com a largura.
/// </summary>
public class StyledFlyoutPage : FlyoutPage
{
    private readonly MenuList _list = new() { Tree = new MenuTree(MailDemo.Folders) };
    private readonly MailPane _mail = new(showsTitle: false);
    private readonly Button _leave = new() { Text = "Voltar ao catálogo", Margin = new Thickness(16) };
    private readonly Grid _leaveIcon = new() { WidthRequest = MenuPlan.RailWidth, HeightRequest = 56, HorizontalOptions = LayoutOptions.Start, BackgroundColor = Colors.Transparent, IsVisible = false };
    private readonly ContentPage _screen;
    private readonly FlyoutLayoutBehavior? _behavior;

    /// <param name="behavior">Nulo: a largura decide.</param>
    public StyledFlyoutPage(FlyoutLayoutBehavior? behavior = null)
    {
        _behavior = behavior;
        this.SetThemeColor(BackgroundColorProperty, "Ground"); // no Windows, a faixa do título mostraria o fundo do sistema
        _list.Select("entrada");
        _list.Chosen += (_, node) => Go(node);
        _list.RoomNeeded += (_, _) => IsPresented = true;

        // Fechado, o menu do Windows deixa 72 à vista: o botão não cabe, e um ícone fica no lugar dele.
        _leave.SetDynamicResource(StyleProperty, "SecondaryButton");
        _leave.Clicked += async (_, _) => await Navigation.PopModalAsync();
        var arrow = new MauiIcon { Icon = FluentIcons.ChevronLeft24, IconSize = 22, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        arrow.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        _leaveIcon.Add(arrow);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await Navigation.PopModalAsync();
        _leaveIcon.GestureRecognizers.Add(tap);
        SemanticProperties.SetDescription(_leaveIcon, _leave.Text);
        ToolTipProperties.SetText(_leaveIcon, _leave.Text);
        var menu = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
        menu.Add(new MenuProfile(), 0, 0);
        menu.Add(new ScrollView { Content = _list }, 0, 1);
        menu.Add(_leave, 0, 2);
        menu.Add(_leaveIcon, 0, 2);
        Flyout = new ContentPage { Title = "Menu", Content = menu };
        Flyout.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");

        _screen = new ContentPage { Title = "Entrada", Content = _mail };
        _screen.SetThemeColor(BackgroundColorProperty, "Ground");
        var navigation = new NavigationPage(_screen);
        navigation.SetThemeColor(NavigationPage.BarBackgroundColorProperty, "Ground");
        navigation.SetThemeColor(NavigationPage.BarTextColorProperty, "Ink");
        Detail = navigation;

        // No Windows, fechado, sobra a faixa de ícones.
        WindowsFlyout.SetCollapseStyle(this, CollapseStyle.Partial);
        WindowsFlyout.SetCollapsedPaneWidth(this, MenuPlan.RailWidth);
        IsPresentedChanged += (_, _) => ShowNames(animated: true);
        ApplyWidth();
        Adaptive.Current.ClassChanged += OnClassChanged;
        Disappearing += (_, _) => Adaptive.Current.ClassChanged -= OnClassChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Immersive.MatchBars();
#if ANDROID
        PaintTop(attempts: 20);
#endif
    }

#if ANDROID
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.PlatformView is Android.Views.View drawer) drawer.LayoutChange += (_, e) => { if (e.Bottom - e.Top != e.OldBottom - e.OldTop) KeepEdge(drawer); };
    }

    // Na navegação por gestos, arrastar pela borda é "voltar", e a gaveta nem começa. O Android deixa o app ficar com até
    // 200 da altura de cada borda: aqui, a faixa do meio, onde o polegar chega.
    private static void KeepEdge(Android.Views.View drawer)
    {
        var density = drawer.Resources?.DisplayMetrics?.Density ?? 1;
        var (middle, half, depth) = (drawer.Height / 2, (int)(100 * density), (int)(40 * density));
        AndroidX.Core.View.ViewCompat.SetSystemGestureExclusionRects(drawer, [new Android.Graphics.Rect(0, middle - half, depth, middle + half)]);
    }

    // BarBackgroundColor pinta só a barra do título. Atrás da hora fica o AppBarLayout, na cor primária do tema do Android.
    private void PaintTop(int attempts)
    {
        if (Handler?.PlatformView is Android.Views.ViewGroup root && Find(root) is { } top) top.SetBackgroundColor(ThemeColors.Resolve("Ground", Colors.White).ToPlatform());
        else if (attempts > 0) Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(50), () => PaintTop(attempts - 1)); // a página de dentro ainda não entrou

        static Google.Android.Material.AppBar.AppBarLayout? Find(Android.Views.ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                if (group.GetChildAt(i) is Google.Android.Material.AppBar.AppBarLayout bar) return bar;
                if (group.GetChildAt(i) is Android.Views.ViewGroup inner && Find(inner) is { } found) return found;
            }
            return null;
        }
    }
#endif

    private bool IsSplit => ((IFlyoutPageController)this).ShouldShowSplitMode;

    private void OnClassChanged(object? sender, EventArgs e) => ApplyWidth();

    private void ApplyWidth()
    {
        FlyoutLayoutBehavior = _behavior ?? (Adaptive.Current.Class == WidthClass.Expanded ? FlyoutLayoutBehavior.Split : FlyoutLayoutBehavior.Popover);
        ShowNames(animated: false);
    }

    // Trocar o conteúdo da mesma página, em vez de criar outra, evita a tela piscar atrás do menu que fecha.
    private void Go(MenuNode node)
    {
        _screen.Title = node.Title;
        _mail.Show(node.Id);
        if (!IsSplit) IsPresented = false;
    }

    private void ShowNames(bool animated)
    {
        if (!OperatingSystem.IsWindows()) return; // nos outros sistemas a gaveta fechada some inteira
        var target = IsPresented || IsSplit ? 1d : 0;
        (_leave.IsVisible, _leaveIcon.IsVisible) = (target > 0, target <= 0);
        if (!animated || ReducedMotion.IsOn) { _list.Openness = target; return; }
        this.Animate("Names", v => _list.Openness = v, _list.Openness, target, length: 180, easing: Easing.CubicOut);
    }
}
// /snippet:sidemenu.styled.page
