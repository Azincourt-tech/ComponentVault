namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.voiceears
/// <summary>Liga uma escuta a uma tela: pede o microfone, volta para a thread certa e para de ouvir quando a tela sai.</summary>
public static class VoiceEars
{
    public static VoiceEar For(View owner, Func<ISpeechEngine> engine)
    {
        var ear = new VoiceEar(engine, AllowAsync, action => { if (!owner.Dispatcher.Dispatch(action)) action(); });
        Window? window = null;
        void Stop(object? sender, EventArgs e) => ear.Cancel();
        owner.Loaded += (_, _) =>
        {
            // Em segundo plano, ninguém espera que o app continue ouvindo. O Stopped não dispara com o pedido de permissão.
            window = owner.Window;
            if (window is not null) window.Stopped += Stop;
        };
        owner.Unloaded += (_, _) =>
        {
            ear.Cancel();
            if (window is not null) window.Stopped -= Stop;
        };
        return ear;
    }

    public static async Task<bool> AllowAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.Microphone>();
        return status == PermissionStatus.Granted;
    }

    /// <summary>Leva à tela do sistema que resolve o problema.</summary>
    public static async Task OpenSettingsAsync(EarRemedy remedy, EarTrouble trouble)
    {
#if WINDOWS
        var page = remedy == EarRemedy.AppSettings ? "privacy-microphone" : trouble == EarTrouble.LanguageMissing ? "speech" : "privacy-speech";
        await Launcher.Default.OpenAsync($"ms-settings:{page}");
#elif ANDROID
        if (remedy == EarRemedy.AppSettings) AppInfo.Current.ShowSettingsUI();
        else Android.App.Application.Context.StartActivity(new Android.Content.Intent(Android.Provider.Settings.ActionVoiceInputSettings).AddFlags(Android.Content.ActivityFlags.NewTask));
        await Task.CompletedTask;
#else
        await Task.CompletedTask;
#endif
    }
}
// /snippet:control.voiceears
