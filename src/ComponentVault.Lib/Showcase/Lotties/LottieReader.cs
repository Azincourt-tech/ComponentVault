using System.Text;
using SkiaSharp;
using SkiaSharp.Skottie;
using Animation = SkiaSharp.Skottie.Animation;

namespace ComponentVault.Lib.Showcase.Lotties;

// snippet:lottie.reader
/// <summary>
/// Entrega o JSON ao Skottie. Sempre em bytes: no Android, o Animation.Parse e o TryParse, que recebem texto,
/// derrubam o app com uma falha nativa que não dá para capturar (SkiaSharp 3.119.4).
/// </summary>
public static class LottieReader
{
    public static (Animation Animation, AnimationBuilderStats Stats) Read(string json)
    {
        // O construtor aceita a fonte dos textos e as imagens embutidas, e conta quanto custou ler.
        using var builder = Animation.CreateBuilder(AnimationBuilderFlags.PreferEmbeddedFonts);
        builder.SetFontManager(SKFontManager.Default).SetResourceProvider(new SkiaSharp.Resources.DataUriResourceProvider());
        using var data = SKData.CreateCopy(Encoding.UTF8.GetBytes(json));
        var animation = builder.Build(data) ?? throw new InvalidDataException("O Skottie não conseguiu ler esta animação.");
        return (animation, builder.Stats);
    }
}
// /snippet:lottie.reader
