using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.SideMenus;

/// <summary>O correio de exemplo: as pastas do menu e as mensagens de cada uma.</summary>
public static class MailDemo
{
    public sealed record Mail(string From, string Subject, string Time);

    public static IReadOnlyList<MenuNode> Folders { get; } =
    [
        new("entrada", "Entrada", nameof(FluentIcons.Mail24), Count: 4),
        new("salvos", "Salvos", nameof(FluentIcons.Bookmark24)),
        new("enviados", "Enviados", nameof(FluentIcons.Send24)),
        new("rascunhos", "Rascunhos", nameof(FluentIcons.Edit24), Count: 1),
        new("lixeira", "Lixeira", nameof(FluentIcons.Delete24)),
    ];

    public static IReadOnlyList<Mail> In(string folder) => folder switch
    {
        "entrada" =>
        [
            new("Marina Costa", "Fotos da caminhada de domingo", "09:42"),
            new("Biblioteca", "Seu livro reservado chegou", "08:15"),
            new("Rafael Nunes", "Mudança de horário na quinta", "ontem"),
            new("Clube do Café", "O lote de dezembro saiu", "ontem"),
        ],
        "salvos" => [new("Tereza Lima", "Receita do bolo de fubá", "12 dez"), new("Oficina Sol", "Orçamento da bicicleta", "3 dez")],
        "enviados" => [new("Para Rafael", "Quinta às 15h está ótimo", "ontem"), new("Para Marina", "Levo a garrafa térmica", "sáb")],
        "rascunhos" => [new("Sem destinatário", "Ideias para o jardim", "sex")],
        _ => [],
    };
}

/// <summary>A tela do correio, igual em todos os níveis, para comparar só o menu.</summary>
public class MailPane : ContentView
{
    private static readonly Color[] Tones = [Color.FromArgb("#9D0208"), Color.FromArgb("#0F766E"), Color.FromArgb("#B45309"), Color.FromArgb("#475569")];
    private readonly Label _title = new() { VerticalOptions = LayoutOptions.Center };
    private readonly VerticalStackLayout _mails = new() { Spacing = 0 };

    /// <param name="leading">O botão do menu, à esquerda do título. Sem ele e sem título, quem os mostra é a barra do sistema.</param>
    public MailPane(View? leading = null, bool showsTitle = true)
    {
        _title.SetDynamicResource(StyleProperty, "CardTitle");
        _title.FontSize = 20;
        var top = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 4, MinimumHeightRequest = 60, Padding = new Thickness(leading is null ? 20 : 8, 0, 16, 0), IsVisible = showsTitle };
        if (leading is not null) top.Add(leading, 0, 0);
        top.Add(_title, 1, 0);
        var root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        root.SetThemeColor(BackgroundColorProperty, "Ground");
        root.Add(top, 0, 0);
        root.Add(_mails, 0, 1);
        Content = root;
        Show("entrada");
    }

    public void Show(string folder)
    {
        _title.Text = MailDemo.Folders.First(node => node.Id == folder).Title;
        _mails.Clear();
        var mails = MailDemo.In(folder);
        if (mails.Count == 0)
        {
            var empty = new Label { Text = "Nada por aqui.", Margin = new Thickness(20, 24) };
            empty.SetDynamicResource(StyleProperty, "BodyMuted");
            _mails.Add(empty);
        }
        for (var i = 0; i < mails.Count; i++) _mails.Add(Row(mails[i], Tones[i % Tones.Length]));
    }

    private static Grid Row(MailDemo.Mail mail, Color tone)
    {
        var initials = string.Concat(mail.From.Split(' ').Where(word => word.Length > 2).Take(2).Select(word => word[0]));
        var avatar = new Border
        {
            StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 20 }, WidthRequest = 40, HeightRequest = 40, BackgroundColor = tone, VerticalOptions = LayoutOptions.Center,
            Content = new Label { Text = initials.ToUpperInvariant(), FontAutoScalingEnabled = false, TextColor = Colors.White, FontFamily = "JakartaSemiBold", FontSize = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        Accessible.Hide(avatar); // o nome vem logo ao lado
        var from = new Label { Text = mail.From, FontFamily = "JakartaSemiBold", FontSize = 15, LineBreakMode = LineBreakMode.TailTruncation };
        from.SetThemeColor(Label.TextColorProperty, "Ink");
        var subject = new Label { Text = mail.Subject, FontFamily = "JakartaRegular", FontSize = 14, LineBreakMode = LineBreakMode.TailTruncation };
        subject.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        var time = new Label { Text = mail.Time, FontFamily = "JakartaRegular", FontSize = 13, VerticalOptions = LayoutOptions.Start, Margin = new Thickness(0, 2, 0, 0) };
        time.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, Padding = new Thickness(20, 12, 16, 12) };
        row.Add(avatar, 0, 0);
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { from, subject } }, 1, 0);
        row.Add(time, 2, 0);
        return row;
    }
}

