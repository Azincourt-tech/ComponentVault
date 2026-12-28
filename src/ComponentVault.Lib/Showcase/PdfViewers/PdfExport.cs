using System.Globalization;
using System.Text;
using CommunityToolkit.Maui.Storage;
using ComponentVault.Lib.Hosting;
using SkiaSharp;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfexport
/// <summary>Marca d'água de uma página: uma linha grande na diagonal ou o texto repetido em toda a folha.</summary>
/// <param name="AsImage">A cópia vira imagem: a marca não sai mais dela, e o texto deixa de ser texto.</param>
public sealed record PdfWatermark(string Text, bool Tiled = false, bool AsImage = false)
{
    private byte Alpha => (byte)(Tiled ? 46 : 56);

    /// <summary>Desenha a marca sobre a página pronta, em proporção com ela.</summary>
    public void Draw(SKCanvas canvas, int width, int height, bool dark)
    {
        if (string.IsNullOrWhiteSpace(Text)) return;
        using var paint = new SKPaint { IsAntialias = true, Color = SKColor.Parse(dark ? "#FFBA08" : "#9D0208").WithAlpha(Alpha) };
        using var font = Font();
        var plan = PdfMarkPlan.For(width, height, font.MeasureText(Text), Tiled);
        font.Size = (float)plan.Size;
        canvas.Save();
        canvas.Translate(width / 2f, height / 2f);
        canvas.RotateDegrees(-(float)plan.Angle);
        foreach (var spot in plan.Spots) canvas.DrawText(Text, (float)spot.X, (float)spot.Y, font, paint);
        canvas.Restore();
    }

    /// <summary>A mesma marca para gravar no arquivo: o contorno das letras e a cor, sem depender de fonte.</summary>
    internal (MarkOutline Outline, MarkInk Ink) ForFile()
    {
        using var font = Font();
        using var letters = font.GetTextPath(Text, new SKPoint(0, 0));
        var color = SKColor.Parse("#9D0208");
        return (new MarkOutline(Commands(letters), font.MeasureText(Text)), new MarkInk(color.Red / 255d, color.Green / 255d, color.Blue / 255d, Alpha / 255d));
    }

    private SKFont Font() => new(VaultHostingExtensions.Typeface ?? SKTypeface.Default, 100) { Embolden = !Tiled };

    // O PDF só tem curvas de dois controles, e as letras TrueType usam as de um: a conversão é exata.
    private static string Commands(SKPath letters)
    {
        var text = new StringBuilder();
        var points = new SKPoint[4];
        using var steps = letters.CreateRawIterator();
        for (var step = steps.Next(points); step != SKPathVerb.Done; step = steps.Next(points))
        {
            switch (step)
            {
                case SKPathVerb.Move: Add("m", points[0]); break;
                case SKPathVerb.Line: Add("l", points[1]); break;
                case SKPathVerb.Quad: Quad(points[0], points[1], points[2]); break;
                case SKPathVerb.Conic:
                    var parts = SKPath.ConvertConicToQuads(points[0], points[1], points[2], steps.ConicWeight(), 1);
                    for (var i = 0; i + 2 < parts.Length; i += 2) Quad(parts[i], parts[i + 1], parts[i + 2]);
                    break;
                case SKPathVerb.Cubic: Add("c", points[1], points[2], points[3]); break;
                case SKPathVerb.Close: text.Append("h\n"); break;
            }
        }
        return text.ToString();

        void Quad(SKPoint from, SKPoint control, SKPoint to) => Add("c",
            new(from.X + ((control.X - from.X) * 2 / 3), from.Y + ((control.Y - from.Y) * 2 / 3)),
            new(to.X + ((control.X - to.X) * 2 / 3), to.Y + ((control.Y - to.Y) * 2 / 3)), to);

        void Add(string command, params ReadOnlySpan<SKPoint> at)
        {
            foreach (var point in at) text.Append(CultureInfo.InvariantCulture, $"{point.X:0.##} {-point.Y:0.##} ");
            text.Append(command).Append('\n');
        }
    }
}

/// <summary>A cópia marcada. <paramref name="KeepsText"/>: ainda se seleciona, se busca e se toca nos links.</summary>
public sealed record PdfCopy(string Path, bool KeepsText);

/// <summary>
/// Gera uma cópia do PDF com a marca d'água e a salva onde a pessoa escolher. De saída, o texto continua texto. Quando
/// se pede imagem, ou o arquivo não se deixa editar (senha, restrições), cada página vira uma foto já com a marca.
/// </summary>
public static class PdfExport
{
    private const double Dpi = 180; // nítido na impressão sem o arquivo crescer demais

    public static async Task<PdfCopy> MarkAsync(PdfPages pages, string title, PdfWatermark mark, Action<int>? page = null)
    {
        var path = NewFile(title);
        if (!mark.AsImage && await StampAsync(pages, path, mark)) return new(path, KeepsText: true);
        if (!mark.AsImage) path = NewFile(title); // a tentativa pode ter deixado o arquivo aberto
        await FlattenAsync(pages, path, title, mark, page);
        return new(path, KeepsText: false);
    }

    // Cada cópia na sua pasta, com o mesmo nome: no Windows, o leitor do sistema segura por um tempo o arquivo que abriu,
    // e gravar a cópia seguinte por cima falharia. As de ontem saem; as de hoje podem estar sendo enviadas a outro app.
    private static string NewFile(string title)
    {
        var root = Directory.CreateDirectory(Path.Combine(FileSystem.CacheDirectory, "copias"));
        foreach (var old in root.GetDirectories().Where(folder => folder.CreationTimeUtc < DateTime.UtcNow.AddDays(-1)))
        {
            try { old.Delete(recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // ainda aberta: fica para a próxima
        }
        var name = string.Concat(title.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(root.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName, $"{name} (com marca).pdf");
    }

    private static async Task<bool> StampAsync(PdfPages pages, string path, PdfWatermark mark)
    {
        try
        {
            var (outline, ink) = mark.ForFile();
            await Task.Run(() => PdfStamp.Apply(pages.FilePath, path, outline, ink, mark.Tiled));
            // Só entrega o que o leitor do sistema abre, com todas as páginas.
            using var copy = await PdfPages.OpenAsync(path);
            return copy.Count == pages.Count;
        }
        catch (Exception error)
        {
            // Cada PDF quebrado quebra de um jeito: qualquer falha aqui leva à cópia em imagem.
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] PDF sem edição: {error.Message}");
            return false;
        }
    }

    private static async Task FlattenAsync(PdfPages pages, string path, string title, PdfWatermark mark, Action<int>? page)
    {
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
