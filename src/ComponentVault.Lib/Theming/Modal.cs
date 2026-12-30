namespace ComponentVault.Lib.Theming;

/// <summary>
/// Abre páginas modais (tela cheia do vídeo, visualizador de fotos, folhas) e sabe se há alguma
/// aberta. A página de baixo recebe <c>OnDisappearing</c> antes de a modal entrar na
/// <c>ModalStack</c>, então ela não tem como saber, por conta própria, se está sendo coberta ou se
/// está saindo de vez: consulta <see cref="IsOpen"/>.
/// </summary>
public static class Modal
{
    private static int _open;

    /// <summary>Há uma modal aberta, ou abrindo, por cima do app.</summary>
    public static bool IsOpen => _open > 0;

    public static async Task PushAsync(INavigation navigation, Page page, bool animated = false)
    {
        _open++;
        var giveBack = KeepFocus();
        void OnPopped(object? sender, ModalPoppedEventArgs e)
        {
            if (e.Modal != page) return;
            _open = Math.Max(0, _open - 1);
            if (Application.Current is { } app) app.ModalPopped -= OnPopped;
            page.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), giveBack); // a página de baixo precisa voltar à tela antes
        }
        if (Application.Current is { } current) current.ModalPopped += OnPopped;
        try
        {
            await navigation.PushModalAsync(page, animated);
        }
        catch
        {
            _open = Math.Max(0, _open - 1);
            if (Application.Current is { } app) app.ModalPopped -= OnPopped;
            throw;
        }
    }

    // No Windows, a página de baixo sai da tela e leva o foco: quem abriu pelo teclado recomeçava do alto da janela. No
    // Android, a modal tem janela própria, e o sistema devolve o foco sozinho.
    private static Action KeepFocus()
    {
#if WINDOWS
        if (Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView is Microsoft.UI.Xaml.Window { Content.XamlRoot: { } root }
            && Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root) is Microsoft.UI.Xaml.UIElement { FocusState: Microsoft.UI.Xaml.FocusState.Keyboard or Microsoft.UI.Xaml.FocusState.Programmatic } origin)
        {
            var state = origin.FocusState;
            return () => origin.Focus(state);
        }
#endif
        return static () => { };
    }
}
