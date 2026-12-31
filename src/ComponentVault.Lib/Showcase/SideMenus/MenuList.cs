using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.menulist
/// <summary>
/// A lista do menu: itens, grupos que abrem no lugar, números e a marca que desliza até onde a pessoa está. Na faixa
/// de ícones, <see cref="Openness"/> recolhe nomes e subitens junto com o menu, e a marca sobe para o grupo.
/// </summary>
public class MenuList : ContentView
{
    private const string RevealAnimation = "MenuReveal";
    private const string MarkAnimation = "MenuMark";
    private const double MarkInset = 8;
    private readonly VerticalStackLayout _stack = new() { Spacing = 0 };
    private readonly Border _mark = new()
    {
        StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, Margin = new Thickness(MarkInset, 0),
        HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, InputTransparent = true, IsVisible = false,
    };
    private readonly Dictionary<string, MenuRowView> _rows = [];
    private IReadOnlyList<MenuRow> _shown = [];
    private MenuTree? _tree;
    private double _openness = 1;
    private double _markFrom, _markStep = 1;
    private Action? _finishReveal;

    public MenuList()
    {
        _mark.SetThemeColor(BackgroundColorProperty, "AccentTint");
        Content = new Grid { Children = { _mark, _stack } };
        SizeChanged += (_, _) => PlaceMark();
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>A pessoa escolheu um lugar para ir.</summary>
    public event EventHandler<MenuNode>? Chosen;

    /// <summary>Tocou num grupo com a lista recolhida: é hora de abrir o menu, senão os subitens não têm onde aparecer.</summary>
    public event EventHandler? RoomNeeded;

    public MenuTree? Tree
    {
        get => _tree;
        set { _tree = value; Refresh(); }
    }

    /// <summary>Nomes à vista? De 0 (só os ícones) a 1.</summary>
    public double Openness
    {
        get => _openness;
        set
        {
            value = Math.Clamp(value, 0, 1);
            if (Math.Abs(value - _openness) < 0.001) return;
            _openness = value;
            Arrange();
        }
    }

    public void Select(string id)
    {
        if (_tree is null) return;
        _markFrom = _mark.TranslationY;
        _tree.Select(id);
        Refresh();
        if (ReducedMotion.IsOn || !_mark.IsVisible) { _markStep = 1; Arrange(); return; }
        _mark.AbortAnimation(MarkAnimation);
        new Animation(t => { _markStep = t; PlaceMark(); }).Commit(_mark, MarkAnimation, length: 240, easing: Easing.CubicOut);
    }

    /// <summary>Mostra o que a árvore diz agora. Abrir ou fechar um grupo faz as linhas crescerem; uma busca troca tudo de uma vez.</summary>
    public void Refresh(bool animated = false)
    {
        if (_tree is null) return;
        _finishReveal?.Invoke();
        var before = _shown;
        _shown = _tree.Rows();
        var now = _shown.Select(row => row.Node.Id).ToHashSet();
        var had = before.Select(row => row.Node.Id).ToHashSet();
        var leaving = before.Where(row => !now.Contains(row.Node.Id)).Select(row => _rows[row.Node.Id]).ToList();
        var entering = _shown.Where(row => !had.Contains(row.Node.Id)).ToList();
        foreach (var row in _shown) RowOf(row).Show(row, _tree);

        if (!animated || ReducedMotion.IsOn || (leaving.Count > 0 && entering.Count > 0))
        {
            _stack.Clear();
            foreach (var row in _shown) { _rows[row.Node.Id].Reveal = 1; _stack.Add(_rows[row.Node.Id]); }
            Arrange();
            return;
        }

        for (var i = 0; i < _shown.Count && entering.Count > 0; i++)
        {
            if (had.Contains(_shown[i].Node.Id)) continue;
            _rows[_shown[i].Node.Id].Reveal = 0;
            _stack.Insert(i, _rows[_shown[i].Node.Id]);
        }
        void Step(double t)
        {
            foreach (var row in entering) _rows[row.Node.Id].Reveal = t;
            foreach (var row in leaving) row.Reveal = 1 - t;
            Arrange();
        }
        _finishReveal = () =>
        {
            _finishReveal = null;
            _stack.AbortAnimation(RevealAnimation);
            Step(1);
            foreach (var row in leaving) _stack.Remove(row);
        };
        Step(0);
        _stack.Animate(RevealAnimation, Step, 0, 1, length: 220, easing: Easing.CubicOut, finished: (_, canceled) => { if (!canceled) _finishReveal?.Invoke(); });
    }

    private MenuRowView RowOf(MenuRow row)
    {
        if (_rows.TryGetValue(row.Node.Id, out var view)) return view;
        view = new MenuRowView(row);
        view.Tapped += (_, node) => OnTapped(node);
        return _rows[row.Node.Id] = view;
    }

    private void OnTapped(MenuNode node)
    {
        if (_tree is null) return;
        if (!node.IsGroup)
        {
            Select(node.Id);
            Chosen?.Invoke(this, node);
            return;
        }
        if (_openness < 0.5)
        {
            RoomNeeded?.Invoke(this, EventArgs.Empty);
            if (_shown.First(row => row.Node.Id == node.Id).IsOpen) return; // já aberto: basta o menu abrir
        }
        _tree.Toggle(node.Id);
        Refresh(animated: true);
    }

    private void Arrange()
    {
        foreach (var view in _stack.OfType<MenuRowView>()) view.Settle(_openness);
        PlaceMark();
    }

    // As alturas são conhecidas, então a marca é posta pela conta, sem esperar o layout medir.
    private void PlaceMark()
    {
        if (_tree?.Selected is null) { _mark.IsVisible = false; return; }
        double y = 0, top = 0, height = 0, groupTop = 0, groupHeight = 0;
        var (found, foundGroup) = (false, false);
        var path = _tree.PathTo(_tree.Selected);
        foreach (var view in _stack.OfType<MenuRowView>())
        {
            // O mais fundo do caminho que está à vista leva a marca; o primeiro nível a leva na faixa de ícones.
            if (path.Any(node => node.Id == view.Node.Id) && view.Reveal > 0.5)
            {
                (top, height, found) = (y, view.HeightRequest, true);
                if (view.Depth == 0) (groupTop, groupHeight, foundGroup) = (y, view.HeightRequest, true);
            }
            y += view.HeightRequest;
        }
        _mark.IsVisible = found;
        if (!found) return;
        if (foundGroup)
        {
            top = groupTop + ((top - groupTop) * _openness);
            height = groupHeight + ((height - groupHeight) * _openness);
        }
        // Na faixa, só 72 estão à vista: a marca encolhe junto, para manter os cantos arredondados.
        if (Width > 0) _mark.WidthRequest = Math.Max(0, MenuPlan.RailWidth + ((Width - MenuPlan.RailWidth) * _openness) - (MarkInset * 2));
        _mark.HeightRequest = Math.Max(0, height - 4);
        _mark.TranslationY = _markFrom + ((top + 2 - _markFrom) * _markStep);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Refresh(); // o trecho da busca tem cor fixa
}

/// <summary>Uma linha do <see cref="MenuList"/>.</summary>
internal sealed class MenuRowView : Grid
{
    private readonly MauiIcon _icon = new() { Icon = FluentIcons.Folder24, IconSize = 22, HeightRequest = 24, WidthRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly BoxView _thread = new() { WidthRequest = 1, HorizontalOptions = LayoutOptions.Center };
    private readonly Label _title = new() { VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    private readonly Label _count = new() { FontFamily = "JakartaMedium", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly MauiIcon _chevron = new() { Icon = FluentIcons.ChevronDown20, IconSize = 16, HeightRequest = 18, WidthRequest = 18, VerticalOptions = LayoutOptions.Center };
    private readonly Border _dot = new()
    {
        StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 4 }, WidthRequest = 8, HeightRequest = 8,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, TranslationX = 11, TranslationY = -10, InputTransparent = true, Opacity = 0,
    };
    private readonly double _full;
    private bool _isOpen;

    public MenuRowView(MenuRow row)
    {
        (Node, Depth) = (row.Node, row.Depth);
        _full = (Depth == 0 ? 48 : 42) * Math.Max(1, LargeText.Scale * 0.8);
        IsClippedToBounds = true;
        BackgroundColor = Colors.Transparent; // a linha inteira aceita o toque, e não só o texto
        ColumnDefinitions = [new(MenuPlan.RailWidth), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)];
        Padding = new Thickness(0, 0, 20, 0);
        ColumnSpacing = 0;

        if (Depth == 0) this.Add(_icon, 0, 0);
        else this.Add(_thread, 0, 0);
        _thread.SetThemeColor(BoxView.ColorProperty, "HairlineStrong");
        this.Add(_title, 1, 0);
        this.Add(_count, 2, 0);
        _title.Margin = new Thickness(Math.Max(0, Depth - 1) * 16, 0, 8, 0);
        if (Node.IsGroup) { this.Add(_chevron, 3, 0); _chevron.Margin = new Thickness(8, 0, 0, 0); }
        if (Depth == 0) this.Add(_dot, 0, 0);
        _dot.SetThemeColor(BackgroundColorProperty, "AccentText");
        _count.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        _chevron.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        if (Enum.TryParse<FluentIcons>(Node.Icon, out var icon)) _icon.Icon = icon;

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Tapped?.Invoke(this, Node);
        GestureRecognizers.Add(tap);
        ToolTipProperties.SetText(this, Node.Title); // com o mouse, a faixa de ícones diz o nome
    }

    public event EventHandler<MenuNode>? Tapped;

    public MenuNode Node { get; }
    public int Depth { get; }

    /// <summary>De 0 a 1, quanto o grupo desta linha já abriu.</summary>
    public double Reveal { get; set; } = 1;

    public void Show(MenuRow row, MenuTree tree)
    {
        var here = tree.Selected == Node.Id || tree.HoldsSelected(Node);
        _title.FontFamily = here ? "JakartaSemiBold" : Depth == 0 ? "JakartaMedium" : "JakartaRegular";
        _title.FontSize = Depth == 0 ? 16 : 15;
        _title.SetThemeColor(Label.TextColorProperty, here ? "AccentText" : Depth == 0 ? "Ink" : "InkSecondary");
        _icon.SetThemeColor(MauiIcon.IconColorProperty, here || (Node.IsGroup && tree.PathTo(tree.Selected).Contains(Node)) ? "AccentText" : "InkSecondary");
        if (row.MatchStart >= 0) _title.FormattedText = Highlight(row);
        else { _title.FormattedText = null; _title.Text = Node.Title; }

        // Aberto, o grupo não repete a soma: o número está em cada subitem.
        var count = row.IsOpen ? 0 : Node.Total;
        _count.Text = count > 0 ? count.ToString() : "";
        if (_isOpen != row.IsOpen)
        {
            _isOpen = row.IsOpen;
            if (ReducedMotion.IsOn) _chevron.Rotation = _isOpen ? 180 : 0;
            else _ = _chevron.RotateToAsync(_isOpen ? 180 : 0, 220, Easing.CubicOut);
        }
        SemanticProperties.SetDescription(this, string.Join(", ", new[]
        {
            Node.Title,
            count switch { 0 => null, 1 => "1 novo", _ => $"{count} novos" },
        }.Where(part => part is not null)));
        Accessible.SetRole(this, TouchRole.Button);
        Accessible.SetIsOpen(this, Node.IsGroup ? row.IsOpen : null);
        Accessible.SetState(this, here ? "você está aqui" : null);
    }

    public void Settle(double openness)
    {
        var amount = Depth == 0 ? 1 : Reveal * openness;
        HeightRequest = _full * amount * (Depth == 0 ? Reveal : 1);
        Opacity = Depth == 0 ? Reveal : amount;
        InputTransparent = Opacity < 0.5;
        AutomationProperties.SetExcludedWithChildren(this, Opacity < 0.5); // recolhida, a linha não é lida
        _title.Opacity = _count.Opacity = _chevron.Opacity = openness;
        _dot.Opacity = Node.Total > 0 ? 1 - openness : 0;
    }

    private FormattedString Highlight(MenuRow row)
    {
        var (start, end) = (row.MatchStart, Math.Min(Node.Title.Length, row.MatchStart + row.MatchLength));
        var text = new FormattedString();
        Add(Node.Title[..start], false);
        Add(Node.Title[start..end], true);
        Add(Node.Title[end..], false);
        return text;

        void Add(string part, bool found)
        {
            if (part.Length == 0) return;
            text.Spans.Add(new Span
            {
                Text = part, FontSize = _title.FontSize, FontFamily = found ? "JakartaBold" : _title.FontFamily,
                TextColor = ThemeColors.Resolve(found ? "AccentText" : "Ink", Colors.Black),
            });
        }
    }
}
// /snippet:control.menulist
