using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.Icons;

[ShowcasePreview("icons.base")]
public partial class IconsBasePreview : ContentView
{
    public IconsBasePreview() => InitializeComponent();
}

[ShowcasePreview("icons.mauiicons")]
public partial class IconsMauiIconsPreview : ContentView
{
    private static readonly FluentIcons[] Sample =
    [
        FluentIcons.Home24, FluentIcons.Search24, FluentIcons.Settings24, FluentIcons.Person24,
        FluentIcons.Mail24, FluentIcons.Chat24, FluentIcons.CalendarLtr24, FluentIcons.Clock24,
        FluentIcons.Folder24, FluentIcons.Document24, FluentIcons.Image24, FluentIcons.Camera24,
        FluentIcons.Share24, FluentIcons.Copy24, FluentIcons.Link24, FluentIcons.Bookmark24,
        FluentIcons.Cart24, FluentIcons.Wallet24, FluentIcons.Location24, FluentIcons.Globe24,
        FluentIcons.Cloud24, FluentIcons.ShieldCheckmark24, FluentIcons.Key24, FluentIcons.Rocket24,
    ];

    private readonly List<Border> _tiles = [];

    public IconsMauiIconsPreview()
    {
        InitializeComponent();

        foreach (var icon in Sample)
        {
            var glyph = new MauiIcon { Icon = icon, IconSize = 24, HorizontalOptions = LayoutOptions.Center };
            glyph.SetThemeColor(MauiIcon.IconColorProperty, "Ink");

            var name = new Label
            {
                Text = icon.ToString().TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'),
                FontFamily = "JakartaRegular",
                FontSize = 13,
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
            };
            name.SetThemeColor(Label.TextColorProperty, "InkTertiary");

            var tile = new Border
            {
                Padding = new Thickness(6, 14, 6, 10),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Content = new VerticalStackLayout { Spacing = 8, Children = { glyph, name } },
            };
            tile.SetThemeBrush(Border.StrokeProperty, "Hairline");
            SemanticProperties.SetDescription(tile, name.Text);
            _tiles.Add(tile);
        }
        Arrange(3);
    }

    // Colunas iguais que dividem a largura toda: com blocos de largura fixa, sobrava um vão à direita e o contorno da
    // esquerda saía cortado.
    private void OnGallerySizeChanged(object? sender, EventArgs e)
    {
        var columns = Math.Clamp((int)((Gallery.Width + 8) / 104), 3, 8);
        if (Gallery.Width > 0 && columns != Gallery.ColumnDefinitions.Count) Dispatcher.Dispatch(() => Arrange(columns));
    }

    private void Arrange(int columns)
    {
        Gallery.Clear();
        Gallery.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        Gallery.RowDefinitions = [.. Enumerable.Range(0, (_tiles.Count + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        foreach (var (index, tile) in _tiles.Index()) Gallery.Add(tile, index % columns, index / columns);
    }
}

[ShowcasePreview("icons.custom")]
public partial class IconsCustomPreview : ContentView
{
    public IconsCustomPreview()
    {
        InitializeComponent();
        OnToggled(this, EventArgs.Empty);
    }

    // O texto embaixo diz o que o toque faz agora, e o leitor de tela recebe a mesma frase.
    private void OnToggled(object? sender, EventArgs e)
    {
        if (MenuState is null || PlayState is null || HeartState is null) return;
        Describe(MenuIcon, MenuState, MenuIcon.IsActive ? "Aberto" : "Fechado", MenuIcon.IsActive ? "Fechar menu" : "Abrir menu");
        Describe(PlayIcon, PlayState, PlayIcon.IsActive ? "Tocando" : "Pausado", PlayIcon.IsActive ? "Pausar" : "Reproduzir");
        Describe(HeartIcon, HeartState, HeartIcon.IsActive ? "Curtido" : "Não curtido", HeartIcon.IsActive ? "Descurtir" : "Curtir");
    }

    private static void Describe(AnimatedIcon icon, Label state, string text, string action)
    {
        state.Text = text;
        SemanticProperties.SetDescription(icon, action);
    }
}

[ShowcasePreview("icons.styled")]
public partial class IconsStyledPreview : ContentView
{
    public IconsStyledPreview() => InitializeComponent();
}
