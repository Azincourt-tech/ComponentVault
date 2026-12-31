using System.ComponentModel;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

public partial class SidePanel : Grid
{
    public const double WideWidth = 264;
    public const double NarrowWidth = 64;

    public static readonly BindableProperty IsNarrowProperty = BindableProperty.Create(
        nameof(IsNarrow), typeof(bool), typeof(SidePanel), false, propertyChanged: (b, _, _) => ((SidePanel)b).OnNarrowChanged());

    private const double Edge = 10; // o respiro dos lados, no XAML
    private const double ToggleWidth = 44;

    private readonly SidePanelViewModel _viewModel;
    private readonly AppearanceViewModel _appearance;
    // O que o painel aberto tem a mais que o fechado, onde só há ícones e tudo é mais junto.
    private const double AboveSearch = 4; // 16 do logo à busca
    private const double BelowSearch = 6; // 16 da busca à lista
    private const double AroundRule = 4; // 12 de cada lado da linha que separa as seções das categorias
    private const double AfterItems = 8; // do último componente à categoria seguinte (a margem está no XAML)

    // O logo: pequeno sobre a coluna de ícones, na altura da barra de título; aberto, maior e no meio do alto do painel.
    public const double MarkArea = 44;
    private static readonly (Point Center, double Size) s_small = (new(NarrowWidth / 2, TitleBarOverlay.Height / 2), BrandMark.Small);
    private static readonly (Point Center, double Size) s_large = (new(WideWidth / 2, 56), 40);

    private IReadOnlyList<PanelRow>? _moving; // as linhas à vista, enquanto o painel anda

    public SidePanel(SidePanelViewModel viewModel, AppearanceViewModel appearance)
    {
        ShowGroupCommand = new Command<PanelGroup>(ShowGroup);
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _appearance = appearance;
        Search.Completed += (_, _) => _viewModel.OpenFirstResultCommand.Execute(null);

        foreach (var option in appearance.Options)
        {
            Themes.Add(new PanelRow
            {
                Icon = option.Icon.Replace("24", "20", StringComparison.Ordinal),
                Text = option.Label,
                Command = new Command(() =>
                {
                    Themes.IsVisible = false;
                    appearance.SelectCommand.Execute(option);
                }),
            });
        }
        WidthToggle.Text = "Recolher o menu";
        ThemeRow.Command = new Command(OnThemeTapped);
        // O painel e o seletor de aparência vivem o app inteiro. O tema salvo é lido fora da thread da tela.
        appearance.PropertyChanged += OnAppearanceChanged;
        ShowTheme();
    }

    /// <summary>Só os ícones.</summary>
    public bool IsNarrow { get => (bool)GetValue(IsNarrowProperty); set => SetValue(IsNarrowProperty, value); }

    /// <summary>Expandir caberia nesta janela.</summary>
    public bool CanWiden { set => WidthToggle.IsVisible = value; }

    /// <summary>Só com os ícones, a categoria abre a lista dela ao lado.</summary>
    public Command<PanelGroup> ShowGroupCommand { get; }

    /// <summary>
    /// Quanto da janela o painel ocupa. Com largura de celular, nada: quem navega é a barra inferior. Expandido, só se a
    /// página ainda ficar mais larga que um celular.
    /// </summary>
    public static double WidthFor(double window, bool wide) =>
        window < Adaptive.CompactMax ? 0 : wide && FitsWide(window) ? WideWidth : NarrowWidth;

    public static bool FitsWide(double window) => window - WideWidth >= Adaptive.CompactMax;

    /// <summary>A largura do painel quando ele está <paramref name="open"/> aberto, de 0 a 1.</summary>
    public static double WidthAt(double open) => NarrowWidth + (WideWidth - NarrowWidth) * open;

