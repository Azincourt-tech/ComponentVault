#if !STORE
using System.Runtime.InteropServices;
using Android.Content;
using ComponentVault.Core.Abstractions;

// Sem ela, o Android nem mostra a tela que pergunta se este app pode instalar outros. Fica aqui, e não no manifesto,
// para o pacote da Play Store sair sem ela.
[assembly: Android.App.UsesPermission(Android.Manifest.Permission.RequestInstallPackages)]

namespace ComponentVault.App.Services;

/// <summary>
/// Entrega o APK ao instalador do Android, que conduz o resto: pede para liberar a origem na primeira vez, confere a
/// assinatura, pergunta se é para atualizar e oferece abrir no fim, quando este app já foi encerrado.
/// </summary>
public sealed class AndroidUpdateInstaller : IUpdateInstaller
{
    public bool IsSupported => true;

    public string? FileName => RuntimeInformation.ProcessArchitecture switch
    {
        Architecture.Arm64 => "ComponentGallery-android-arm64.apk",
        Architecture.X64 => "ComponentGallery-android-x64.apk", // emulador e alguns Chromebooks
        _ => null,
    };

    public string Folder => Path.Combine(FileSystem.Current.CacheDirectory, "atualizacao");

    public string HowTo => "O Android pede a sua confirmação. Favoritos e preferências continuam.";

    public Task<bool> InstallAsync(string path)
    {
        try
        {
            if (Platform.CurrentActivity is not { } activity) return Task.FromResult(false);
            // O provedor de arquivos é o do MAUI Essentials, que já alcança a pasta temporária.
            var address = AndroidX.Core.Content.FileProvider.GetUriForFile(activity, activity.PackageName + ".fileProvider", new Java.IO.File(path));
            var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(address, "application/vnd.android.package-archive");
            // Numa tarefa própria: a tela do sistema continua de pé quando este app é encerrado para a troca.
            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
            activity.StartActivity(intent);
            return Task.FromResult(true);
        }
        catch (Exception error)
        {
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Atualização: {error.Message}");
            return Task.FromResult(false);
        }
    }
}
#endif
