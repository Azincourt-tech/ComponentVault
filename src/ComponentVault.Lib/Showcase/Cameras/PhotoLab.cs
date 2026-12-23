using ComponentVault.Lib.Hosting;
using SkiaSharp;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.photolab
/// <summary>Um filtro é uma matriz de cor: cada canal novo é uma soma dos antigos. Nulo mantém a foto.</summary>
public sealed record PhotoFilter(string Name, float[]? Matrix)
{
    public static readonly PhotoFilter None = new("Original", null);

    public static readonly PhotoFilter[] All =
    [
        None,
        new("P&B", [.21f, .72f, .07f, 0, 0, .21f, .72f, .07f, 0, 0, .21f, .72f, .07f, 0, 0, 0, 0, 0, 1, 0]),
        new("Sépia", [.31f, .62f, .15f, 0, 0, .27f, .53f, .13f, 0, 0, .21f, .42f, .11f, 0, 0, 0, 0, 0, 1, 0]),
        new("Quente", [1.10f, 0, 0, 0, .03f, 0, 1.02f, 0, 0, .01f, 0, 0, .86f, 0, 0, 0, 0, 0, 1, 0]),
        new("Frio", [.90f, 0, 0, 0, 0, 0, 1, 0, 0, .01f, 0, 0, 1.12f, 0, .03f, 0, 0, 0, 1, 0]),
        new("Vivo", [1.35f, -.25f, -.05f, 0, 0, -.12f, 1.22f, -.05f, 0, 0, -.12f, -.25f, 1.42f, 0, 0, 0, 0, 0, 1, 0]),
        // Papel branco e tinta escura: cinza com muito contraste.
        new("Documento", [.40f, 1.37f, .13f, 0, -.36f, .40f, 1.37f, .13f, 0, -.36f, .40f, 1.37f, .13f, 0, -.36f, 0, 0, 0, 1, 0]),
    ];
}

/// <summary>O que fazer com a foto que saiu da câmera: a parte que a pessoa viu, o espelho e a guia.</summary>
public sealed record PhotoRecipe(double ViewWidth, double ViewHeight, PhotoBox? Guide = null, bool Mirror = false);

/// <summary>
/// A "revelação": desvira a foto, corta no que estava na tela, espelha a selfie, aplica filtro e carimbo.
/// Roda fora da tela. Regravar também deixa para trás os dados escondidos da foto, como o local.
/// </summary>
public static class PhotoLab
{
    public static Task<CameraShot> DevelopAsync(Stream photo, PhotoRecipe? recipe) => Task.Run(() =>
    {
        using var data = SKData.Create(photo) ?? throw new InvalidDataException("A câmera não entregou a foto.");
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("A foto veio num formato desconhecido.");
        using var raw = SKBitmap.Decode(codec) ?? throw new InvalidDataException("A foto não pôde ser lida.");
        using var upright = Upright(raw, codec.EncodedOrigin);

        var box = PhotoBox.Whole;
        if (recipe is not null)
        {
            box = PhotoFrames.Visible(upright.Width, upright.Height, recipe.ViewWidth, recipe.ViewHeight);
            if (recipe.Guide is { } guide)
            {
                // Aparelho deitado com a rotação travada: a guia deita junto com a foto.
                if (upright.Width > upright.Height != recipe.ViewWidth > recipe.ViewHeight) guide = new PhotoBox(guide.Y, guide.X, guide.Height, guide.Width);
                box = PhotoFrames.Inside(box, guide);
            }
        }
        var part = SKRectI.Round(new SKRect(
            (float)(box.X * upright.Width), (float)(box.Y * upright.Height),
            (float)((box.X + box.Width) * upright.Width), (float)((box.Y + box.Height) * upright.Height)));

        using var result = new SKBitmap(part.Width, part.Height);
        using (var canvas = new SKCanvas(result))
        {
            if (recipe?.Mirror == true) canvas.Scale(-1, 1, part.Width / 2f, 0);
            canvas.DrawBitmap(upright, part, new SKRect(0, 0, part.Width, part.Height));
        }
        return Save(result);
    });