/// <summary>Quem está usando o app, no alto do menu.</summary>
public class MenuProfile : Grid
{
    public MenuProfile()
    {
        ColumnDefinitions = [new(MenuPlan.RailWidth), new(GridLength.Star)];
        MinimumHeightRequest = 84;
        var avatar = new Border
        {
            StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 22 }, WidthRequest = 44, HeightRequest = 44, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            Background = new LinearGradientBrush([new GradientStop(Color.FromArgb("#FAA307"), 0), new GradientStop(Color.FromArgb("#DC2F02"), 1)], new Point(0, 0), new Point(1, 1)),
            Content = new Label { Text = "LP", FontAutoScalingEnabled = false, TextColor = Color.FromArgb("#370617"), FontFamily = "JakartaBold", FontSize = 15, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        Accessible.Hide(avatar);
        var name = new Label { Text = "Lia Prado", FontFamily = "JakartaSemiBold", FontSize = 17 };
        name.SetThemeColor(Label.TextColorProperty, "Ink");
        var account = new Label { Text = "Conta pessoal", FontFamily = "JakartaRegular", FontSize = 13 };
        account.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        this.Add(avatar, 0, 0);
        this.Add(new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { name, account } }, 1, 0);
    }
}

// snippet:sidemenu.project
/// <summary>
/// A rolagem do menu. Só segura a rolagem da página em volta quando a lista não cabe e o menu está à vista: sem isso, ou
/// a lista não rolaria, ou a página travaria com o dedo em cima dela.
/// </summary>
public class MenuScroll : ScrollView
{
    private SideMenu? _menu;

    public MenuScroll()
    {
        SizeChanged += (_, _) => Hold();
        PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ContentSize)) Hold(); };
        Hold();
    }

    public SideMenu? Menu
    {
        get => _menu;
        set
        {
            _menu = value;
            if (value is not null) value.Moved += (_, _) => Hold();
            Hold();
        }
    }

    private void Hold()
    {
        var shown = _menu is null || _menu.IsOpen || _menu.CurrentShape == MenuShape.Fixed;
        var axis = shown && ContentSize.Height > Height + 1 ? DragAxis.Vertical : DragAxis.None;
        if (Drag.GetAxis(this) != axis) Drag.SetAxis(this, axis);
    }
}

/// <summary>
/// O conteúdo do menu de um app grande: busca, grupos, números e o botão de fixar. Serve às três formas: na faixa de
/// ícones, só sobra o que cabe em 72.
/// </summary>
public class ProjectMenu : Grid
{
    private readonly VaultTextField _search = new() { Placeholder = "Buscar no menu", ReturnType = ReturnType.Search, RefusesInitialFocus = true, Margin = new Thickness(14, 0) };
    private readonly Grid _searchIcon = new() { HeightRequest = 48, WidthRequest = MenuPlan.RailWidth, HorizontalOptions = LayoutOptions.Start, BackgroundColor = Colors.Transparent };
    private readonly Label _nothing = new() { Text = "Nada com esse nome no menu.", IsVisible = false, Margin = new Thickness(20, 12) };
    private readonly MenuTree _tree = new(Nodes);
    private readonly SideMenu _menu;

