using System.Collections.ObjectModel;
using System.ComponentModel;
using ComponentVault.App.Controls;
using ComponentVault.Core.Abstractions;
using ComponentVault.Core.Models;
using ComponentVault.Core.ViewModels;
using ComponentVault.Lib.Controls;

namespace ComponentVault.App.Views.Detail;

public partial class ComponentDetailPage : ContentPage, IQueryAttributable
{
    private readonly ComponentDetailViewModel _viewModel;
    private readonly INavigationService _navigation;
    private readonly SlidingIndicator _tabIndicator;
    private readonly SlidingIndicator _tierIndicator;
    private readonly CollapsingHeader _header;

    public ComponentDetailPage(ComponentDetailViewModel viewModel, INavigationService navigation)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        _navigation = navigation;

        // Só animação: o sublinhado e a pílula acompanham o que a ViewModel escolheu.
        _tabIndicator = new SlidingIndicator(TabUnderline, TabRow);
        _tabIndicator.JumpTo(TabFor(viewModel.SelectedTab));

        // Os níveis chegam com a navegação: a pílula encaixa no primeiro layout e desliza depois.
        _tierIndicator = new SlidingIndicator(TierPill, TierRow);
        _tierIndicator.Measured += (_, _) =>
        {
            TierScroller.Reveal(SelectedTierView());
            if (_tierIndicator.Target is not null) return;
            _tierIndicator.JumpTo(SelectedTierView());
            TierScroller.Reveal(SelectedTierView());
        };

        _header = new CollapsingHeader(HeaderStack, Header, NavRows, CompactTitle, HeaderShield, PreviewScroll, CompareScroll, DocsScroll, CodeScroll);
        Dock.FoldWith(this, DockFade, PreviewScroll, CompareScroll, DocsScroll, CodeScroll);
        Preview.NoteChanged += (_, _) => ShowAboutTier();
        viewModel.PropertyChanged += OnViewModelChanged;

