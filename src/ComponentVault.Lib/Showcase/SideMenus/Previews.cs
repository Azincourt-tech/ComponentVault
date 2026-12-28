using ComponentVault.Lib.Theming;
using Syncfusion.Maui.Toolkit.NavigationDrawer;
using SwitchToggled = Microsoft.Maui.Controls.ToggledEventArgs;
using DrawerToggled = Syncfusion.Maui.Toolkit.NavigationDrawer.ToggledEventArgs;

namespace ComponentVault.Lib.Showcase.SideMenus;

[ShowcasePreview("sidemenu.base")]
public partial class SideMenuBasePreview : ContentView
{
    public SideMenuBasePreview()
    {
        InitializeComponent();
        Behavior.ItemsSource = Enum.GetNames<FlyoutLayoutBehavior>();
        Behavior.SelectedItem = nameof(FlyoutLayoutBehavior.Popover);
    }

    private async void OnOpenClicked(object? sender, EventArgs e) => await Modal.PushAsync(Navigation,
        new RawFlyoutPage(Enum.Parse<FlyoutLayoutBehavior>((string)Behavior.SelectedItem), Swipe.IsToggled, Strip.IsToggled));
}

[ShowcasePreview("sidemenu.styled")]
public partial class SideMenuStyledPreview : ContentView
{
    public SideMenuStyledPreview() => InitializeComponent();

    private async void OnOverTapped(object? sender, TappedEventArgs e) =>
        await Modal.PushAsync(Navigation, new StyledFlyoutPage(FlyoutLayoutBehavior.Popover));

    private async void OnAutoTapped(object? sender, TappedEventArgs e) => await Modal.PushAsync(Navigation, new StyledFlyoutPage());
}

[ShowcasePreview("sidemenu.custom")]
public partial class SideMenuCustomPreview : ContentView
{
    private sealed record Trail(string Name, double Km, bool Water, bool Dogs);

    private static readonly Trail[] AllTrails =
    [
        new("Trilha da Pedra Alta", 7.5, false, true), new("Cachoeira do Poço Azul", 3.2, true, false), new("Mirante da Serra", 4.8, false, true),
        new("Vale dos Ipês", 2.1, false, true), new("Garganta do Rio Fundo", 9.4, true, true),
    ];

    private readonly MenuGlyph _liquidGlyph = new();
    private readonly MenuGlyph _shrinkGlyph = new();
    private readonly MenuGlyph _shapesGlyph = new();
    private readonly ProjectPane _project;
    private readonly ProjectMenu _projectMenu;

    public SideMenuCustomPreview()
    {
        InitializeComponent();
        BuildLiquid();
        BuildShrink();

        _projectMenu = new ProjectMenu(Shapes);
        _project = new ProjectPane(_shapesGlyph);
        _projectMenu.Chosen += (_, path) => _project.Show(path);
        _project.Show(_projectMenu.Path);
        _shapesGlyph.Tapped += (_, _) => Shapes.IsOpen = !Shapes.IsOpen;
        (Shapes.Menu, Shapes.Body) = (_projectMenu, _project);
        ShapePicker.Items = ["Gaveta", "Faixa", "Fixo"];
        ShowShape(MenuShape.Rail);
        ListTrails();
    }

    // snippet:sidemenu.custom.code
    // O menu, a tela e o ícone só se conhecem por aqui: IsOpen abre e fecha, e Moved leva o avanço até o ícone.
    private void BuildLiquid()
    {
        var mail = new MailPane(_liquidGlyph);
        var folders = new MenuList { Tree = new MenuTree(MailDemo.Folders) };
        folders.Select("entrada");
        folders.Chosen += (_, node) => { mail.Show(node.Id); Liquid.IsOpen = false; };
        _liquidGlyph.Tapped += (_, _) => Liquid.IsOpen = !Liquid.IsOpen;
        Liquid.Body = mail;
        var menu = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        menu.Add(new MenuProfile(), 0, 0);
        menu.Add(new MenuScroll { Menu = Liquid, Content = folders }, 0, 1);
        Liquid.Menu = menu;
    }

    private void OnLiquidMoved(object? sender, double open) => _liquidGlyph.Progress = open;
    // /snippet:sidemenu.custom.code

    private void OnShrinkMoved(object? sender, double open) => _shrinkGlyph.Progress = open;

