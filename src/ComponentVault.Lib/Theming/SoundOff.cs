namespace ComponentVault.Lib.Theming;

// snippet:control.soundoff
/// <summary>
/// Pausa o som ou o vídeo quando a pessoa sai da tela e, no Android, também quando sai do app. Sem o serviço em
/// primeiro plano do MediaElement não há notificação de mídia: o som seguiria sem nenhum botão à vista para parar. No
/// Windows ele continua com a janela minimizada, como se espera, e as teclas de mídia o controlam.
/// </summary>
public static class SoundOff
{
    /// <param name="owner">A tela ou a parte dela que toca.</param>
    /// <param name="pause">O que pausar. Chamado também com tudo já parado.</param>
    public static void WhenAway(VisualElement owner, Action pause)
    {
        Window? window = null;
        void OnStopped(object? sender, EventArgs e) => pause();
        owner.Loaded += (_, _) =>
        {
            if (!OperatingSystem.IsAndroid() || window is not null) return;
            window = owner.Window;
            if (window is not null) window.Stopped += OnStopped;
        };
        owner.Unloaded += (_, _) =>
        {
            pause();
            if (window is not null) window.Stopped -= OnStopped;
            window = null;
        };
    }
}
// /snippet:control.soundoff
