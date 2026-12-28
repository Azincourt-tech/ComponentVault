namespace ComponentVault.Lib.Showcase.Audios;

// snippet:control.soundoff
/// <summary>
/// Pausa quando a pessoa sai da tela e, no Android, também quando sai do app. Sem o serviço em primeiro plano do
/// MediaElement não há notificação de mídia: a música seguiria tocando sem nenhum botão à vista para parar. No Windows
/// ela continua com a janela minimizada, como se espera, e as teclas de mídia a controlam.
/// </summary>
public static class SoundOff
{
    public static void WhenAway(View owner, Action pause)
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
