using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Controls;

/// <summary>
/// Põe a imagem de uma mancha (<see cref="AmbientGrain"/>) no fundo de uma view. Vai direto na view nativa, e cada
/// imagem é feita uma vez e serve a todas as telas: pelo Image do MAUI, ela chegaria depois do primeiro quadro.
/// </summary>
internal static class AmbientLight
{
#if ANDROID
    private static readonly Dictionary<string, Android.Graphics.Bitmap> Made = [];
#elif WINDOWS
    private static readonly Dictionary<string, Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap> Made = [];
#endif

    /// <param name="view">Já na tela: sem a view nativa, não faz nada.</param>
    /// <param name="key">Pincel da paleta (um degradê radial).</param>
    public static void Paint(View view, string key)
    {
        var brush = Application.Current?.Resources.TryGetValue(key, out var value) == true ? value as GradientBrush : null;
        var id = $"{VaultThemeManager.Current} {key}";
#if ANDROID
        if (view.Handler?.PlatformView is not Android.Views.View native) return;
        if (brush is null)
        {
            native.Background = null;
            return;
        }
        if (!Made.TryGetValue(id, out var bitmap))
        {
            bitmap = Android.Graphics.Bitmap.CreateBitmap(AmbientGrain.Side, AmbientGrain.Side, Android.Graphics.Bitmap.Config.Argb8888!)!;
            bitmap.CopyPixelsFromBuffer(Java.Nio.ByteBuffer.Wrap(AmbientGrain.Render(Stops(brush), blueFirst: false))!);
            Made[id] = bitmap;
        }
        var drawable = new Android.Graphics.Drawables.BitmapDrawable(native.Resources, bitmap);
        drawable.SetFilterBitmap(true); // esticada, sem isto apareceriam quadradinhos
        native.Background = drawable;
#elif WINDOWS
        if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.Panel native) return;
        if (brush is null)
        {
            native.Background = null;
            return;
        }
        if (!Made.TryGetValue(id, out var bitmap))
        {
            bitmap = new Microsoft.UI.Xaml.Media.Imaging.WriteableBitmap(AmbientGrain.Side, AmbientGrain.Side);
            using var pixels = System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsStream(bitmap.PixelBuffer);
            pixels.Write(AmbientGrain.Render(Stops(brush), blueFirst: true));
            Made[id] = bitmap;
        }
        native.Background = new Microsoft.UI.Xaml.Media.ImageBrush { ImageSource = bitmap, Stretch = Microsoft.UI.Xaml.Media.Stretch.Fill };
#endif
    }

    private static AmbientGrain.Stop[] Stops(GradientBrush brush) =>
        [.. brush.GradientStops.OrderBy(s => s.Offset).Select(s =>
        {
            s.Color.ToRgba(out var red, out var green, out var blue, out var alpha);
            return new AmbientGrain.Stop(s.Offset, red, green, blue, alpha);
        })];
}