        // Ícone e título saem da linha tocada no catálogo (ou nos recentes da Home).
        Loaded += (_, _) =>
        {
            Hero.PlayInto(Header);
            AttachKeyboard();
            SoftKeyboard.VisibilityChanged += OnSoftKeyboardChanged;
            // Aberto direto em apresentação (link com present=true): agora há janela para a tela cheia.
            if (_viewModel.IsPresentationMode) OnPresentationChanged(true);
        };
        Unloaded += (_, _) =>
        {
            DetachKeyboard();
            SoftKeyboard.VisibilityChanged -= OnSoftKeyboardChanged;
        };
        SizeChanged += (_, _) => ApplyHeight();
    }

    // Tela baixa (celular deitado, janela achatada): antes de rolar, o cabeçalho inteiro deixava uns 30px
    // para o componente. Sai o resumo, o espaço encolhe e, se houver largura, níveis e abas dividem
    // a mesma linha. No Apresentar, a dica sai e o palco perde a margem.
    private const double ShortHeight = SoftKeyboard.ShortHeight;

    // Deitado e com o teclado aberto, o cabeçalho e o teclado quase se encontravam, e o campo ficava sem lugar.
    private void OnSoftKeyboardChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(() => _header.IsHidden = SoftKeyboard.CrowdsScreen(this));

    private void ApplyHeight()
    {
        if (Height <= 0) return;
        var isShort = Height < ShortHeight;
        var isCompact = Width < Lib.Theming.Adaptive.CompactMax;
        var sideBySide = isShort && !isCompact;

        HeaderDetails.IsVisible = !isShort && !isCompact;
        HeaderStack.Spacing = isShort ? 8 : isCompact ? 12 : 18;
        HeaderThumb.WidthRequest = HeaderThumb.HeightRequest = isShort ? 36 : isCompact ? 44 : 56;
        HeaderThumb.IconSize = isShort ? 18 : isCompact ? 22 : 26;
        HeaderThumb.VerticalOptions = HeaderDetails.IsVisible ? LayoutOptions.Start : LayoutOptions.Center;
        HeaderTitle.FontSize = isShort ? 19 : 26;
        PresentHint.IsVisible = !isShort;
        PresentStage.Margin = isShort ? new Thickness(0, 8) : new Thickness(0, 24);
        PresentPosition.IsVisible = !isShort; // os pontos do controle, embaixo, já dizem a posição

        // O respiro é por dentro do palco: com 48 em cima e embaixo, o celular deitado mostrava
        // uns 140px do componente. Adiado: posto no meio do layout, o Android só o aplicaria no próximo.
        var padding = isShort ? new Thickness(24, 16) : new Thickness(isCompact ? 24 : 48);
        if (PresentHost.Margin != padding)
        {
            Dispatcher.Dispatch(() =>
            {
                PresentHost.Margin = padding;
                OnPresentSizeChanged(null, EventArgs.Empty);
            });
        }

        if (sideBySide == NavRows.ColumnDefinitions.Count > 1) return;
        NavRows.ColumnDefinitions = sideBySide ? [new(GridLength.Auto), new(GridLength.Star)] : [];
        NavRows.RowDefinitions = sideBySide ? [new(GridLength.Auto)] : [new(GridLength.Auto), new(GridLength.Auto)];
        Grid.SetRow(TierTrack, sideBySide ? 0 : 1);
        Grid.SetColumn(TierTrack, sideBySide ? 1 : 0);
        TierTrack.HorizontalOptions = sideBySide ? LayoutOptions.End : LayoutOptions.Start;
        TabsBar.VerticalOptions = sideBySide ? LayoutOptions.Center : LayoutOptions.Fill;
    }

    // Ao sair, guarda onde o cabeçalho está, para a volta: a página de baixo faz o voo inverso.
    // Saindo no meio da apresentação, a janela não pode ficar presa em tela cheia.
    // Uma página modal por cima (tela cheia do vídeo, visualizador de fotos) também dispara o
    // OnDisappearing: aí a página fica como está, senão o preview era desmontado e perdia o estado.
    protected override void OnDisappearing()
    {
        if (Lib.Theming.Modal.IsOpen)
        {
            base.OnDisappearing();
            return;
        }
        if (_viewModel.IsPresentationMode) _viewModel.ExitPresentationCommand.Execute(null);
        Hero.CaptureReturn(Header);
        AcceptFocus(false);
        base.OnDisappearing();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        AcceptFocus(true);
    }

    // O campo da UraniumUI derruba o app se perde o foco com a página já desmontada: ele sobe até a página
    // para saber o sentido da leitura e não acha mais a view dela. Só tirar o foco não basta: com teclado
    // físico, o Android o passa na hora para outro campo da mesma página.
    private void AcceptFocus(bool accept)
    {
#if ANDROID
        if (Handler?.PlatformView is not Android.Views.ViewGroup page) return;
        if (accept)
        {
            if (_focusability is { } original) page.DescendantFocusability = original;
            _focusability = null;
            return;
        }
        _focusability ??= page.DescendantFocusability;
        page.DescendantFocusability = Android.Views.DescendantFocusability.BlockDescendants;
        page.FindFocus()?.ClearFocus();
#endif
    }

#if ANDROID
    private Android.Views.DescendantFocusability? _focusability;
