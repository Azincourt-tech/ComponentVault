#if ANDROID
using Android.Widget;
using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Theming;

/// <summary>
/// Numa faixa que rola para os lados, o item que não coube terminava num corte reto e parecia defeito. O Android sabe esmaecer
/// a ponta que tem mais para mostrar, e só ela, mas vem com isso desligado.
/// </summary>
internal static class StripFade
{
    private const double Length = 28;

    public static void Register() => ScrollViewHandler.Mapper.AppendToMapping(nameof(IScrollView.Orientation), (handler, view) =>
    {
        // Na horizontal, o MAUI põe a rolagem de verdade dentro da view do handler.
        if (view.Orientation != ScrollOrientation.Horizontal || handler.PlatformView?.GetChildAt(0) is not HorizontalScrollView strip) return;
        strip.HorizontalFadingEdgeEnabled = true;
        strip.SetFadingEdgeLength((int)(Length * (strip.Resources?.DisplayMetrics?.Density ?? 1)));
    });
}
#endif