    /// <summary>
    /// Põe o painel num ponto do caminho entre só ícones (0) e expandido (1). O conteúdo já fica no lugar do fim, e é a
    /// beira do painel que o descobre. No caminho, tudo é deslocamento e opacidade: nada aqui se mede de novo.
    /// </summary>
    public void Slide(double open)
    {
        var moves = open is > 0 and < 1;
        if (IsNarrow != (open == 0) || WidthRequest < 0) Space(narrow: open == 0);
        Line.TranslationX = WidthAt(open) - WidthRequest;

        // Os nomes surgem depois que há lugar para eles; ao fechar, somem antes.
        _moving ??= [.. this.GetVisualTreeDescendants().OfType<PanelRow>().Where(r => !r.IsNarrow)];
        var words = Math.Clamp((open - 0.2) / 0.7, 0, 1);
        foreach (var row in _moving) row.Words = words;
        if (!moves) _moving = null;

        // Os ícones não pulam: cada parte sai de onde estava com o painel fechado e desce o que falta. O que vem depois de uma
        // categoria aberta sai colado nela, e cada componente dela aparece quando há lugar para ele.
        var rest = IsNarrow ? 0 : open - 1;
        SearchArea.TranslationY = AboveSearch * rest;
        List.TranslationY = (AboveSearch + BelowSearch + Math.Max(0, SearchWide.Height - SearchNarrow.HeightRequest)) * rest;
        Rule.TranslationY = AroundRule * rest;
        var below = 2 * AroundRule;
        foreach (var group in Groups.Children.OfType<Layout>())
        {
            group.TranslationY = below * rest;
            if (IsNarrow || group.LastOrDefault() is not Layout { Count: > 0 } items) continue;
            var height = items.Count * PanelRow.ChildPitch + AfterItems;
            for (var i = 0; i < items.Count; i++) ((View)items[i]).Opacity = Math.Clamp(height * open / PanelRow.ChildPitch - i - 0.2, 0, words);
            below += height;
        }

        SearchWide.IsVisible = open > 0;
        SearchWide.Opacity = words;
        SearchNarrow.IsVisible = open < 1;
        SearchNarrow.Opacity = 1 - words;
        (SearchNarrow.TranslationX, SearchNarrow.TranslationY) = (3 * open, 3 * open); // a lupa dele vai até onde está a do campo

        Mark.MarkSize = s_small.Size + (s_large.Size - s_small.Size) * open;
        Mark.TranslationX = s_small.Center.X + (s_large.Center.X - s_small.Center.X) * open - MarkArea / 2;
        Mark.TranslationY = s_small.Center.Y + (s_large.Center.Y - s_small.Center.Y) * open - MarkArea / 2 - TitleBarOverlay.Height;

        // O botão vai para o canto, ao lado do logo, e vira o de fechar no meio do caminho, quando está apagado.
        WidthToggle.TranslationX = (WideWidth - 2 * Edge - ToggleWidth) * open;
        WidthToggle.TranslationY = -8 * open;
        WidthToggle.Icon = open < 0.5 ? "Navigation20" : "PanelLeftContract20";
        WidthToggle.Opacity = moves ? Math.Abs(2 * open - 1) : 1;
    }

    // A largura e os vãos de cada jeito, postos de uma vez só, no começo ou no fim do caminho.
    private void Space(bool narrow)
    {
        IsNarrow = narrow;
        WidthRequest = narrow ? NarrowWidth : WideWidth;
        SearchArea.Margin = narrow ? 0 : new Thickness(0, AboveSearch, 0, BelowSearch);
        Rule.Margin = new Thickness(10, 8 + (narrow ? 0 : AroundRule));
    }

    /// <summary>Antes de fechar: sem lugar para os textos, a busca e os temas se recolhem.</summary>
    public void Tidy()
    {
        Themes.IsVisible = false;
        _viewModel.ClearSearchCommand.Execute(null);
    }

#if WINDOWS
    /// <summary>Leva o cursor à busca.</summary>
    public void FocusSearch()
    {
        _asked = true;
        Search.FocusInput();
        _asked = false;
    }

    private bool _asked;

    // Quando a página troca e o que tinha o foco some, o Windows o entrega ao primeiro controle da janela, que é do
    // painel: a busca acendia sozinha a cada componente aberto pela lista. Aqui, o foco só entra pedido: com o mouse, o
    // Tab, o Ctrl F ou ao fechar o menu de uma categoria.
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement native) return;
        native.GettingFocus += (_, args) =>
        {
            // Pedido com o Tab ou as setas tem direção; com o mouse, é do tipo Pointer.
            if (_asked || args.Direction != Microsoft.UI.Xaml.Input.FocusNavigationDirection.None || args.FocusState == Microsoft.UI.Xaml.FocusState.Pointer) return;
            if (args.OldFocusedElement is Microsoft.UI.Xaml.Controls.MenuFlyoutItem or Microsoft.UI.Xaml.Controls.MenuFlyoutPresenter) return;
            args.TryCancel();
        };
    }
#endif

    private void OnNarrowChanged()
    {
        WidthToggle.Text = IsNarrow ? "Expandir o menu" : "Recolher o menu";
        ShowTheme();
    }

    private void ShowGroup(PanelGroup group)
    {
#if WINDOWS
        ShowGroupMenu(group);
#else
        _viewModel.OpenGroupCommand.Execute(group);
#endif
    }