#endif

    private void OnBackTapped(object? sender, TappedEventArgs e) => _ = _navigation.GoBackAsync();

    /// <summary>Componente à vista, para o painel lateral marcar.</summary>
    public string? ComponentId => _viewModel.Component?.Id;

    /// <summary>Há um componente anterior nesta mesma página.</summary>
    public bool CanGoBack => _viewModel.CanGoBack;

    public void SwitchTo(IReadOnlyDictionary<string, object> parameters)
    {
        _viewModel.SwitchTo(parameters);
        ShowFromTop();
    }

    public bool TryGoBack()
    {
        if (!_viewModel.TryGoBack()) return false;
        ShowFromTop();
        return true;
    }

    // Outro componente na mesma página: começa do alto, e não de onde a pessoa estava no anterior.
    private void ShowFromTop()
    {
        foreach (var scroll in new ScrollView[] { PreviewScroll, CompareScroll, DocsScroll, CodeScroll }) _ = scroll.ScrollToAsync(0, 0, false);
    }

    // Voltar do sistema (Android) durante a apresentação sai dela, e não da página.
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.IsPresentationMode) return base.OnBackButtonPressed();
        _viewModel.ExitPresentationCommand.Execute(null);
        return true;
    }

    private void OnPresentationChanged(bool presenting)
    {
        SetFullScreen(presenting);

        // O botão "Apresentar" some ao entrar e leva o foco junto: sem foco, o teclado não chega.
        if (presenting) Dispatcher.Dispatch(() => ExitPresentationButton.Focus());
    }

    // Setas trocam o nível e Esc sai, só durante a apresentação. Teclas que um controle do
    // preview já tratou (setas numa caixa de texto ou num slider) não chegam aqui. Com uma tela cheia por cima, são dela.
    private bool HandleKey(string key)
    {
        if (!_viewModel.IsPresentationMode || Lib.Theming.Modal.IsOpen) return false;

        switch (key)
        {
            case "Left":
                _viewModel.PreviousVariantCommand.Execute(null);
                return true;
            case "Right":
                _viewModel.NextVariantCommand.Execute(null);
                return true;
            case "Escape":
                _viewModel.ExitPresentationCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }

#if WINDOWS
    private Microsoft.UI.Xaml.UIElement? _keyboardRoot;

    private void AttachKeyboard()
    {
        if (Window?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window native || native.Content is not { } root) return;
        _keyboardRoot = root;
        root.KeyDown += OnNativeKeyDown;
    }

    private void DetachKeyboard()
    {
        if (_keyboardRoot is not null) _keyboardRoot.KeyDown -= OnNativeKeyDown;
        _keyboardRoot = null;
    }

    private void OnNativeKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (HandleKey(e.Key.ToString())) e.Handled = true;
    }

    private void SetFullScreen(bool fullScreen)
    {
        if (Window?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window native) return;
        // Em tela cheia a barra de título e o painel lateral somem: a página deixa de reservar o espaço deles.
        Controls.TitleBarOverlay.SetVisible(!fullScreen);
        if (Shell.Current is AppShell shell) shell.IsPresenting = fullScreen;
        native.AppWindow.SetPresenter(fullScreen
            ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
            : Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped);
    }
#elif ANDROID
    private void AttachKeyboard() { }

    private void DetachKeyboard() { }

    // Tela cheia imersiva: a barra de status e a de gestos somem durante a apresentação e voltam por
    // um instante ao deslizar da borda, como num player de vídeo.
    private static void SetFullScreen(bool fullScreen)
    {
        if (Platform.CurrentActivity?.Window is not { } window) return;
        if (AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView) is not { } controller) return;
        var bars = AndroidX.Core.View.WindowInsetsCompat.Type.SystemBars();
        if (fullScreen)
        {
            controller.SystemBarsBehavior = AndroidX.Core.View.WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
            controller.Hide(bars);
        }
        else
        {
            controller.Show(bars);
        }
    }
#else
    private void AttachKeyboard() { }

    private void DetachKeyboard() { }

    private void SetFullScreen(bool fullScreen) { }
