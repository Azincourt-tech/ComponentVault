using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.App.Controls;

/// <summary>
/// O <see cref="OverflowScroller"/> na vertical: numa moldura que rola por dentro, o conteúdo que não coube esmaece na borda, e
/// uma seta embaixo diz que há mais e desce quase uma tela. Sem isso, a última linha saía cortada ao meio e parecia defeito.
/// Quando tudo cabe, não mostra nada.
/// </summary>
[ContentProperty(nameof(Scroll))]
public sealed class OverflowPanel : Grid
{
    public static readonly BindableProperty ScrollProperty = BindableProperty.Create(
        nameof(Scroll), typeof(ScrollView), typeof(OverflowPanel), null, propertyChanged: (b, _, n) => ((OverflowPanel)b).SetScroll((ScrollView?)n));

    private readonly EdgeFade _edges = new();
    private readonly Grid _arrow;
    private bool _above;
    private bool _below;

    public OverflowPanel()
    {
        _arrow = Arrow();
        Add(_edges);
        Add(_arrow);
    }

    public ScrollView? Scroll { get => (ScrollView?)GetValue(ScrollProperty); set => SetValue(ScrollProperty, value); }

    private void SetScroll(ScrollView? scroll)
    {
        _edges.Content = scroll;
        if (scroll is null) return;
        scroll.Scrolled += (_, _) => Update();
        // As medidas da rolagem chegam depois das do conteúdo.
        scroll.SizeChanged += (_, _) => Dispatcher.Dispatch(Update);
        if (scroll.Content is { } content) content.SizeChanged += (_, _) => Dispatcher.Dispatch(Update);
    }

    private void Update()
    {
        if (Scroll is not { Height: > 0 } scroll) return;
        var rest = scroll.ContentSize.Height - scroll.Height - scroll.ScrollY;
        Show(ref _above, scroll.ScrollY > 4, "Alto", shown => _edges.Top = shown, _edges.Top);
        Show(ref _below, rest > 4, "Baixo", shown => { _edges.Bottom = shown; _arrow.Opacity = shown; }, _edges.Bottom);
        _arrow.InputTransparent = !_below;
    }

    private void Show(ref bool shown, bool visible, string name, Action<double> paint, double from)
    {
        if (shown == visible) return;
        shown = visible;
        if (ReducedMotion.IsOn) { this.AbortAnimation(name); paint(visible ? 1 : 0); }
        else this.Animate(name, paint, from, visible ? 1 : 0, 16, 160, Easing.CubicOut);
    }

    // Círculo de 32 com área de toque de 44, como nas faixas horizontais.
    private Grid Arrow()
    {
        var glyph = new MauiIcon { Icon = FluentIcons.ChevronDown20, IconSize = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        glyph.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        var circle = new Border { WidthRequest = 32, HeightRequest = 32, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 16 }, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Content = glyph };
        circle.SetThemeColor(BackgroundColorProperty, "Chrome");
        circle.SetThemeBrush(Border.StrokeProperty, "ChromeStroke");

        var arrow = new Grid
        {
            WidthRequest = 44, HeightRequest = 44, Margin = new Thickness(0, 0, 0, 4), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.End,
            BackgroundColor = Colors.Transparent, Opacity = 0, InputTransparent = true, CascadeInputTransparent = true, Children = { circle },
        };
        ToolTipProperties.SetText(arrow, "Mostrar o resto");
        Accessible.Hide(arrow); // o leitor de tela rola sozinho ao passar pelos itens
        Motion.SetPress(arrow, true);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => { if (Scroll is { } scroll) _ = scroll.ScrollToAsync(0, scroll.ScrollY + scroll.Height * 0.7, !ReducedMotion.IsOn); };
        arrow.GestureRecognizers.Add(tap);
        return arrow;
    }
}
