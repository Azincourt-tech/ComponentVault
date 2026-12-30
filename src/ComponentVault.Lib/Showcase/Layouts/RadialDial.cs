using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Layouts;

public sealed record DialItem(string Name, FluentIcons Icon);

// snippet:control.radialdial
/// <summary>
/// Roda de escolha feita com o <see cref="RadialLayout"/>: girar com o dedo ou tocar num item o leva para o alto,
/// e o nome dele aparece no centro. Ao soltar, a roda encaixa no item mais próximo.
/// </summary>
public class RadialDial : ContentView
{
    private const string TurnAnimation = "DialTurn";
    private const double ItemSize = 56;
    private const double Largest = 280;
    private readonly RadialLayout _ring = new() { Side = Largest };
    private readonly Grid _stage;
    private readonly Label _name = new() { FontFamily = "JakartaBold", FontSize = 20, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
    private IReadOnlyList<DialItem> _items = [];
    private PointF _last;
    private double _travel;
    private int _selected = -1;

    public event EventHandler<DialItem>? Chosen;

    public RadialDial()
    {
        var touch = new GraphicsView { BackgroundColor = Colors.Transparent };
        touch.StartInteraction += (_, e) => { if (e.Touches.Length > 0) (_last, _travel) = (e.Touches[0], 0); this.AbortAnimation(TurnAnimation); };
        touch.DragInteraction += (_, e) => { if (e.Touches.Length > 0) Follow(e.Touches[0]); };
        touch.EndInteraction += (_, _) => Settle();
        touch.CancelInteraction += (_, _) => TurnTo(_selected);

        _name.SetThemeColor(Label.TextColorProperty, "Ink");
        var track = new Ellipse { StrokeThickness = 1.5, Margin = ItemSize / 2, InputTransparent = true };
        track.SetThemeBrush(Shape.StrokeProperty, "HairlineStrong");
        Drag.SetAxis(this, DragAxis.Both);
        _stage = new Grid { WidthRequest = Largest, HeightRequest = Largest, HorizontalOptions = LayoutOptions.Center, Children = { track, _ring, _name, touch } };
        Content = _stage;
        SemanticProperties.SetDescription(this, "Roda de ferramentas");
        Accessible.SetRole(this, TouchRole.Slider);
        Accessible.Hide(_stage);
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; Paint(); };
        Unloaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; this.AbortAnimation(TurnAnimation); };
    }

    // Quadrado sempre: numa coluna estreita, a roda inteira encolhe.
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width > 0) _stage.WidthRequest = _stage.HeightRequest = _ring.Side = Math.Min(width, Largest);
    }

    public IReadOnlyList<DialItem> Items
    {
        get => _items;
        set
        {
            _items = value;
            _ring.Children.Clear();
            foreach (var item in value)
                _ring.Children.Add(new Border
                {
                    WidthRequest = ItemSize, HeightRequest = ItemSize, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = ItemSize / 2 },
                    Content = new MauiIcon { Icon = item.Icon, IconSize = 24, HeightRequest = 26, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
                });
            Select(0);
        }
    }

    public DialItem? Selected => _selected >= 0 ? _items[_selected] : null;

    /// <summary>Anda uma casa. É o caminho de quem não arrasta: botões, teclado e leitor de tela.</summary>
    public void Step(int by) => TurnTo((_selected + by + _items.Count) % _items.Count);

    private void Follow(PointF finger)
    {
        var turn = LayoutPlans.TurnBetween(_last.X, _last.Y, finger.X, finger.Y, _ring.Width);
        _travel += finger.Distance(_last);
        _last = finger;
        _ring.Turn += turn;
        Select(LayoutPlans.TopIndex(_ring.Turn, _items.Count));
    }

    private void Settle()
    {
        // Quase não andou: foi um toque, e vale o item mais perto do dedo.
        if (_travel < 10)
        {
            var center = _ring.Width / 2;
            if (_last.Distance(new PointF((float)center, (float)center)) > center - ItemSize * 1.2)
                Select(LayoutPlans.TopIndex(_ring.Turn - LayoutPlans.TurnBetween(center, 0, _last.X, _last.Y, _ring.Width), _items.Count));
        }
        TurnTo(_selected);
    }

    private void TurnTo(int index)
    {
        if (index < 0) return;
        Select(index);
        var (from, to) = (_ring.Turn, LayoutPlans.TurnTo(index, _items.Count, _ring.Turn));
        this.AbortAnimation(TurnAnimation);
        if (ReducedMotion.IsOn) _ring.Turn = to;
        else this.Animate(TurnAnimation, v => _ring.Turn = v, from, to, length: 320, easing: Easing.CubicOut);
    }

    private void Select(int index)
    {
        if (index == _selected && _name.Text is not null) return;
        var first = _selected < 0;
        _selected = index;
        if (index < 0) return;
        _name.Text = _items[index].Name;
        // A roda não tem ponta: o ajuste passa do último para o primeiro.
        Accessible.SetRange(this, new AccessibleRange(-1, _items.Count, index, _name.Text, Step));
        Paint();
        if (first) return;
        Haptics.Tick(); // o dedo cobre o item: a vibração conta que trocou
        Chosen?.Invoke(this, _items[index]);
    }

    private void Paint()
    {
        for (var i = 0; i < _ring.Children.Count; i++)
        {
            if (_ring.Children[i] is not Border { Content: MauiIcon icon } border) continue;
            var on = i == _selected;
            border.BackgroundColor = ThemeColors.Resolve(on ? "Accent" : "SurfaceOpaque", Colors.Gray);
            border.Stroke = ThemeColors.Resolve(on ? "Accent" : "HairlineStrong", Colors.Gray);
            icon.IconColor = ThemeColors.Resolve(on ? "OnAccent" : "InkSecondary", Colors.White);
            border.Scale = on ? 1.12 : 1;
        }
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Paint();
}
// /snippet:control.radialdial
