using ComponentVault.Lib.Showcase.Cameras;
using SkiaSharp;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codeimage
/// <summary>Lê códigos de uma foto, de um print ou de qualquer imagem. Roda fora da tela.</summary>
public static class CodeImage
{
    /// <summary>Primeiro numa versão reduzida, que resolve quase tudo; se nada aparecer, na imagem maior.</summary>
    public static Task<IReadOnlyList<ScannedCode>> ReadAsync(Stream image, IReadOnlyList<ZXing.BarcodeFormat>? formats = null) => Task.Run(() =>
    {
        using var data = SKData.Create(image) ?? throw new InvalidDataException("O arquivo está vazio.");
        var reader = new CodeReader(formats);
        IReadOnlyList<ScannedCode> found = [];
        foreach (var side in new[] { 1100, 2600 })
        {
            found = reader.Read(Load(data, side), all: true);
            if (found.Count > 0) break;
        }
        return found;
    });

    /// <summary>A imagem em tons de cinza, em pé, com o lado maior até o limite.</summary>
    public static LumaFrame Load(SKData data, int maxSide)
    {
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("Este arquivo não é uma imagem.");
        using var raw = SKBitmap.Decode(codec) ?? throw new InvalidDataException("A imagem não pôde ser lida.");
        using var upright = PhotoLab.Upright(raw, codec.EncodedOrigin);
        var scale = Math.Min(1f, maxSide / (float)Math.Max(upright.Width, upright.Height));
        var info = new SKImageInfo(Math.Max(1, (int)(upright.Width * scale)), Math.Max(1, (int)(upright.Height * scale)), SKColorType.Gray8, SKAlphaType.Opaque);
        using var gray = new SKBitmap(info);
        using (var canvas = new SKCanvas(gray))
        using (var picture = SKImage.FromBitmap(upright))
        {
            canvas.Clear(SKColors.White); // um PNG transparente ficaria preto no preto
            canvas.DrawImage(picture, SKRect.Create(info.Width, info.Height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        var pixels = new byte[info.Width * info.Height];
        var source = gray.GetPixelSpan();
        for (var y = 0; y < info.Height; y++) source.Slice(y * gray.RowBytes, info.Width).CopyTo(pixels.AsSpan(y * info.Width));
        return new(pixels, info.Width, info.Height);
    }
}
// /snippet:control.codeimage
