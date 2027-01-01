#if ANDROID
using Android.Views.Accessibility;
using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Hosting;

/// <summary>
/// Cada view da Syncfusion pede ao Android para saber quando o leitor de tela liga e só desfaz o pedido ao ser destruída. Como o
/// Android guarda o pedido pelo app inteiro, ela nunca era, e as do SfPopup prendiam a página junto. Aqui o pedido vale só
/// enquanto a view está na tela.
/// </summary>
internal static class SyncfusionRelease
{
    public static void Register() => ViewHandler.ViewMapper.AppendToMapping(nameof(SyncfusionRelease), (handler, _) =>
    {
        if (handler.PlatformView is not Android.Views.View native || native is not AccessibilityManager.IAccessibilityStateChangeListener listener
            || native.Context?.GetSystemService(Android.Content.Context.AccessibilityService) is not AccessibilityManager manager) return;

        // O que nunca aparece (o conteúdo de um popup fechado) também tinha se registrado.
        if (!native.IsAttachedToWindow) manager.RemoveAccessibilityStateChangeListener(listener);
        native.ViewDetachedFromWindow += (_, _) => manager.RemoveAccessibilityStateChangeListener(listener);
        native.ViewAttachedToWindow += (_, _) =>
        {
            manager.AddAccessibilityStateChangeListener(listener);
            if (manager.IsEnabled) listener.OnAccessibilityStateChanged(true); // ligou enquanto ela estava fora
        };
    });
}
#endif
