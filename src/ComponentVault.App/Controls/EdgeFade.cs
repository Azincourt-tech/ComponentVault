namespace ComponentVault.App.Controls;

/// <summary>
/// Esmaece o conteúdo nas pontas, no espaço das setas da <see cref="OverflowScroller"/> e da <see cref="OverflowPanel"/>. Só pinta: o tamanho da faixa e
/// a posição da rolagem não mudam, porque mexer neles com o dedo na tela faz o toque tremer.
/// </summary>
public sealed class EdgeFade : ContentView
{
    /// <summary>Largura que some por inteiro: a da seta.</summary>
    public const double Hidden = 40;

    /// <summary>Largura em que o conteúdo volta aos poucos. No Windows o corte é reto.</summary>
    public const double Soft = 22;

    /// <summary>Quanto da ponta esquerda está esmaecido, de 0 (nada) a 1.</summary>
    public double Left
    {
        get;
        set { field = value; Update(); }
    }

    public double Right
    {
        get;
        set { field = value; Update(); }
    }

    /// <summary>Embaixo, na <see cref="OverflowPanel"/>: a altura que some por inteiro, até o meio da seta. Em cima não há seta.</summary>
    public const double HiddenBelow = 26;

    /// <summary>Altura em que o conteúdo volta aos poucos.</summary>
    public const double SoftTall = 44;

    /// <summary>Quanto da borda de cima está esmaecido, de 0 a 1. Só no Android: no Windows, a borda da moldura já corta.</summary>
    public double Top
    {
        get;
        set { field = value; Update(); }
    }

    public double Bottom
    {
        get;
        set { field = value; Update(); }
    }

    private void Update()
    {
#if ANDROID
        (Handler?.PlatformView as Android.Views.View)?.Invalidate();
#elif WINDOWS
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement native) return;
        var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(native);
        visual.Clip = Left + Right > 0 ? visual.Compositor.CreateInsetClip((float)(Left * Hidden), 0, (float)(Right * Hidden), 0) : null;
#endif
    }
}
