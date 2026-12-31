using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.rippletile
/// <summary>
/// Bloco de liga e desliga em que a cor nasce no ponto tocado e cobre o bloco. A onda não é enfeite: ela é a
/// própria mudança de estado, e por isso começa ao soltar, quando a ação vale.
/// </summary>
public class RippleTile : ContentView, IDrawable
{
    public static readonly BindableProperty IsOnProperty = BindableProperty.Create(
        nameof(IsOn), typeof(bool), typeof(RippleTile), false, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((RippleTile)b).OnIsOnChanged());

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(RippleTile), string.Empty, propertyChanged: (b, _, _) => ((RippleTile)b).ShowState());

    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(FluentIcons), typeof(RippleTile), FluentIcons.Lightbulb24, propertyChanged: (b, _, icon) => ((RippleTile)b)._icon.Icon = (FluentIcons)icon);

    public static readonly BindableProperty OnTextProperty = BindableProperty.Create(nameof(OnText), typeof(string), typeof(RippleTile), "Ligada");

    public static readonly BindableProperty OffTextProperty = BindableProperty.Create(
        nameof(OffText), typeof(string), typeof(RippleTile), "Desligada", propertyChanged: (b, _, _) => ((RippleTile)b).ShowState());

    private const string WaveAnimation = "Wave";
    private const float Corner = 20;
    private readonly GraphicsView _canvas;
    private readonly MauiIcon _icon = new() { Icon = FluentIcons.Lightbulb24, IconSize = 24, HeightRequest = 26, WidthRequest = 26, HorizontalOptions = LayoutOptions.Start };
    private readonly Label _title = new() { FontFamily = "JakartaSemiBold", FontSize = 16, LineBreakMode = LineBreakMode.TailTruncation };
    private readonly Label _status = new() { FontFamily = "JakartaRegular", FontSize = 13 };
    private PointF _from;
    private double _wave = 1; // 1: a cor do estado atual cobre tudo
    private bool _pressed;

    public event EventHandler<bool>? Toggled;

    public RippleTile()
    {
        _canvas = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent };
        _canvas.StartInteraction += (_, e) => Press(e.Touches);
        _canvas.EndInteraction += (_, e) => Release(e.IsInsideBounds);
        _canvas.CancelInteraction += (_, _) => Release(inside: false);

        MinimumHeightRequest = 112;
        Content = new Grid
        {
            Children =
            {
                _canvas,
                new VerticalStackLayout { Padding = 16, Spacing = 2, InputTransparent = true, Children = { _icon, new BoxView { HeightRequest = 12, Color = Colors.Transparent }, _title, _status } },
            },
        };
        Accessible.SetRole(this, TouchRole.Toggle);
        Accessible.SetActivate(this, Toggle);
        Accessible.Hide(_canvas);
        ShowState();

        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; _canvas.Invalidate(); };
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(WaveAnimation);
            (_wave, _pressed) = (1, false);
        };
    }

    public bool IsOn { get => (bool)GetValue(IsOnProperty); set => SetValue(IsOnProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public FluentIcons Icon { get => (FluentIcons)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public string OnText { get => (string)GetValue(OnTextProperty); set => SetValue(OnTextProperty, value); }
    public string OffText { get => (string)GetValue(OffTextProperty); set => SetValue(OffTextProperty, value); }

    private void Press(PointF[] touches)
    {
        if (touches.Length > 0) _from = touches[0];
        _pressed = true;
        _canvas.Invalidate();
    }

    private void Release(bool inside)
    {
        if (!_pressed) return;
        _pressed = false;
        if (inside) Toggle();
        else _canvas.Invalidate();
    }

    private void Toggle()
    {
        IsOn = !IsOn;
        Toggled?.Invoke(this, IsOn);
    }

    // Mudou pelo código, sem dedo: a onda sai do centro.
    private void OnIsOnChanged()
    {
        if (_from == default) _from = new PointF((float)Width / 2, (float)Height / 2);
        this.AbortAnimation(WaveAnimation);
        ShowState();
        if (ReducedMotion.IsOn || !IsLoaded)
        {
            _wave = 1;
            _canvas.Invalidate();
            return;
        }
        this.Animate(WaveAnimation, v => { _wave = v; _canvas.Invalidate(); }, 0, 1, length: 420, easing: Easing.CubicOut, finished: (_, _) => _from = default);
    }

    private void ShowState()
    {
        _title.Text = Title;
        _status.Text = IsOn ? OnText : OffText;
        if (IsOn)
        {
            foreach (var label in new[] { _title, _status }) label.TextColor = ThemeColors.Resolve("OnAccent", Colors.White);
            _icon.IconColor = ThemeColors.Resolve("OnAccent", Colors.White);
        }
        else
        {
            _title.SetThemeColor(Label.TextColorProperty, "Ink");
            _status.SetThemeColor(Label.TextColorProperty, "InkSecondary");
            _icon.SetDynamicResource(MauiIcon.IconColorProperty, "InkSecondary");
        }
        SemanticProperties.SetDescription(this, Title);
        Accessible.SetIsOn(this, IsOn);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var on = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        var off = ThemeColors.Resolve("FieldFill", Colors.Gainsboro);
        var (now, before) = IsOn ? (on, off) : (off, on);

        canvas.SaveState();
        var shape = new PathF();
        shape.AppendRoundedRectangle(rect, Corner);
        canvas.ClipPath(shape);
        if (_wave < 1)
        {
            canvas.FillColor = before;
            canvas.FillRectangle(rect);
            canvas.FillColor = now;
            canvas.FillCircle(_from, (float)(TouchMath.Reach(_from.X, _from.Y, rect.Width, rect.Height) * _wave));
        }
        else
        {
            canvas.FillColor = now;
            canvas.FillRectangle(rect);
        }
        if (_pressed)
        {
            canvas.FillColor = (IsOn ? Colors.White : on).WithAlpha(0.18f);
            canvas.FillCircle(_from, 44);
        }
        canvas.RestoreState();
        if (IsOn) return;
        canvas.StrokeColor = ThemeColors.Resolve("Hairline", Colors.Gray);
        canvas.StrokeSize = 1;
        canvas.DrawRoundedRectangle(rect.Inflate(-0.5f, -0.5f), Corner);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ShowState();
        _canvas.Invalidate();
    }
}
// /snippet:control.rippletile
