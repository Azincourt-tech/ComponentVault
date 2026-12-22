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
        void OnPopped(object? sender, ModalPoppedEventArgs e)
        {
            if (e.Modal != page) return;
            _open = Math.Max(0, _open - 1);
            if (Application.Current is { } app) app.ModalPopped -= OnPopped;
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
}