    public ProjectMenu(SideMenu menu, string start = "app")
    {
        _menu = menu;
        RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
        RowSpacing = 10;
        Padding = new Thickness(0, 16, 0, 0);
        _nothing.SetDynamicResource(StyleProperty, "BodySmall");
        var lens = new MauiIcon { Icon = FluentIcons.Search24, IconSize = 22, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        lens.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        _searchIcon.Add(lens);
        SemanticProperties.SetDescription(_searchIcon, "Buscar no menu");

        List = new MenuList { Tree = _tree };
        List.Select(start);
        List.RoomNeeded += (_, _) => menu.IsOpen = true;
        List.Chosen += (_, node) =>
        {
            if (_search.Text?.Length > 0) _search.Text = ""; // achou: a busca sai, e o caminho até o item fica aberto
            menu.IsOpen = false; // fixo, isto não faz nada
            Chosen?.Invoke(this, _tree.PathTo(node.Id));
        };
        _search.TextChanged += (_, e) =>
        {
            _tree.Query = e.NewTextValue ?? "";
            List.Refresh();
            _nothing.IsVisible = _tree.IsSearching && _tree.Rows().Count == 0;
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => { menu.IsOpen = true; await Task.Delay(260); _search.FocusInput(); };
        _searchIcon.GestureRecognizers.Add(tap);

        var scroll = new MenuScroll { Menu = menu, Content = new VerticalStackLayout { Padding = new Thickness(0, 0, 0, 16), Children = { _nothing, List } } };
        this.Add(_search, 0, 0);
        this.Add(_searchIcon, 0, 0);
        this.Add(scroll, 0, 1);
        menu.Moved += (_, _) => Follow();
        menu.ShapeChanged += (_, _) => Follow();
        Follow();
    }

    public event EventHandler<IReadOnlyList<MenuNode>>? Chosen;

    public MenuList List { get; }
    public IReadOnlyList<MenuNode> Path => _tree.PathTo(_tree.Selected);

    private void Follow()
    {
        // A gaveta já entra pronta. Só a faixa mostra e esconde os nomes conforme abre.
        var openness = _menu.CurrentShape == MenuShape.Rail ? Math.Clamp(_menu.Openness, 0, 1) : 1;
        List.Openness = openness;
        (_search.Opacity, _searchIcon.Opacity) = (openness, 1 - openness);
        _search.InputTransparent = openness < 0.5;
        _searchIcon.InputTransparent = openness >= 0.5;
    }

    private static readonly IReadOnlyList<MenuNode> Nodes =
    [
        new("inicio", "Início", nameof(FluentIcons.Home24)),
        new("projetos", "Projetos", nameof(FluentIcons.Folder24), Children:
        [
            new("app", "Aplicativo", Count: 3),
            new("site", "Site novo", Count: 2),
            new("loja", "Loja física"),
        ]),
        new("equipe", "Equipe", nameof(FluentIcons.PeopleTeam24), Children: [new("pessoas", "Pessoas"), new("ferias", "Férias", Count: 1)]),
        new("agenda", "Agenda", nameof(FluentIcons.CalendarLtr24)),
        new("ajustes", "Ajustes", nameof(FluentIcons.Settings24), Children: [new("conta", "Conta"), new("avisos", "Avisos"), new("integracoes", "Integrações")]),
    ];
}
// /snippet:sidemenu.project

/// <summary>A tela do app de projetos: onde a pessoa está e o que há ali.</summary>
public class ProjectPane : ContentView
{
    private readonly Label _path = new();
    private readonly Label _title = new();
    private readonly VerticalStackLayout _cards = new() { Spacing = 10 };

    public ProjectPane(View? leading, View? trailing = null)
    {
        _path.SetDynamicResource(StyleProperty, "BodySmall");
        _title.SetDynamicResource(StyleProperty, "SectionHeader");
        var top = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], MinimumHeightRequest = 60, Padding = new Thickness(8, 0) };
        if (leading is not null) { leading.HorizontalOptions = LayoutOptions.Start; top.Add(leading, 0, 0); }
        if (trailing is not null) top.Add(trailing, 1, 0);
        var root = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        root.SetThemeColor(BackgroundColorProperty, "Ground");
        root.Add(top, 0, 0);
        root.Add(new VerticalStackLayout { Padding = new Thickness(20, 4, 20, 20), Spacing = 4, Children = { _path, _title, new BoxView { HeightRequest = 12, Color = Colors.Transparent }, _cards } }, 0, 1);
        Content = root;
    }

    public void Show(IReadOnlyList<MenuNode> path)
    {
        if (path.Count == 0) return;
        _path.Text = path.Count > 1 ? string.Join(" › ", path.SkipLast(1).Select(node => node.Title)) : "Você está em";
        _title.Text = path[^1].Title;
        _cards.Clear();
        string[] tasks = path[^1].Id switch
        {
            "app" => ["Revisar a tela de entrada", "Trocar o mapa", "Testar sem rede"],
            "site" => ["Escolher as fotos", "Escrever a página de preços"],
            "ferias" => ["Aprovar o pedido de Rafael"],
            "agenda" => ["Reunião de equipe, quinta às 15h"],
            _ => [],
        };
        foreach (var task in tasks) _cards.Add(Card(task));
        if (tasks.Length > 0) return;
        var empty = new Label { Text = "Nenhuma tarefa aberta aqui." };
        empty.SetDynamicResource(StyleProperty, "BodyMuted");
        _cards.Add(empty);
    }

    private static Border Card(string task)
    {
        var text = new Label { Text = task, LineHeight = 1.2 };
        text.SetDynamicResource(StyleProperty, "Body");
        var card = new Border { Padding = new Thickness(16, 14), Content = text };
        card.SetDynamicResource(StyleProperty, "Card");
        return card;
    }
}
