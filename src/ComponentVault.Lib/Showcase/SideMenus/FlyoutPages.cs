using ComponentVault.Lib.Theming;
using WindowsFlyout = Microsoft.Maui.Controls.PlatformConfiguration.WindowsSpecific;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:sidemenu.base.page
/// <summary>O menu do próprio MAUI: uma página para o menu (<c>Flyout</c>) e outra para o conteúdo (<c>Detail</c>).</summary>
public class RawFlyoutPage : FlyoutPage
{
    public RawFlyoutPage(FlyoutLayoutBehavior behavior, bool swipe, bool iconStrip)
    {
        FlyoutLayoutBehavior = behavior;
        IsGestureEnabled = swipe;
        // Só no Windows: fechado, sobra uma faixa em vez de sumir.
        if (iconStrip) WindowsFlyout.FlyoutPage.SetCollapseStyle(this, WindowsFlyout.CollapseStyle.Partial);

        var list = new CollectionView
        {
            ItemsSource = new[] { "Entrada", "Enviados", "Rascunhos", "Lixeira" }, SelectionMode = SelectionMode.Single, SelectedItem = "Entrada",
            ItemTemplate = new DataTemplate(() =>
            {
                var name = new Label { Padding = 16 };
                name.SetBinding(Label.TextProperty, static (string text) => text);
                return name;
            }),
        };
        list.SelectionChanged += (_, e) => Go((string)e.CurrentSelection[0]);

        // Sem Title, o MAUI recusa a página do menu.
        Flyout = new ContentPage { Title = "Menu", Content = list, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
        Go("Entrada");
    }

    private void Go(string place)
    {
        var close = new Button { Text = "Voltar ao catálogo", HorizontalOptions = LayoutOptions.Start };
        close.Clicked += async (_, _) => await Navigation.PopModalAsync();
        var page = new ContentPage
        {
            Title = place,
            Content = new VerticalStackLayout { Padding = 20, Spacing = 16, Children = { new Label { Text = $"Conteúdo de {place}" }, close } },
        };

        // O botão das três linhas só aparece quando o Detail é uma NavigationPage.
        Detail = new NavigationPage(page);

        // Escolher não fecha o menu sozinho. Lado a lado, fechar é proibido e lança uma exceção.
        if (((IFlyoutPageController)this).ShouldShowSplitMode) return;
        IsPresented = false;
    }
}
// /snippet:sidemenu.base.page
