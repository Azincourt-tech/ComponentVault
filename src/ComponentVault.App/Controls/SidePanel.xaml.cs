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

    private readonly SidePanelViewModel _viewModel;
    private readonly AppearanceViewModel _appearance;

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
        SearchWide.IsVisible = !IsNarrow;
        SearchNarrow.IsVisible = IsNarrow;
        WidthToggle.Text = IsNarrow ? "Expandir o menu" : "Recolher o menu";
        Themes.IsVisible = false;
        if (IsNarrow) _viewModel.ClearSearchCommand.Execute(null);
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
