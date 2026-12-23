using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.cameradevice
/// <summary>
/// O que o CameraView do Toolkit não faz: pedir a permissão, dizer os nomes em português e, no Android,
/// focar onde o dedo tocou, clarear ou escurecer e listar os modos do fabricante (noite, retrato, HDR).
/// </summary>
public static class CameraDevice
{
    /// <summary>Pede a câmera e, para vídeo, o microfone. Só pergunta na primeira vez.</summary>
    public static async Task<bool> RequestAsync(bool sound = false)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted || !sound) return status == PermissionStatus.Granted;
        status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.Microphone>();
        return status == PermissionStatus.Granted;
    }

    /// <summary>O Toolkit devolve "Back Camera" e "Front Camera".</summary>
    public static string NameOf(CameraInfo camera) => camera.Position switch
    {
        CameraPosition.Rear => "Câmera traseira",
        CameraPosition.Front => "Câmera frontal",
        _ => camera.Name is "Unknown Position Camera" or "" ? "Outra câmera" : camera.Name,
    };

    /// <summary>Foca e mede a luz num ponto da imagem ao vivo. Falso onde o aparelho ou o sistema não permite.</summary>
    public static async Task<bool> FocusAsync(CameraView view, Point point)
    {
#if ANDROID
        if (view.Handler?.PlatformView is not AndroidX.Camera.View.PreviewView preview || await BoundCameraAsync(view) is not { } camera) return false;
        var density = (float)DeviceDisplay.MainDisplayInfo.Density;
        if (preview.MeteringPointFactory?.CreatePoint((float)point.X * density, (float)point.Y * density) is not { } spot) return false;
        camera.CameraControl?.StartFocusAndMetering(new AndroidX.Camera.Core.FocusMeteringAction.Builder(spot).Build());
        return true;
#else
        await Task.CompletedTask;
        return false;
#endif
    }

    /// <summary>De quanto a quanto dá para clarear ou escurecer. Nulo quando não dá.</summary>
    public static async Task<(int Min, int Max)?> ExposureRangeAsync(CameraView view)
    {
#if ANDROID
        if (await BoundCameraAsync(view) is { CameraInfo.ExposureState: { IsExposureCompensationSupported: true } state } && state.ExposureCompensationRange is { } range)
            return (((Java.Lang.Integer)range.Lower!).IntValue(), ((Java.Lang.Integer)range.Upper!).IntValue());
#else
        await Task.CompletedTask;
#endif
        return null;
    }

    public static async Task SetExposureAsync(CameraView view, int value)
    {
#if ANDROID
        if (await BoundCameraAsync(view) is { } camera) camera.CameraControl?.SetExposureCompensationIndex(value);
#else
        await Task.CompletedTask;
#endif
    }

    /// <summary>Os modos que o fabricante oferece para esta câmera, com o número que o SetExtensionMode pede.</summary>
    public static async Task<IReadOnlyList<(string Name, int Mode)>> ModesAsync(CameraInfo camera)
    {
#if ANDROID
        try
        {
            var context = Android.App.Application.Context;
            if (await ProviderAsync() is not { } provider || SelectorOf(provider, camera) is not { } selector) return [];
            var manager = await FromFuture<AndroidX.Camera.Extensions.ExtensionsManager>(
                AndroidX.Camera.Extensions.ExtensionsManager.GetInstanceAsync(context, Android.Runtime.Extensions.JavaCast<AndroidX.Camera.Core.ICameraProvider>(provider)!));
            (string, int)[] all =
            [
                ("Noite", AndroidX.Camera.Extensions.ExtensionMode.Night),
                ("Retrato", AndroidX.Camera.Extensions.ExtensionMode.Bokeh),
                ("HDR", AndroidX.Camera.Extensions.ExtensionMode.Hdr),
                ("Beleza", AndroidX.Camera.Extensions.ExtensionMode.FaceRetouch),
            ];
            return manager is null ? [] : [.. all.Where(m => manager.IsExtensionAvailable(selector, m.Item2))];
        }
        catch (Java.Lang.Throwable)
        {
            return []; // aparelho sem as extensões da CameraX
        }
#else
        await Task.CompletedTask;
        return [];
#endif
    }

#if ANDROID
    // Pedir a ligação sem nenhum uso novo devolve a câmera que já está aberta, com os controles dela.
    private static async Task<AndroidX.Camera.Core.ICamera?> BoundCameraAsync(CameraView view)
    {
        try
        {
            if (view.SelectedCamera is not { } selected || Platform.CurrentActivity is not AndroidX.Lifecycle.ILifecycleOwner owner) return null;
            return await ProviderAsync() is { } provider && SelectorOf(provider, selected) is { } selector ? provider.BindToLifecycle(owner, selector) : null;
        }
        catch (Java.Lang.Throwable)
        {
            return null; // a câmera fechou no meio do caminho: o toque só não foca
        }
    }

    /// <summary>
    /// Pendura mais um uso (os quadros para ler códigos) na câmera que o CameraView abriu. Falso quando ainda
    /// não deu: a câmera está abrindo ou fechou. <paramref name="wanted"/> é conferido no fim da espera.
    /// </summary>
    internal static async Task<bool> AttachAsync(CameraView view, AndroidX.Camera.Core.UseCase useCase, Func<bool> wanted)
    {
        try
        {
            if (await ProviderAsync() is not { } provider || !wanted()) return false;
            if (provider.IsBound(useCase)) return true;
            if (view.Handler is null || view.SelectedCamera is not { } selected || Platform.CurrentActivity is not AndroidX.Lifecycle.ILifecycleOwner owner) return false;
            if (SelectorOf(provider, selected) is not { } selector) return false;
            provider.BindToLifecycle(owner, selector, useCase);
            return true;
        }
        catch (Java.Lang.Throwable)
        {
            return false; // o Toolkit ainda está trocando de câmera: quem chama tenta de novo
        }
    }

    internal static async Task DetachAsync(AndroidX.Camera.Core.UseCase useCase)
    {
        try { (await ProviderAsync())?.Unbind(useCase); }
        catch (Java.Lang.Throwable) { }
    }
    // O CameraInfo do Toolkit guarda o seletor só para ele: aqui a mesma câmera é achada pelo identificador.
    private static AndroidX.Camera.Core.CameraSelector? SelectorOf(AndroidX.Camera.Lifecycle.ProcessCameraProvider provider, CameraInfo camera) =>
        provider.AvailableCameraInfos?.FirstOrDefault(i => AndroidX.Camera.Camera2.InterOp.Camera2CameraInfo.From(i)?.CameraId == camera.DeviceId)?.CameraSelector;

    private static Task<AndroidX.Camera.Lifecycle.ProcessCameraProvider?> ProviderAsync() =>
        FromFuture<AndroidX.Camera.Lifecycle.ProcessCameraProvider>(
            AndroidX.Camera.Lifecycle.ProcessCameraProvider.GetInstance(Android.App.Application.Context));

    private static Task<T?> FromFuture<T>(Google.Common.Util.Concurrent.IListenableFuture? future) where T : class, Android.Runtime.IJavaObject
    {
        if (future is null) return Task.FromResult<T?>(null);
        var done = new TaskCompletionSource<T?>();
        future.AddListener(new Java.Lang.Runnable(() =>
        {
            try { done.TrySetResult(Android.Runtime.Extensions.JavaCast<T>(future.Get())); }
            catch (Exception error) { done.TrySetException(error); }
        }), AndroidX.Core.Content.ContextCompat.GetMainExecutor(Android.App.Application.Context)!);
        return done.Task;
    }
#endif
}
// /snippet:control.cameradevice
