using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Segmented;

// snippet:control.segmented
/// <summary>
/// Controle segmentado: trilha neutra com um indicador que desliza até a opção escolhida
/// (200ms, sem bounce). Segmentos de largura igual e alvo de toque de 36px ou mais.
/// </summary>
public class SegmentedControl : ContentView
{
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items), typeof(IList<string>), typeof(SegmentedControl), null,
        propertyChanged: (b, _, _) => ((SegmentedControl)b).Rebuild());

    public static readonly BindableProperty IconsProperty = BindableProperty.Create(
        nameof(Icons), typeof(IList<string>), typeof(SegmentedControl), null,
        propertyChanged: (b, _, _) => ((SegmentedControl)b).Rebuild());

    public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
        nameof(SelectedIndex), typeof(int), typeof(SegmentedControl), 0, BindingMode.TwoWay,
        propertyChanged: (b, _, _) => ((SegmentedControl)b).OnSelectedIndexChanged());

    private readonly Grid _grid = new() { ColumnSpacing = 0 };
    private readonly List<Label> _labels = [];
    private readonly List<MauiIcon> _icons = [];
    private readonly Border _indicator = new()
    {
        StrokeShape = new RoundRectangle { CornerRadius = 8 },
        StrokeThickness = 1,
    };

    public SegmentedControl()
    {
        _indicator.SetThemeColor(BackgroundColorProperty, "SegmentPill");
        _indicator.SetThemeBrush(Border.StrokeProperty, "Hairline");

        var track = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 0,
            Padding = 3,
            Content = _grid,
        };
        track.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");

        _grid.SizeChanged += (_, _) => MoveIndicator(animated: false);
        Content = track;
        Accessible.SetIsGroup(_grid, true);
    }

    public event EventHandler<int>? SelectionChanged;

    public IList<string>? Items
    {
        get => (IList<string>?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Um ícone por opção, na mesma ordem (nomes do Fluent, como "Grid20"). Sem eles, só o texto.</summary>
    public IList<string>? Icons
    {
        get => (IList<string>?)GetValue(IconsProperty);
        set => SetValue(IconsProperty, value);
    }

    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    private void Rebuild()
    {
        _grid.Children.Clear();
        _grid.ColumnDefinitions.Clear();
        _labels.Clear();
        _icons.Clear();

        var items = Items ?? [];
        // A largura é dividida por igual: a letra grande do sistema cresce até onde a palavra ainda cabe inteira.
        var scale = Math.Min(LargeText.Scale, items.Count switch { < 3 => 2, 3 => 1.4, _ => 1.15 });
        foreach (var _ in items) _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        // O indicador vem primeiro para ficar atrás dos textos.
        _grid.Add(_indicator, 0, 0);

        for (var i = 0; i < items.Count; i++)
        {
            var index = i;
            var label = new Label
            {
                Text = items[i],
                FontFamily = "JakartaMedium",
                FontSize = 14 * scale,
                FontAutoScalingEnabled = false,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                // O texto fica no meio da coluna: com muitas opções, a folga dos lados só o faria quebrar.
                Padding = new Thickness(items.Count > 3 || scale > 1.2 ? 2 : 12, 8),
                MinimumHeightRequest = 36,
            };
            _labels.Add(label);
            var segment = (View)label;
            if (Icons is { } icons && i < icons.Count && Enum.TryParse<FluentIcons>(icons[i], out var glyph))
            {
                label.Padding = new Thickness(0, 8);
                var icon = new MauiIcon { Icon = glyph, IconSize = 18, IconAutoScaling = false, VerticalOptions = LayoutOptions.Center };
                _icons.Add(icon);
                segment = new Grid
                {
                    BackgroundColor = Colors.Transparent, // o toque vale no segmento todo, e não só no texto
                    Children = { new HorizontalStackLayout { Spacing = 7, HorizontalOptions = LayoutOptions.Center, InputTransparent = true, Children = { icon, label } } },
                };
            }
            Accessible.SetRole(segment, TouchRole.Choice);
            segment.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => SelectedIndex = index) });
            _grid.Add(segment, i, 0);
        }

        UpdateLabels();
        MoveIndicator(animated: false);
    }

    private void OnSelectedIndexChanged()
    {
        UpdateLabels();
        MoveIndicator(animated: true);
        SelectionChanged?.Invoke(this, SelectedIndex);
    }

    private void UpdateLabels()
    {
        for (var i = 0; i < _labels.Count; i++)
        {
            var selected = i == SelectedIndex;
            _labels[i].SetThemeColor(Label.TextColorProperty, selected ? "Ink" : "InkSecondary");
            _labels[i].FontFamily = selected ? "JakartaSemiBold" : "JakartaMedium";
            if (i < _icons.Count) _icons[i].SetThemeColor(MauiIcon.IconColorProperty, selected ? "Ink" : "InkSecondary");
            Accessible.SetIsOn((BindableObject)_grid[_grid.Count - _labels.Count + i], selected);
        }
    }

    private void MoveIndicator(bool animated)
    {
        if (_labels.Count == 0 || _grid.Width <= 0) return;

        var x = Math.Clamp(SelectedIndex, 0, _labels.Count - 1) * (_grid.Width / _labels.Count);
        _indicator.CancelAnimations();
        if (animated && Handler is not null)
        {
            _ = _indicator.TranslateToAsync(x, 0, 200, Easing.CubicOut);
        }
        else
        {
            _indicator.TranslationX = x;
        }
    }
}
// /snippet:control.segmented
