using CommunityToolkit.Maui.Storage;
using ComponentVault.Lib.Hosting;
using SkiaSharp;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfexport
/// <summary>Marca d'água de uma página: uma linha grande na diagonal ou o texto repetido em toda a folha.</summary>
public sealed record PdfWatermark(string Text, bool Tiled = false)
{
    /// <summary>Desenha a marca sobre a página pronta, em proporção com ela.</summary>
    public void Draw(SKCanvas canvas, int width, int height, bool dark)
    {
        if (string.IsNullOrWhiteSpace(Text)) return;
        using var paint = new SKPaint { IsAntialias = true, Color = SKColor.Parse(dark ? "#FFBA08" : "#9D0208").WithAlpha((byte)(Tiled ? 46 : 56)) };
        using var font = new SKFont(VaultHostingExtensions.Typeface ?? SKTypeface.Default, 100) { Embolden = !Tiled };
        var measured = Math.Max(font.MeasureText(Text), 1);
        var diagonal = (float)Math.Sqrt(width * (double)width + height * (double)height);

        canvas.Save();
        canvas.Translate(width / 2f, height / 2f);
        if (Tiled)
        {
            canvas.RotateDegrees(-30);
            font.Size = width * 0.032f;
            var step = measured * font.Size / 100 + width * 0.09f;
            var line = width * 0.13f;
            var row = 0;
            for (var y = -diagonal / 2; y < diagonal / 2; y += line, row++)
                for (var x = -diagonal / 2 - row % 2 * step / 2; x < diagonal / 2; x += step)
                    canvas.DrawText(Text, x, y, font, paint);
        }
        else
        {
            // De canto a canto: o texto curto não passa de um sexto da largura, e o longo encolhe até caber.
            canvas.RotateRadians(-MathF.Atan2(height, width));
            font.Size = Math.Min(100 * diagonal * 0.72f / measured, width * 0.16f);
            canvas.DrawText(Text, 0, font.Size * 0.35f, SKTextAlign.Center, font, paint);
        }
        canvas.Restore();
    }
}

/// <summary>
/// Gera uma cópia do PDF com a marca d'água e a salva onde a pessoa escolher. Cada página vira uma imagem
/// já com a marca: ela não sai apagando uma camada, mas o texto da cópia deixa de ser selecionável.
/// </summary>
public static class PdfExport
{
    private const double Dpi = 180; // nítido na impressão sem o arquivo crescer demais

    public static async Task<string> MarkAsync(PdfPages pages, string title, PdfWatermark mark, Action<int>? page = null)
    {
        var name = string.Concat(title.Split(Path.GetInvalidFileNameChars()));
        var path = Path.Combine(FileSystem.CacheDirectory, $"{name} (com marca).pdf");
        await using var file = File.Create(path);
        using var document = SKDocument.CreatePdf(file, new SKDocumentPdfMetadata { Title = title, Creation = DateTime.Now });
        for (var i = 0; i < pages.Count; i++)
        {
            page?.Invoke(i);
            var points = pages.Sizes[i] * PdfPages.PointsPerUnit;
            var bytes = await pages.RenderBytesAsync(i, (int)(points.Width * Dpi / 72), watermark: mark)
                ?? throw new ObjectDisposedException(nameof(PdfPages));
            using var image = SKImage.FromEncodedData(bytes);
            var canvas = document.BeginPage((float)points.Width, (float)points.Height);
            canvas.DrawImage(image, SKRect.Create((float)points.Width, (float)points.Height));
            document.EndPage();
        }
        document.Close();
        return path;
    }

    /// <summary>Abre a janela "salvar como" do sistema. Devolve o caminho escolhido, ou nulo se a pessoa desistiu.</summary>
    public static async Task<string?> DownloadAsync(string path)
    {
        await using var file = File.OpenRead(path);
        var result = await FileSaver.Default.SaveAsync(Path.GetFileName(path), file, CancellationToken.None);
        if (result.IsSuccessful) return result.FilePath;
        // Fechar a janela também chega como falha; só um erro de gravação interessa a quem chamou.
        if (result.Exception is IOException or UnauthorizedAccessException or PermissionException) throw result.Exception;
        return null;
    }
}
// /snippet:control.pdfexport
