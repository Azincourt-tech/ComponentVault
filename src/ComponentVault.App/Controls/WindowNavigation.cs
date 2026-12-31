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
    // Só na janela estreita, sem painel: com ele, o logo é do SidePanel, no mesmo lugar.
    private readonly BrandMark _mark = new()
    {
        Behind = "Ground", WidthRequest = BrandMark.Small, HeightRequest = BrandMark.Small,
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
    };
    private readonly Grid _overPanel;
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

        // Barra transparente por cima da página: o fundo animado e o painel vão até o topo da janela. O voltar fica logo
        // depois da beira do painel, e anda junto quando ele abre.
        _overPanel = new Grid { WidthRequest = SidePanel.NarrowWidth, InputTransparent = true, Children = { _mark } };
        _backArea = new Grid { Margin = new Thickness(6, 0, 0, 0), VerticalOptions = LayoutOptions.Center, Children = { _back, _backIcon } };
        var leading = new HorizontalStackLayout { Children = { _overPanel, _backArea } };
        var bar = new TitleBar { HeightRequest = TitleBarOverlay.Height, BackgroundColor = Colors.Transparent, LeadingContent = leading };
        // Só o voltar recebe o clique: no resto da barra, também por cima do painel aberto, o mouse arrasta a janela.
        bar.PassthroughElements.Clear();
        bar.PassthroughElements.Add(_backArea);
        window.TitleBar = bar;
        TitleBarOverlay.Attach(window);
        shell.PanelSlid += (_, _) => _overPanel.WidthRequest = SidePanel.WidthAt(shell.PanelOpen);

        shell.PlaceChanged += (_, _) => Refresh();
        window.ModalPushed += (_, _) => Refresh();
        window.ModalPopped += (_, _) => Refresh();
        shell.Loaded += OnLoaded;
        panel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SidePanelViewModel.IsWide)) Fit(slides: _isRestored);
        };
        window.SizeChanged += (_, _) => Fit(slides: false);
        Refresh();
    }

    /// <summary>Uma página por cima de tudo (um leitor, um vídeo) tem o próprio voltar e os próprios atalhos.</summary>
    private bool IsCovered => _window.Navigation.ModalStack.Count > 0 || _shell.IsPresenting;

    private bool _isRestored; // a escolha guardada já foi lida: daqui em diante, quem muda a largura é a pessoa

    // A janela mudou de tamanho, ou a pessoa expandiu o painel: as páginas respondem à largura que sobra. A faixa de largura
    // muda enquanto a página ainda está larga ou só depois que ela alargou, e não no meio do caminho.
    private void Fit(bool slides)
    {
        if (_shell.PanelWidth < SidePanel.WidthFor(_window.Width, _panel.IsWide)) Adaptive.Current.Update(_window.Width, SidePanel.WidthFor(_window.Width, _panel.IsWide));
        _shell.FitPanel(_window.Width, slides, () => Adaptive.Current.Update(_window.Width, _shell.PanelWidth));
        Refresh();
    }

    private void Refresh()
    {
        _mark.IsVisible = _shell.PanelWidth == 0 && !IsCovered;
        // Com largura de celular, o voltar é o da página.
        _backArea.IsVisible = _shell.PanelWidth > 0 && !IsCovered && _shell.CanGoBack;
    }

    private async Task RestorePanelAsync()
    {
        await _panel.InitializeAsync();
        _isRestored = true;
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

        _ = RestorePanelAsync();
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
