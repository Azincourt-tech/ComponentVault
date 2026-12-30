using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Touches;

/// <summary>Uma mensagem da lista, com a marca de escolhida que entra quando a seleção começa.</summary>
public class MailRow : Border
{
    private readonly Border _check;
    private readonly MauiIcon _tick;
    private readonly Label _from;
    private readonly string _description;
    private bool _isSelected;
    private bool _showsCheck;
    private bool _isRead;

    public MailRow(string from, string text)
    {
        _description = $"{from}, {text}";
        _from = new Label { Text = from };
        var subject = new Label { Text = text, LineBreakMode = LineBreakMode.TailTruncation };
        _from.SetDynamicResource(StyleProperty, "CardTitle");
        subject.SetDynamicResource(StyleProperty, "BodySmall");
        _tick = new MauiIcon { Icon = FluentIcons.Checkmark16, IconSize = 14, HeightRequest = 16, IconColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        _check = new Border { WidthRequest = 24, HeightRequest = 24, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = 12 }, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(0, 0, 12, 0), IsVisible = false, Content = _tick };
        var texts = new VerticalStackLayout { Spacing = 1, Children = { _from, subject } };
        Grid.SetColumn(texts, 1);

        StrokeThickness = 0;
        StrokeShape = new RoundRectangle { CornerRadius = 14 };
        Padding = new Thickness(12, 10);
        MinimumHeightRequest = 56;
        Content = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], InputTransparent = true, Children = { _check, texts } };
        Show();
    }

    public bool IsSelected { get => _isSelected; set { _isSelected = value; Show(); } }
    public bool ShowsCheck { get => _showsCheck; set { _showsCheck = value; Show(); } }
    public bool IsRead { get => _isRead; set { _isRead = value; Show(); } }

    private void Show()
    {
        _check.IsVisible = _showsCheck;
        _tick.IsVisible = _isSelected;
        _from.FontFamily = _isRead ? "JakartaRegular" : "JakartaSemiBold";
        // Transparente, e não sem fundo: no Android, elemento sem fundo não recebe o toque fora do texto.
        if (_isSelected) this.SetThemeColor(BackgroundColorProperty, "AccentTint"); else BackgroundColor = Colors.Transparent;
        _check.SetThemeColor(BackgroundColorProperty, _isSelected ? "Accent" : "FieldFill");
        _check.SetThemeBrush(StrokeProperty, _isSelected ? "Accent" : "HairlineStrong");
        SemanticProperties.SetDescription(this, _isRead ? _description : $"{_description}, não lida");
        Accessible.SetRole(this, _showsCheck ? TouchRole.Check : TouchRole.Button);
        Accessible.SetIsOn(this, _showsCheck ? _isSelected : null);
    }
}
