using System.Windows.Input;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.statemessage
/// <summary>
/// A mensagem de um estado: ícone, o que aconteceu, o que fazer e uma saída só. O ícone vermelho fica para
/// o que falhou; vazio não é erro e sai em cor neutra.
/// </summary>
public class StateMessage : ContentView
{
    public static readonly BindableProperty IconProperty = Create(nameof(Icon), typeof(FluentIcons), FluentIcons.Info24);
    public static readonly BindableProperty TitleProperty = Create(nameof(Title), typeof(string), "");
    public static readonly BindableProperty TextProperty = Create(nameof(Text), typeof(string), "");
    public static readonly BindableProperty ActionTextProperty = Create(nameof(ActionText), typeof(string), null);
    public static readonly BindableProperty CommandProperty = Create(nameof(Command), typeof(ICommand), null);
    public static readonly BindableProperty IsProblemProperty = Create(nameof(IsProblem), typeof(bool), false);

    private readonly MauiIcon _icon = new() { Icon = FluentIcons.Info24, IconSize = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Border _badge = new() { WidthRequest = 56, HeightRequest = 56, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 28 }, HorizontalOptions = LayoutOptions.Center };
    private readonly Label _title = new() { HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _text = new() { HorizontalTextAlignment = TextAlignment.Center };
    private readonly Button _action = new() { HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 4, 0, 0) };

    public StateMessage()
    {
        _title.SetDynamicResource(StyleProperty, "CardTitle");
        _text.SetDynamicResource(StyleProperty, "BodySmall");
        _action.SetDynamicResource(StyleProperty, "SecondaryButton");
        _action.Clicked += (_, _) => ActionClicked?.Invoke(this, EventArgs.Empty);
        _badge.Content = _icon;
        VerticalOptions = LayoutOptions.Center;
        Content = new VerticalStackLayout { Spacing = 8, Padding = new Thickness(8, 12), Children = { _badge, _title, _text, _action } };
        Refresh();
    }

    public event EventHandler? ActionClicked;

    public FluentIcons Icon { get => (FluentIcons)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public string? ActionText { get => (string?)GetValue(ActionTextProperty); set => SetValue(ActionTextProperty, value); }

    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    /// <summary>Algo falhou, e a pessoa precisa saber.</summary>
    public bool IsProblem { get => (bool)GetValue(IsProblemProperty); set => SetValue(IsProblemProperty, value); }

    private static BindableProperty Create(string name, Type type, object? initial) =>
        BindableProperty.Create(name, type, typeof(StateMessage), initial, propertyChanged: (view, _, _) => ((StateMessage)view).Refresh());

    private void Refresh()
    {
        _icon.Icon = Icon;
        _icon.SetThemeColor(MauiIcon.IconColorProperty, IsProblem ? "DangerText" : "InkSecondary");
        _badge.SetThemeColor(BackgroundColorProperty, IsProblem ? "DangerTint" : "SurfaceAlt");
        _title.Text = Title;
        _text.Text = Text;
        _text.IsVisible = !string.IsNullOrEmpty(Text);
        _action.Text = ActionText;
        _action.Command = Command;
        _action.IsVisible = !string.IsNullOrEmpty(ActionText);
    }
}
// /snippet:control.statemessage