    private void OnShapesMoved(object? sender, double open) => _shapesGlyph.Progress = Shapes.CurrentShape == MenuShape.Fixed ? 0 : open;

    // O menu fica direto sobre o degradê: nomes grandes, sem ícone, um embaixo do outro.
    private void BuildShrink()
    {
        var mail = new MailPane(_shrinkGlyph);
        _shrinkGlyph.Tapped += (_, _) => Shrink.IsOpen = !Shrink.IsOpen;
        Shrink.Body = mail;

        var rows = new VerticalStackLayout { Padding = new Thickness(24, 0, 0, 0), Spacing = 4, VerticalOptions = LayoutOptions.Center };
        var labels = new List<Label>();
        foreach (var folder in MailDemo.Folders)
        {
            var label = new Label { Text = folder.Title, TextColor = Colors.White, FontSize = 22, MinimumHeightRequest = 48, VerticalTextAlignment = TextAlignment.Center };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => { mail.Show(folder.Id); Mark(label); Shrink.IsOpen = false; };
            label.GestureRecognizers.Add(tap);
            labels.Add(label);
            rows.Add(label);
        }
        Mark(labels[0]);
        Shrink.Menu = rows;

        void Mark(Label chosen)
        {
            foreach (var label in labels)
            {
                label.FontFamily = label == chosen ? "JakartaBold" : "JakartaRegular";
                label.TextColor = label == chosen ? Color.FromArgb("#FFBA08") : Colors.White;
                SemanticProperties.SetDescription(label, label == chosen ? $"{label.Text}, você está aqui" : label.Text);
            }
        }
    }

    // ---- Três formas ----

    private void OnShapePicked(object? sender, int index)
    {
        Shapes.Shape = (MenuShape)index;
        ShowShape((MenuShape)index);
    }

    private void OnShapesFrameSized(object? sender, EventArgs e) => FitShape();

    // O painel fixo pede uma janela larga. Num card estreito, ela aparece inteira, em miniatura, em vez de espremida.
    private void FitShape()
    {
        if (Shapes.Parent is not Border { Width: > 0 } frame) return;
        const double window = 540;
        var scale = Shapes.Shape == MenuShape.Fixed ? Math.Min(1, frame.Width / window) : 1;
        (Shapes.AnchorX, Shapes.AnchorY, Shapes.Scale) = (0, 0, scale);
        Shapes.HorizontalOptions = scale < 1 ? LayoutOptions.Start : LayoutOptions.Fill;
        Shapes.VerticalOptions = scale < 1 ? LayoutOptions.Start : LayoutOptions.Fill;
        Shapes.WidthRequest = scale < 1 ? window : -1;
        Shapes.HeightRequest = scale < 1 ? frame.Height / scale : -1;
    }

    private void ShowShape(MenuShape shape)
    {
        FitShape();
        _shapesGlyph.IsVisible = shape != MenuShape.Fixed;
        ShapeNote.Text = shape switch
        {
            MenuShape.Drawer => "Até 600 de largura: o menu some e abre por cima.",
            MenuShape.Rail => "De 600 a 1000: os ícones ficam à vista. Toque num grupo para abrir.",
            _ => "A partir de 1000: aberto o tempo todo, ao lado do conteúdo.",
        } + " Em tela cheia, a largura escolhe sozinha.";
    }

    private async void OnFullScreenClicked(object? sender, EventArgs e) => await SideMenuPage.OpenAsync(Navigation);

    // ---- Filtros ----

    private void OnFiltersClicked(object? sender, EventArgs e) => Filters.IsOpen = true;

    private void OnShowTrailsClicked(object? sender, EventArgs e) => Filters.IsOpen = false;

    private void OnFilterToggled(object? sender, SwitchToggled e) => ListTrails();

