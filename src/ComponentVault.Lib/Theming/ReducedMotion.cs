namespace ComponentVault.Lib.Theming;

/// <summary>
/// Se a pessoa pediu menos movimento no sistema: "Remover animações" nas opções de acessibilidade do
/// Android (escala de animação em 0) ou "Efeitos de animação" desligado no Windows. Com isso ligado,
/// o fundo fica parado e as entradas, a cascata e o voo entre páginas mostram o estado final direto.
/// <para>
/// O MAUI não olha essa opção no Windows. No Android, as animações do MAUI terminam na hora, mas a
/// animação contínua do fundo ficaria se repetindo sem parar.
/// </para>
/// </summary>
public static class ReducedMotion
{
    private static bool? s_isOn;

    /// <summary>Lido uma vez e guardado; <see cref="Refresh"/> lê de novo (ex.: ao voltar ao app).</summary>
    public static bool IsOn => s_isOn ??= Read();

    /// <summary>Lê a opção do sistema de novo. Devolve se ela mudou.</summary>
    public static bool Refresh()
    {
        var before = s_isOn;
        s_isOn = Read();
        return before != s_isOn;
    }

    private static bool Read()
    {
        try
        {
#if ANDROID
            var resolver = Android.App.Application.Context.ContentResolver;
            return Android.Provider.Settings.Global.GetFloat(resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#elif WINDOWS
            return !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled;
#else
            return false;
#endif
        }
        catch
        {
            // Sem acesso à opção, o app segue com movimento, como antes.
            return false;
        }
    }
}
