using System.Windows.Input;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.App.Controls;

/// <summary>
/// Botão de copiar que responde no próprio lugar: vira "Copiado", com o visto que salta, e volta sozinho. O tempo é
/// de quem o usa, por <see cref="IsCopied"/>.
/// <para>
/// São duas faces no mesmo espaço, e a largura é a da maior: trocar o texto do botão empurraria o que está ao lado.
/// Quem recebe toque, foco e leitor de tela é sempre o botão nativo, por baixo.
/// </para>
/// </summary>
public sealed class CopyButton : Grid
{
    public static readonly BindableProperty IsCopiedProperty = BindableProperty.Create(
        nameof(IsCopied), typeof(bool), typeof(CopyButton), false,
        propertyChanged: (b, _, n) => ((CopyButton)b).OnCopiedChanged((bool)n));

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command), typeof(ICommand), typeof(CopyButton),
        propertyChanged: (b, _, n) => ((CopyButton)b)._button.Command = (ICommand?)n);

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter), typeof(object), typeof(CopyButton),
        propertyChanged: (b, _, n) => ((CopyButton)b)._button.CommandParameter = n);

    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description), typeof(string), typeof(CopyButton),
        propertyChanged: (b, _, n) => SemanticProperties.SetDescription(((CopyButton)b)._button, (string?)n));

    private readonly Button _button = new() { Text = "Copiar" };
    private readonly Border _done;
    private readonly MauiIcon _check = new() { Icon = FluentIcons.Checkmark20, IconSize = 16, IconAutoScaling = true, VerticalOptions = LayoutOptions.Center };

    public CopyButton()
    {
        _button.SetDynamicResource(StyleProperty, "SecondaryButtonSmall");

        var text = new Label { Text = "Copiado", FontFamily = "JakartaMedium", FontSize = 14, LineHeight = 1, VerticalOptions = LayoutOptions.Center };
        text.SetThemeColor(Label.TextColorProperty, "SuccessText");
        _check.SetThemeColor(MauiIcon.IconColorProperty, "SuccessText");
        _done = new Border
        {
            Padding = new Thickness(12, 0),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 18 },
            Opacity = 0,
            InputTransparent = true,
            Content = new HorizontalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, Children = { _check, text } },
        };
        _done.SetThemeColor(BackgroundColorProperty, "SuccessTint");
        AutomationProperties.SetIsInAccessibleTree(_done, false);
        AutomationProperties.SetExcludedWithChildren(_done, true);

        Add(_button);
        Add(_done);
    }

    /// <summary>Mostra "Copiado". Ligar de novo com ele à vista repete o salto do visto.</summary>
    public bool IsCopied
    {
        get => (bool)GetValue(IsCopiedProperty);
        set => SetValue(IsCopiedProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>O que o leitor de tela diz no lugar de "Copiar": a página tem vários botões iguais.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    private void OnCopiedChanged(bool copied)
    {
        if (copied) SemanticScreenReader.Announce("Copiado");
        _button.CancelAnimations();
        _done.CancelAnimations();
        _check.CancelAnimations();
        if (ReducedMotion.IsOn || !IsLoaded)
        {
            (_button.Opacity, _done.Opacity) = copied ? (0, 1) : (1, 0);
            _check.Scale = 1;
            return;
        }

        // Entra depressa, junto com o toque; sai devagar, para não chamar atenção de novo.
        var length = copied ? 110u : 240u;
        _ = _button.FadeToAsync(copied ? 0 : 1, length, Easing.CubicOut);
        _ = _done.FadeToAsync(copied ? 1 : 0, length, Easing.CubicOut);
        if (!copied) return;
        _check.Scale = 0.3;
        _ = _check.ScaleToAsync(1, 380, Easing.SpringOut);
    }
}

/// <summary>
/// Clarão que passa uma vez quando a condição liga: mostra a que a ação se referiu (o trecho que foi copiado).
/// Vai num elemento transparente por cima do alvo.
/// </summary>
public static class Flash
{
    public static readonly BindableProperty WhenProperty = BindableProperty.CreateAttached(
        "When", typeof(bool), typeof(Flash), false, propertyChanged: OnWhenChanged);

    public static bool GetWhen(BindableObject view) => (bool)view.GetValue(WhenProperty);

    public static void SetWhen(BindableObject view, bool value) => view.SetValue(WhenProperty, value);

    private static void OnWhenChanged(BindableObject bindable, object oldValue, object newValue)
    {
        // Com menos movimento, basta o botão dizer "Copiado": um clarão é o que se pediu para não ver.
        if (bindable is not VisualElement view || newValue is not true || ReducedMotion.IsOn) return;
        new Animation
        {
            { 0, 0.14, new Animation(v => view.Opacity = v, 0, 1, Easing.CubicOut) },
            { 0.14, 1, new Animation(v => view.Opacity = v, 1, 0, Easing.CubicInOut) },
        }.Commit(view, nameof(Flash), length: 760);
    }
}