#endif

    // Só repassa: IQueryAttributable é do MAUI e a ViewModel não pode conhecê-lo (RNF 7.1).
    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _viewModel.OnNavigatedTo(new ReadOnlyDictionary<string, object>(query));

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ComponentDetailViewModel.SelectedTab))
        {
            _tabIndicator.SlideTo(TabFor(_viewModel.SelectedTab));
            TabScroller.Reveal(TabFor(_viewModel.SelectedTab));
        }
        else if (e.PropertyName == nameof(ComponentDetailViewModel.SelectedVariant))
        {
            _tierIndicator.SlideTo(SelectedTierView());
            TierScroller.Reveal(SelectedTierView());
            ShowAboutTier();
            _header.Restart();
            // Na apresentação, quem troca o nível é o gesto ou a seta, e nada em foco muda.
            if (_viewModel is { IsPresentationMode: true, SelectedVariant: { } shown }) SemanticScreenReader.Announce($"{shown.Title}, {_viewModel.PositionText}");
        }
        else if (e.PropertyName == nameof(ComponentDetailViewModel.IsPresentationMode))
        {
            OnPresentationChanged(_viewModel.IsPresentationMode);
        }
    }

    private void ShowAboutTier() => AboutTier.Text = Preview.Note ?? _viewModel.SelectedVariant?.Summary;

    // Apresentar numa tela grande: com a moldura no tamanho normal, o componente ocupava um canto da tela, e quem
    // assiste de longe não o lia. Ela é ampliada até encher o palco, sem passar de MaxPresentScale.
    private const double MaxPresentScale = 1.8;
    private const int PresentSettle = 1200; // ms em que o preview ainda está se montando
    private (string? Variant, double Width, double Height) _presentKey;
    private long _presentSince;
    private bool _presentShown;

    // Só ao trocar de nível ou de tela. Um componente que cresce quando se mexe nele (um item que abre) não pode
    // mudar de escala debaixo do dedo: aí a moldura rola por dentro.
    private void ScalePresentation()
    {
        var key = (_viewModel.PresentVariantId, PresentStage.Width, PresentStage.Height);
        if (key != _presentKey) (_presentKey, _presentSince) = (key, Environment.TickCount64);
        else if (Environment.TickCount64 - _presentSince > PresentSettle) return;

        var frame = new Size(PresentFrame.Width, PresentContentHeight + 2);
        if (frame.Width <= 0) return;
        var scale = Math.Clamp(Math.Min(PresentStage.Height / frame.Height, PresentStage.Width * 0.9 / frame.Width), 1, MaxPresentScale);
        if (Math.Abs(PresentFrame.Scale - scale) > 0.01) PresentFrame.Scale = scale;
    }

    // O respiro da moldura é do conteúdo: assim, o que rola vai até a borda dela.
    private double PresentContentHeight => PresentHost.Height + PresentHost.Margin.VerticalThickness;

    // Apresentar: a moldura tem a altura do componente, até o limite do palco.
    private void OnPresentSizeChanged(object? sender, EventArgs e)
    {
        if (PresentStage.Height <= 0 || PresentHost.Height <= 0) return;
        ScalePresentation();
        var available = PresentStage.Height / PresentFrame.Scale - 2;
        var height = Math.Max(0, Math.Min(PresentContentHeight, available));
        if (Math.Abs(PresentScroll.HeightRequest - height) > 1) PresentScroll.HeightRequest = height;
        // Antes da primeira medida, a moldura ocupa o palco inteiro e depois encolhe: ela só aparece já no tamanho certo.
        if (_presentShown) return;
        _presentShown = true;
        Dispatcher.Dispatch(() => _ = PresentFrame.FadeToAsync(1, Lib.Theming.ReducedMotion.IsOn ? 0u : 140u));
    }

    // Apresentar: deslizar sobre o próprio componente troca o nível, como fora dele (só no Android).
    private void OnPresentSwiped(object? sender, SwipeDirection direction)
    {
        var command = direction == SwipeDirection.Left ? _viewModel.NextVariantCommand : _viewModel.PreviousVariantCommand;
        if (!command.CanExecute(null)) return;
        command.Execute(null);
        _ = PresentScroll.ScrollToAsync(0, 0, false);
    }

    private View? SelectedTierView() =>
        TierRow.Children.OfType<View>().FirstOrDefault(v => v.BindingContext is VariantOption { IsSelected: true });

    private Label TabFor(DetailTab tab) => tab switch
    {
        DetailTab.Compare => CompareTab,
        DetailTab.Docs => DocsTab,
        DetailTab.Code => CodeTab,
        _ => PreviewTab,
    };
}
