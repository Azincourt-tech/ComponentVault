#if WINDOWS
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.App.Controls;

/// <summary>
/// O que a janela do Windows tem de navegação fora das páginas: o ícone do app e o voltar na barra de título, os atalhos
/// (Ctrl F, Alt ←), o botão de voltar do mouse e o Esc nas telas cheias. O painel lateral é do <see cref="AppShell"/>.
/// </summary>
public sealed class WindowNavigation
{
    private readonly Window _window;
    private readonly AppShell _shell;
    private readonly INavigationService _navigation;
    private readonly SidePanelViewModel _panel;
    private readonly BrandMark _mark = new() { WidthRequest = 26, HeightRequest = 26, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Grid _backArea;
    private readonly Button _back;
    private readonly MauiIcon _backIcon = new()
    {
        Icon = FluentIcons.ChevronLeft20, IconSize = 16, InputTransparent = true,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
    };

    public WindowNavigation(Window window, AppShell shell, INavigationService navigation, SidePanelViewModel panel)
    {
        (_window, _shell, _navigation, _panel) = (window, shell, navigation, panel);

        _back = new Button { WidthRequest = 40, HeightRequest = 32, Padding = 0, BorderWidth = 0, CornerRadius = 8, BackgroundColor = Colors.Transparent };
        _back.Clicked += (_, _) => GoBack();
        SemanticProperties.SetDescription(_back, "Voltar");
        ToolTipProperties.SetText(_back, "Voltar (Alt + ←)");
        AutomationProperties.SetIsInAccessibleTree(_backIcon, false);
        _backIcon.SetThemeColor(MauiIcon.IconColorProperty, "Ink");

        // Barra transparente por cima da página: o fundo animado e o painel vão até o topo da janela. O ícone fica no meio
        // da coluna de ícones do painel; o voltar, logo depois dela, no mesmo lugar com o painel aberto ou fechado.
        _backArea = new Grid { Margin = new Thickness(6, 0, 0, 0), VerticalOptions = LayoutOptions.Center, Children = { _back, _backIcon } };
        window.TitleBar = new TitleBar
        {
            HeightRequest = TitleBarOverlay.Height,
            BackgroundColor = Colors.Transparent,
            LeadingContent = new HorizontalStackLayout { Children = { new Grid { WidthRequest = SidePanel.NarrowWidth, Children = { _mark } }, _backArea } },
        };
        TitleBarOverlay.Attach(window);

        shell.PlaceChanged += (_, _) => Refresh();
        window.ModalPushed += (_, _) => Refresh();
        window.ModalPopped += (_, _) => Refresh();
        shell.Loaded += OnLoaded;
        panel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SidePanelViewModel.IsWide)) Fit();
        };
        window.SizeChanged += (_, _) => Fit();
        Refresh();
    }

    /// <summary>Uma página por cima de tudo (um leitor, um vídeo) tem o próprio voltar e os próprios atalhos.</summary>
    private bool IsCovered => _window.Navigation.ModalStack.Count > 0 || _shell.IsPresenting;

    // A janela mudou de tamanho, ou a pessoa expandiu o painel: as páginas respondem à largura que sobra.
    private void Fit()
    {
        _shell.FitPanel(_window.Width);
        Adaptive.Current.Update(_window.Width, _shell.PanelWidth);
        Refresh();
    }

    private void Refresh()
    {
        _mark.IsVisible = !IsCovered;
        _mark.Behind = _shell.PanelWidth > 0 ? "PanelFill" : "Ground";
        // Com largura de celular, o voltar é o da página.
        _backArea.IsVisible = _shell.PanelWidth > 0 && !IsCovered && _shell.CanGoBack;
    }

    private void GoBack()
    {
        if (!IsCovered && _shell.CanGoBack) _ = _navigation.GoBackAsync();
    }

    /// <summary>
    /// O Esc numa página por cima de tudo é o voltar do Android: cada uma já sabe fechar primeiro o que tem aberto (o menu, a
    /// busca, a foto em revisão) e só depois ela mesma.
    /// </summary>
    private static void Leave(Page page)
    {
        // O FlyoutPage fecharia a página com o menu dele ainda aberto. Lado a lado, o menu não se fecha.
        if (page is FlyoutPage { IsPresented: true } menu && !((IFlyoutPageController)menu).ShouldShowSplitMode) menu.IsPresented = false;
        else page.SendBackButtonPressed();
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        _shell.Loaded -= OnLoaded;
        if (_window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window { Content: { } root }) return;

        _ = _panel.InitializeAsync();
        root.KeyboardAcceleratorPlacementMode = Microsoft.UI.Xaml.Input.KeyboardAcceleratorPlacementMode.Hidden;
        Shortcut(Windows.System.VirtualKey.F, Windows.System.VirtualKeyModifiers.Control, _shell.FocusSearch);
        Shortcut(Windows.System.VirtualKey.Left, Windows.System.VirtualKeyModifiers.Menu, GoBack);

        // Mesmo sobre um controle que já tratou o clique: o botão de voltar do mouse vale na janela inteira.
        root.AddHandler(Microsoft.UI.Xaml.UIElement.PointerPressedEvent, new Microsoft.UI.Xaml.Input.PointerEventHandler((_, args) =>
        {
            if (args.GetCurrentPoint(root).Properties.IsXButton1Pressed) GoBack();
        }), handledEventsToo: true);

        // No KeyDown, e não como atalho: quem já usa o Esc (um menu, um diálogo) trata a tecla antes. Segurar vale uma vez só,
        // senão o mesmo toque fecharia o menu e a tela.
        root.KeyDown += (_, args) =>
        {
            if (args.Key != Windows.System.VirtualKey.Escape || args.KeyStatus.WasKeyDown || _window.Navigation.ModalStack.LastOrDefault() is not { } page) return;
            args.Handled = true;
            Leave(page);
        };

        void Shortcut(Windows.System.VirtualKey key, Windows.System.VirtualKeyModifiers with, Action action)
        {
            var accelerator = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = key, Modifiers = with };
            accelerator.Invoked += (_, args) =>
            {
                if (IsCovered) return;
                args.Handled = true;
                action();
            };
            root.KeyboardAccelerators.Add(accelerator);
        }
    }
}
#endif