    private void ListTrails()
    {
        var found = AllTrails.Where(trail => (!ShortOnly.IsToggled || trail.Km <= 5) && (!WaterOnly.IsToggled || trail.Water) && (!DogsOnly.IsToggled || trail.Dogs)).ToList();
        var active = new[] { ShortOnly, WaterOnly, DogsOnly }.Count(filter => filter.IsToggled);
        var count = found.Count switch { 0 => "Nenhuma trilha", 1 => "1 trilha", _ => $"{found.Count} trilhas" };
        TrailCount.Text = count;
        FilterButton.Text = active == 0 ? "Filtros" : $"Filtros ({active})";
        OfferTrails(count, found.Count > 0);
        Trails.Clear();
        foreach (var trail in found)
        {
            var name = new Label { Text = trail.Name, LineHeight = 1 };
            name.SetDynamicResource(StyleProperty, "Body");
            var facts = new Label { Text = string.Join(" · ", new[] { $"{trail.Km:0.0} km", trail.Water ? "cachoeira" : null, trail.Dogs ? "aceita cães" : null }.Where(fact => fact is not null)) };
            facts.SetDynamicResource(StyleProperty, "BodySmall");
            Trails.Add(new VerticalStackLayout { Padding = new Thickness(0, 9), Spacing = 1, Children = { name, facts } });
        }
    }

    // O botão diz o que vai aparecer antes de fechar; sem resultado, não há o que ver.
    private void OfferTrails(string count, bool any)
    {
        ShowTrails.Text = any ? $"Ver {count}" : count;
        ShowTrails.IsEnabled = any;
    }
}

[ShowcasePreview("sidemenu.syncfusion")]
public partial class SideMenuSyncfusionPreview : ContentView
{
    private readonly MenuGlyph _glyph = new();
    private readonly MailPane _mail;
    private bool _chosen;

    public SideMenuSyncfusionPreview()
    {
        InitializeComponent();
        _mail = new MailPane(_glyph);
        _glyph.Tapped += (_, _) => Drawer.ToggleDrawer();
        Drawer.ContentView = _mail;
        Folders.Tree = new MenuTree(MailDemo.Folders);
        Folders.Select("entrada");
        Sides.Items = ["Esquerda", "Direita", "Cima", "Baixo"];
        Transitions.Items = ["Por cima", "Empurra", "Revela"];
        Drag.SetAxis(Drawer, DragAxis.Horizontal);
        Describe(MailDemo.Folders[0]);
    }

    // snippet:sidemenu.syncfusion.code
    private void OnMenuClicked(object? sender, EventArgs e) => Drawer.ToggleDrawer();

    private void OnDetailsClicked(object? sender, EventArgs e) => Drawer.ToggleSecondaryDrawer();

    private void OnToggled(object? sender, DrawerToggled e) =>
        Status.Text = $"{(e.IsPrimary ? "Menu" : "Detalhes")}: {(e.IsOpen ? "aberto" : "fechado")}.";

    // Cancel impede o fechamento, venha ele do toque fora, do arrasto ou do código.
    private void OnClosing(object? sender, DrawerCancelEventArgs e)
    {
        if (!e.IsPrimary || !MustChoose.IsToggled || _chosen) return;
        e.Cancel = true;
        Status.Text = "Escolha uma pasta para fechar o menu.";
    }

    private void OnChosen(object? sender, MenuNode node)
    {
        _chosen = true;
        _mail.Show(node.Id);
        Describe(node);
        Main.IsOpen = false;
        _chosen = false;
    }

    private void OnSideChanged(object? sender, int index)
    {
        Main.Position = index switch { 1 => Position.Right, 2 => Position.Top, 3 => Position.Bottom, _ => Position.Left };
        // A segunda gaveta fica do lado oposto; em cima e embaixo, à direita.
        Second.Position = Main.Position == Position.Right ? Position.Left : Position.Right;
        Drag.SetAxis(Drawer, index < 2 ? DragAxis.Horizontal : DragAxis.Both);
    }

    private void OnTransitionChanged(object? sender, int index) =>
        Main.Transition = Second.Transition = index switch { 1 => Transition.Push, 2 => Transition.Reveal, _ => Transition.SlideOnTop };
    // /snippet:sidemenu.syncfusion.code

    private void OnSwipeToggled(object? sender, SwitchToggled e) => Main.EnableSwipeGesture = Second.EnableSwipeGesture = e.Value;

    private void OnLeaveClicked(object? sender, EventArgs e) => Status.Text = "O rodapé fica sempre à vista, mesmo com a lista longa.";

    private void Describe(MenuNode folder)
    {
        var count = MailDemo.In(folder.Id).Count;
        Details.Text = $"{folder.Title}: {count switch { 0 => "nenhuma mensagem", 1 => "1 mensagem", _ => $"{count} mensagens" }}.";
    }
}
