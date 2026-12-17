using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.App.Controls;

/// <summary>
/// Faixa horizontal que avisa quando há mais itens do que cabem: uma seta aparece na ponta com
/// conteúdo escondido e, ao toque, rola quase uma tela para aquele lado. No Android o conteúdo
/// também esmaece na borda. Quando tudo cabe, não mostra nada.
/// Usada nos níveis do Detalhe e nos filtros do Catálogo.
/// </summary>
[ContentProperty(nameof(Items))]
public sealed class OverflowScroller : Grid
{
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items), typeof(View), typeof(OverflowScroller), null,
        propertyChanged: (b, _, n) => ((OverflowScroller)b).SetItems((View?)n));

    // Folga para o item escolhido não parar embaixo da seta.
    private const double ArrowRoom = 48;

    private readonly ScrollView _scroll = new()
    {
        Orientation = ScrollOrientation.Horizontal,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
    };

    private readonly Grid _back;
    private readonly Grid _forward;
    private VisualElement? _pending;

    public OverflowScroller()
    {
        _back = Arrow(FluentIcons.ChevronLeft20, LayoutOptions.Start, "Mostrar opções anteriores", -1);
        _forward = Arrow(FluentIcons.ChevronRight20, LayoutOptions.End, "Mostrar mais opções", 1);
        Add(_scroll);
        Add(_back);
        Add(_forward);

        _scroll.Scrolled += (_, _) => UpdateArrows();
        _scroll.SizeChanged += (_, _) => Dispatcher.Dispatch(OnLayoutChanged);
#if ANDROID
        _scroll.HandlerChanged += (_, _) =>
        {
            // Com orientação horizontal, quem rola no Android é um HorizontalScrollView interno.
            if (_scroll.Handler?.PlatformView is not Android.Views.ViewGroup native) return;
            native.Post(() => FadeEdges(native));
        };
#endif
    }

    public View? Items
    {
        get => (View?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>
    /// Rola o mínimo para o item ficar inteiro na tela, fora das setas. Pedido antes do layout
    /// (a página acabou de abrir), fica guardado e roda quando as medidas chegam.
    /// </summary>
    public void Reveal(VisualElement? item)
    {
        _pending = item;
        if (item is null || item.Width <= 0 || _scroll.Width <= 0 || _scroll.ContentSize.Width <= 0) return;
        _pending = null;

        var left = 0.0;
        for (Element? current = item; current is VisualElement element && current != _scroll; current = current.Parent) left += element.X;

        var room = Math.Min(ArrowRoom, Math.Max(0, (_scroll.Width - item.Width) / 2));
        var target = _scroll.ScrollX;
        if (left + item.Width + room > target + _scroll.Width) target = left + item.Width + room - _scroll.Width;
        if (left - room < target) target = left - room;
        ScrollTo(target);
    }

    private void OnLayoutChanged()
    {
        UpdateArrows();
        if (_pending is not null) Reveal(_pending);
    }

    private double MaxScroll => Math.Max(0, _scroll.ContentSize.Width - _scroll.Width);

    private void SetItems(View? items)
    {
        _scroll.Content = items;
        if (items is not null) items.SizeChanged += (_, _) => Dispatcher.Dispatch(OnLayoutChanged);
    }

    private void ScrollTo(double x)
    {
        x = Math.Clamp(x, 0, MaxScroll);
        if (Math.Abs(x - _scroll.ScrollX) > 1) _ = _scroll.ScrollToAsync(x, 0, true);
    }

    private void UpdateArrows()
    {
        if (_scroll.Width <= 0) return;
        Show(_back, _scroll.ScrollX > 4);
        Show(_forward, _scroll.ScrollX < MaxScroll - 4);
    }

    private static void Show(Grid arrow, bool visible)
    {
        if (arrow.InputTransparent != visible) return;
        arrow.InputTransparent = !visible;
        _ = arrow.FadeToAsync(visible ? 1 : 0, 160, Easing.CubicOut);
    }

    // Círculo de 32px com área de toque de 44.
    private Grid Arrow(FluentIcons icon, LayoutOptions side, string description, int direction)
    {
        var glyph = new MauiIcon { Icon = icon, IconSize = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        glyph.SetThemeColor(MauiIcon.IconColorProperty, "Ink");

        var circle = new Border
        {
            WidthRequest = 32,
            HeightRequest = 32,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Content = glyph,
        };
        circle.SetThemeColor(BackgroundColorProperty, "Chrome");
        circle.SetThemeBrush(Border.StrokeProperty, "ChromeStroke");

        var arrow = new Grid
        {
            WidthRequest = 44,
            HorizontalOptions = side,
            BackgroundColor = Colors.Transparent,
            Opacity = 0,
            InputTransparent = true,
            Children = { circle },
        };
        arrow.CascadeInputTransparent = true;
        SemanticProperties.SetDescription(arrow, description);
        Motion.SetPress(arrow, true);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => ScrollTo(_scroll.ScrollX + direction * _scroll.Width * 0.7);
        arrow.GestureRecognizers.Add(tap);
        return arrow;
    }

#if ANDROID
    private static void FadeEdges(Android.Views.ViewGroup view)
    {
        if (FindHorizontal(view) is not { } horizontal) return;
        horizontal.HorizontalFadingEdgeEnabled = true;
        horizontal.SetFadingEdgeLength((int)(56 * (view.Resources?.DisplayMetrics?.Density ?? 1)));
    }

    private static Android.Widget.HorizontalScrollView? FindHorizontal(Android.Views.ViewGroup view)
    {
        for (var i = 0; i < view.ChildCount; i++)
        {
            if (view.GetChildAt(i) is Android.Widget.HorizontalScrollView found) return found;
        }
        return null;
    }
#endif
}
