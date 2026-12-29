using CommunityToolkit.Maui.Storage;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.camerashot
/// <summary>Uma foto ou um vídeo que a câmera entregou, já gravado na pasta temporária do app.</summary>
public sealed record CameraShot(string Path, bool IsVideo, int Width = 0, int Height = 0, TimeSpan Duration = default)
{
    public long Bytes => File.Exists(Path) ? new FileInfo(Path).Length : 0;

    /// <summary>"1080 × 1440 · 412 KB" para foto; "0:12 · 8,4 MB" para vídeo.</summary>
    public string Details => IsVideo
        ? $"{Duration:m\\:ss} · {Size(Bytes)}"
        : $"{Width} × {Height} · {Size(Bytes)}";

    public static string Size(double bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{bytes / 1024 / 1024:0.0} MB",
        >= 1024 => $"{bytes / 1024:0} KB",
        _ => $"{bytes:0} B",
    };

    /// <summary>Um arquivo novo para a câmera escrever, numa pasta que o sistema pode limpar.</summary>
    public static string NewPath(string prefix, string extension)
    {
        var folder = System.IO.Path.Combine(FileSystem.CacheDirectory, "camera");
        Directory.CreateDirectory(folder);
        return System.IO.Path.Combine(folder, $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss_fff}{extension}");
    }

    /// <summary>
    /// Copia para a galeria do aparelho. Do Android 10 em diante não precisa de permissão; antes disso e no
    /// Windows, abre o "salvar como". Falso quando a pessoa desistiu.
    /// </summary>
    public async Task<bool> SaveToGalleryAsync()
    {
#if ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(29)) return await Task.Run(InsertInGallery);
#endif
        await using var file = File.OpenRead(Path);
        var result = await FileSaver.Default.SaveAsync(System.IO.Path.GetFileName(Path), file, CancellationToken.None);
        return result.IsSuccessful;
    }

#if ANDROID
    [System.Runtime.Versioning.SupportedOSPlatform("android29.0")]
    private bool InsertInGallery()
    {
        var resolver = Android.App.Application.Context.ContentResolver;
        var table = IsVideo
            ? Android.Provider.MediaStore.Video.Media.ExternalContentUri
            : Android.Provider.MediaStore.Images.Media.ExternalContentUri;
        if (resolver is null || table is null) return false;

        using var values = new Android.Content.ContentValues();
        values.Put(Android.Provider.MediaStore.IMediaColumns.DisplayName, System.IO.Path.GetFileName(Path));
        values.Put(Android.Provider.MediaStore.IMediaColumns.MimeType, IsVideo ? "video/mp4" : "image/jpeg");
        values.Put(Android.Provider.MediaStore.IMediaColumns.RelativePath, (IsVideo ? "Movies" : "Pictures") + "/Component Gallery");
        values.Put(Android.Provider.MediaStore.IMediaColumns.IsPending, 1); // só aparece na galeria depois de pronto
        if (resolver.Insert(table, values) is not { } uri) return false;
        using (var target = resolver.OpenOutputStream(uri))
        using (var source = File.OpenRead(Path))
        {
            if (target is null) return false;
            source.CopyTo(target);
        }
        values.Clear();
        values.Put(Android.Provider.MediaStore.IMediaColumns.IsPending, 0);
        resolver.Update(uri, values, null, null);
        return true;
    }
#endif
}
// /snippet:control.camerashot