    /// <summary>Uma cópia com o filtro, o giro (de 90 em 90 graus) e o carimbo. O arquivo de origem fica como está.</summary>
    public static Task<CameraShot> FinishAsync(CameraShot shot, PhotoFilter filter, int quarterTurns, string? stamp) => Task.Run(() =>
    {
        if (filter.Matrix is null && quarterTurns % 4 == 0 && string.IsNullOrEmpty(stamp)) return shot;
        using var source = SKBitmap.Decode(shot.Path);
        var sideways = quarterTurns % 2 != 0;
        using var result = new SKBitmap(sideways ? source.Height : source.Width, sideways ? source.Width : source.Height);
        using (var canvas = new SKCanvas(result))
        {
            canvas.Save();
            canvas.Translate(result.Width / 2f, result.Height / 2f);
            canvas.RotateDegrees(90 * quarterTurns);
            using var paint = Paint(filter);
            canvas.DrawBitmap(source, -source.Width / 2f, -source.Height / 2f, paint);
            canvas.Restore();
            if (!string.IsNullOrEmpty(stamp)) Stamp(canvas, result.Width, result.Height, stamp);
        }
        return Save(result);
    });

    /// <summary>Miniaturas da mesma foto, uma por filtro, para a pessoa escolher vendo o resultado.</summary>
    public static Task<byte[][]> FilterThumbsAsync(string path, int side) => Task.Run(() =>
    {
        using var source = SKBitmap.Decode(path);
        var crop = Math.Min(source.Width, source.Height);
        var from = SKRect.Create((source.Width - crop) / 2f, (source.Height - crop) / 2f, crop, crop);
        using var small = new SKBitmap(side, side);
        using (var canvas = new SKCanvas(small))
        using (var image = SKImage.FromBitmap(source))
            canvas.DrawImage(image, from, SKRect.Create(side, side), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return PhotoFilter.All.Select(filter =>
        {
            using var tinted = new SKBitmap(side, side);
            using (var canvas = new SKCanvas(tinted))
            using (var paint = Paint(filter))
                canvas.DrawBitmap(small, 0, 0, paint);
            using var encoded = tinted.Encode(SKEncodedImageFormat.Jpeg, 85);
            return encoded.ToArray();
        }).ToArray();
    });

    private static SKPaint Paint(PhotoFilter filter) =>
        new() { ColorFilter = filter.Matrix is { } matrix ? SKColorFilter.CreateColorMatrix(matrix) : null };

    // O carimbo de vistoria: âmbar com contorno escuro, para ler sobre qualquer fundo.
    private static void Stamp(SKCanvas canvas, int width, int height, string text)
    {
        var size = Math.Min(width, height) * 0.04f;
        using var font = new SKFont(VaultHostingExtensions.Typeface ?? SKTypeface.Default, size) { Embolden = true };
        using var outline = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = size * 0.22f, StrokeJoin = SKStrokeJoin.Round, Color = SKColor.Parse("#03071E").WithAlpha(200) };
        using var fill = new SKPaint { IsAntialias = true, Color = SKColor.Parse("#FFBA08") };
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var y = height - size * (0.9f + 1.35f * (lines.Length - 1 - i));
            canvas.DrawText(lines[i], width - size, y, SKTextAlign.Right, font, outline);
            canvas.DrawText(lines[i], width - size, y, SKTextAlign.Right, font, fill);
        }
    }

    // A câmera entrega a foto como o sensor a viu, com uma anotação de como virar.
    internal static SKBitmap Upright(SKBitmap source, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft) return source.Copy();
        var sideways = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var result = new SKBitmap(sideways ? source.Height : source.Width, sideways ? source.Width : source.Height);
        using var canvas = new SKCanvas(result);
        canvas.Translate(result.Width / 2f, result.Height / 2f);
        var (degrees, mirrored) = origin switch
        {
            SKEncodedOrigin.TopRight => (0, true),
            SKEncodedOrigin.BottomRight => (180, false),
            SKEncodedOrigin.BottomLeft => (180, true),
            SKEncodedOrigin.LeftTop => (90, true),
            SKEncodedOrigin.RightTop => (90, false),
            SKEncodedOrigin.RightBottom => (270, true),
            _ => (270, false),
        };
        if (mirrored) canvas.Scale(-1, 1);
        canvas.RotateDegrees(degrees);
        canvas.DrawBitmap(source, -source.Width / 2f, -source.Height / 2f);
        return result;
    }

    private static CameraShot Save(SKBitmap photo)
    {
        var path = CameraShot.NewPath("foto", ".jpg");
        using var encoded = photo.Encode(SKEncodedImageFormat.Jpeg, 90);
        using var file = File.Create(path);
        encoded.SaveTo(file);
        return new CameraShot(path, false, photo.Width, photo.Height);
    }
}
// /snippet:control.photolab
