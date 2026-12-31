using System.Windows.Input;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.App.Controls;

/// <summary>
/// Uma linha do painel lateral. O botão fica embaixo de tudo e ocupa a linha inteira: é ele que recebe o mouse, o foco do
/// Tab e o Enter. O ícone e os textos são só desenho, por cima.
/// </summary>
public sealed class PanelRow : Grid
{
    public static readonly BindableProperty IconProperty = Property<string?>(nameof(Icon), null);
    public static readonly BindableProperty TextProperty = Property<string?>(nameof(Text), null);
    public static readonly BindableProperty DetailProperty = Property<string?>(nameof(Detail), null);
    public static readonly BindableProperty IsSelectedProperty = Property(nameof(IsSelected), false);
    public static readonly BindableProperty IsStrongProperty = Property(nameof(IsStrong), false);
    public static readonly BindableProperty IsExpandedProperty = Property<bool?>(nameof(IsExpanded), null);
    public static readonly BindableProperty IsNarrowProperty = Property(nameof(IsNarrow), false);
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(PanelRow));
    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(PanelRow));

    /// <summary>
    /// Quanto cada linha ocupa, com o vão até a vizinha. As que têm ícone ocupam o mesmo com o painel aberto ou fechado: os
    /// ícones não saem do lugar quando ele abre.
    /// </summary>
    public const double Pitch = 40;
    public const double ChildPitch = 36;
    private const double Gap = 4;

    private const double IconColumn = 43; // o texto das linhas sem ícone começa junto do das outras

    private readonly Button _hit = new() { Padding = 0, BorderWidth = 0, CornerRadius = 10 };
    private readonly MauiIcon _icon = new() { Icon = FluentIcons.Cube20, IconSize = 19, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
    private readonly MauiIcon _chevron = new() { Icon = FluentIcons.ChevronRight20, IconSize = 14, VerticalOptions = LayoutOptions.Center };
    private readonly Label _text = new() { VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    private readonly Label _detail = new() { FontFamily = "JakartaRegular", FontSize = 13, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(8, 0, 13, 0) };
    private readonly Grid _face;

    public PanelRow()
    {
        _face = new Grid
        {
            ColumnDefinitions = [new(IconColumn), new(GridLength.Star), new(GridLength.Auto)],
            InputTransparent = true,
        };
        _face.Add(_icon);
        _face.Add(_text, 1);
        _face.Add(_detail, 2);
        _face.Add(_chevron, 2);
        _chevron.Margin = new Thickness(8, 0, 11, 0);
        _icon.HeightRequest = 20;
        foreach (var part in new View[] { _icon, _chevron, _text, _detail }) AutomationProperties.SetIsInAccessibleTree(part, false);
        _detail.SetThemeColor(Label.TextColorProperty, "InkTertiary");
        _chevron.SetThemeColor(MauiIcon.IconColorProperty, "InkTertiary");
        _hit.Clicked += (_, _) =>
        {
            if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        };
        VisualStateManager.SetVisualStateGroups(_hit,
        [
            new VisualStateGroup
            {
                Name = "CommonStates",
                States = { new VisualState { Name = "Normal" }, Hover("PointerOver"), Hover("Pressed") },
            },
        ]);
        Children.Add(_hit);
        Children.Add(_face);
        Refresh();

        static VisualState Hover(string name)
        {
            var state = new VisualState { Name = name };
            state.Setters.Add(new Setter { Property = BackgroundColorProperty, Value = new DynamicResourceExtension { Key = "SurfaceHover" }.ProvideValue(null!) });
            return state;
        }
    }

    /// <summary>Nome do ícone Fluent. Sem ele, a linha é um componente dentro de uma categoria.</summary>
    public string? Icon { get => (string?)GetValue(IconProperty); set => SetValue(IconProperty, value); }

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    /// <summary>Texto curto à direita: uma contagem, o tema em uso.</summary>
    public string? Detail { get => (string?)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }

    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }

    /// <summary>Título de grupo: tinta principal, mesmo sem estar escolhido.</summary>
    public bool IsStrong { get => (bool)GetValue(IsStrongProperty); set => SetValue(IsStrongProperty, value); }

    /// <summary>Nulo quando a linha não abre nada. Aberta, a seta toma o lugar da contagem.</summary>
    public bool? IsExpanded { get => (bool?)GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }

    /// <summary>Painel estreito: só o ícone, com o nome na dica.</summary>
    public bool IsNarrow { get => (bool)GetValue(IsNarrowProperty); set => SetValue(IsNarrowProperty, value); }

    /// <summary>Quanto dos textos já apareceu, de 0 a 1, enquanto o painel abre ou fecha.</summary>
    public double Words { set => _text.Opacity = _detail.Opacity = _chevron.Opacity = value; }

    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }

    private static BindableProperty Property<T>(string name, T initial) => BindableProperty.Create(
        name, typeof(T), typeof(PanelRow), initial, propertyChanged: (b, _, _) => ((PanelRow)b).Refresh());

    private void Refresh()
    {
        if (_face is null) return;
        var isChild = Icon is null;
        // Aberto, as linhas são largas, e sem um vão a de baixo do mouse encostaria na escolhida.
        var gap = IsNarrow ? 0 : Gap;
        HeightRequest = (isChild ? ChildPitch : Pitch) - gap;
        Margin = new Thickness(0, gap / 2);
        if (Enum.TryParse<FluentIcons>(Icon, out var glyph)) _icon.Icon = glyph;
        _icon.IsVisible = !isChild;
        _face.ColumnDefinitions[0].Width = IsNarrow ? GridLength.Star : IconColumn;
        _face.ColumnDefinitions[1].Width = IsNarrow ? 0 : GridLength.Star;

        _text.Text = Text;
        _text.IsVisible = !IsNarrow;
        _text.FontSize = 14;
        _text.FontFamily = IsSelected || IsStrong ? "JakartaSemiBold" : "JakartaMedium";
        var ink = IsSelected || IsStrong ? "Ink" : "InkSecondary";
        _text.SetThemeColor(Label.TextColorProperty, ink);
        _icon.SetThemeColor(MauiIcon.IconColorProperty, ink);

        _detail.Text = Detail;
        _detail.IsVisible = !IsNarrow && IsExpanded != true && !string.IsNullOrEmpty(Detail);
        _chevron.IsVisible = !IsNarrow && IsExpanded == true;
        _chevron.Rotation = 90;

        if (IsSelected) _hit.SetThemeColor(BackgroundColorProperty, "AccentTint");
        else _hit.BackgroundColor = Colors.Transparent;

        ToolTipProperties.SetText(_hit, IsNarrow ? Text ?? string.Empty : null!);
        SemanticProperties.SetDescription(_hit, (IsExpanded, IsSelected) switch
        {
            (true, _) => $"{Text}, aberta",
            (false, _) => $"{Text}, fechada, {Detail}",
            (_, true) => $"{Text}, aberto agora",
            _ => Text ?? string.Empty,
        });
    }
}