#if WINDOWS
    // O menu do próprio Windows, com as cores do app: já traz as setas, o Esc e a volta do foco à linha.
    private void ShowGroupMenu(PanelGroup group)
    {
        var row = Groups.Children.OfType<Layout>().FirstOrDefault(g => ReferenceEquals(g.BindingContext, group));
        if (row?.Handler is not { PlatformView: Microsoft.UI.Xaml.FrameworkElement anchor, MauiContext: { } context }) return;
        var fonts = context.Services.GetRequiredService<IFontManager>();

        var presenter = new Microsoft.UI.Xaml.Style(typeof(Microsoft.UI.Xaml.Controls.MenuFlyoutPresenter));
        presenter.Setters.Add(new Microsoft.UI.Xaml.Setter(Microsoft.UI.Xaml.Controls.Control.BackgroundProperty, Paint("SurfaceOpaque")));
        presenter.Setters.Add(new Microsoft.UI.Xaml.Setter(Microsoft.UI.Xaml.Controls.Control.BorderBrushProperty, Paint("HairlineStrong")));
        presenter.Setters.Add(new Microsoft.UI.Xaml.Setter(Microsoft.UI.Xaml.Controls.Control.CornerRadiusProperty, new Microsoft.UI.Xaml.CornerRadius(14)));
        presenter.Setters.Add(new Microsoft.UI.Xaml.Setter(Microsoft.UI.Xaml.Controls.Control.PaddingProperty, new Microsoft.UI.Xaml.Thickness(6)));
        presenter.Setters.Add(new Microsoft.UI.Xaml.Setter(Microsoft.UI.Xaml.FrameworkElement.MinWidthProperty, 200d));
        var menu = new Microsoft.UI.Xaml.Controls.MenuFlyout { MenuFlyoutPresenterStyle = presenter };
        foreach (var item in group.Items) menu.Items.Add(Entry(item.Name, item.IsSelected, () => _viewModel.OpenComponentCommand.Execute(item)));
        menu.Items.Add(new Microsoft.UI.Xaml.Controls.MenuFlyoutSeparator { Background = Paint("Hairline") });
        menu.Items.Add(Entry($"{group.Title} no Catálogo", false, () => _viewModel.OpenGroupCommand.Execute(group)));
        menu.ShowAt(anchor, new Microsoft.UI.Xaml.Controls.Primitives.FlyoutShowOptions
        {
            Position = new Windows.Foundation.Point(anchor.ActualWidth + 16, 0), // um respiro depois da beira do painel
            Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.RightEdgeAlignedTop,
        });

        Microsoft.UI.Xaml.Controls.MenuFlyoutItem Entry(string text, bool selected, Action open)
        {
            var entry = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem
            {
                Text = text,
                FontSize = 14,
                FontFamily = fonts.GetFontFamily(Microsoft.Maui.Font.OfSize(selected ? "JakartaSemiBold" : "JakartaMedium", 14)),
                Foreground = Paint(selected ? "Ink" : "InkSecondary"),
                CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8),
            };
            // O estado do mouse e do teclado troca as cores por estas chaves.
            entry.Resources["MenuFlyoutItemBackgroundPointerOver"] = entry.Resources["MenuFlyoutItemBackgroundPressed"] = Paint("SurfaceHover");
            entry.Resources["MenuFlyoutItemForegroundPointerOver"] = entry.Resources["MenuFlyoutItemForegroundPressed"] = Paint("Ink");
            if (selected) entry.Background = Paint("AccentTint");
            entry.Click += (_, _) => open();
            return entry;
        }

        static Microsoft.UI.Xaml.Media.SolidColorBrush Paint(string key) =>
            new(Microsoft.Maui.Platform.ColorExtensions.ToWindowsColor(ThemeColors.Resolve(key, Colors.Gray)));
    }
#endif

    // Com largura, os três temas se abrem acima da linha. Só com ícones, cada clique passa para o próximo.
    private void OnThemeTapped()
    {
        if (!IsNarrow)
        {
            Themes.IsVisible = !Themes.IsVisible;
            return;
        }
        var options = _appearance.Options;
        var current = options.ToList().IndexOf(_appearance.Selected);
        _appearance.SelectCommand.Execute(options[(current + 1) % options.Count]);
    }

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AppearanceViewModel.Selected)) return;
        if (Dispatcher.IsDispatchRequired) Dispatcher.Dispatch(ShowTheme);
        else ShowTheme();
    }

    private void ShowTheme()
    {
        var current = _appearance.Selected;
        ThemeRow.Icon = current.Icon.Replace("24", "20", StringComparison.Ordinal);
        ThemeRow.Text = IsNarrow ? $"Tema {current.Label.ToLowerInvariant()}" : "Tema";
        ThemeRow.Detail = current.Label;
        for (var i = 0; i < _appearance.Options.Count; i++) ((PanelRow)Themes[i]).IsSelected = ReferenceEquals(_appearance.Options[i], current);
    }
}
