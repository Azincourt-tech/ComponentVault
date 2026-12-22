using System.Runtime.Versioning;
using SkiaSharp;

namespace ComponentVault.Lib.Showcase.PdfViewers;

/// <summary>O arquivo não abre: não é PDF, está corrompido ou pede senha. A mensagem já serve para a tela.</summary>
public sealed class PdfOpenException(string message, bool needsPassword, Exception inner) : Exception(message, inner)
{
    /// <summary>Pede senha (ou a senha dada está errada): vale perguntar e tentar de novo.</summary>
    public bool NeedsPassword { get; } = needsPassword;
}

/// <summary>A cor do papel: a do documento, um tom creme que cansa menos a vista, ou escuro.</summary>
public enum PdfPaper { White, Sepia, Night }

/// <summary>Um trecho achado na busca. As áreas vão de 0 a 1 na página, para valer em qualquer ampliação.</summary>
public sealed record PdfMatch(int Page, IReadOnlyList<Rect> Areas);

/// <summary>Um link: para outra página do documento ou para um endereço.</summary>
public sealed record PdfLink(IReadOnlyList<Rect> Areas, int? Page, string? Address);

// snippet:control.pdfpages
/// <summary>
/// Um PDF aberto pelo leitor que cada sistema já traz: <c>PdfRenderer</c> no Android e
/// <c>Windows.Data.Pdf</c> no Windows. Sem biblioteca, sem internet e sem WebView.
/// <list type="bullet">
///   <item>Nos dois: páginas desenhadas em qualquer tamanho e cor de papel, e PDF com senha.</item>
///   <item>No Android 15 ou mais novo (<see cref="ReadsText"/>): busca, texto da página e links.</item>
/// </list>
/// O PdfRenderer só deixa uma página aberta por vez, então os pedidos entram em fila; o trabalho
/// acontece fora da thread da tela.
/// </summary>
public sealed class PdfPages : IDisposable
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);
    private bool _disposed;

    /// <summary>Largura e altura de cada página, para reservar o espaço antes de desenhar.</summary>
    public IReadOnlyList<Size> Sizes { get; private set; } = [];

    public int Count => Sizes.Count;

    /// <summary>O arquivo aberto (para compartilhar, imprimir ou abrir em outro app).</summary>
    public string FilePath { get; private set; } = "";

    public static async Task<PdfPages> OpenAsync(string path, string? password = null)
    {
        var pages = new PdfPages { FilePath = path };
        try
        {
            await Task.Run(() => pages.Open(path, password));
            return pages;
        }
        catch (Exception error)
        {
            pages.Dispose();
            var locked = IsPasswordError(error);
            throw new PdfOpenException(
                !locked ? "Não foi possível abrir este arquivo como PDF."
                : !OpensWithPassword ? "Este PDF pede senha, e abrir com senha precisa do Android 15 ou mais novo."
                : password is null ? "Este PDF pede senha para abrir."
                : "Senha errada. Confira e tente de novo.",
                locked && OpensWithPassword, error);
        }
    }

    /// <summary>Desenha uma página com a largura pedida, em pixels. Devolve nulo se o documento já fechou.</summary>
    public async Task<ImageSource?> RenderAsync(int index, int pixelWidth, PdfPaper paper = PdfPaper.White, PdfWatermark? watermark = null) =>
        await RenderBytesAsync(index, pixelWidth, paper, watermark) is { } bytes ? ImageSource.FromStream(() => new MemoryStream(bytes)) : null;

    /// <summary>O mesmo desenho, como JPEG: serve para gerar outro arquivo.</summary>
    public async Task<byte[]?> RenderBytesAsync(int index, int pixelWidth, PdfPaper paper = PdfPaper.White, PdfWatermark? watermark = null)
    {
        var size = Sizes[index];
        var pixelHeight = (int)Math.Round(pixelWidth * size.Height / size.Width);
        return await Enqueue(() => Render(index, pixelWidth, pixelHeight, page => Finish(page, paper, watermark)));
    }

    /// <summary>Procura em todas as páginas, da primeira à última, e avisa a cada página com resultado.</summary>
    public async Task SearchAsync(string text, Action<IReadOnlyList<PdfMatch>> found, CancellationToken cancel)
    {
        for (var i = 0; i < Count && !cancel.IsCancellationRequested; i++)
        {
            var page = i;
            var matches = await Enqueue(() => Search(page, text));
            if (matches is { Count: > 0 } && !cancel.IsCancellationRequested) found(matches);
        }
    }

    /// <summary>O texto da página, na ordem de leitura; vazio numa página que é só imagem.</summary>
    public async Task<string> TextAsync(int index) => await Enqueue(() => Text(index)) ?? "";

    public async Task<IReadOnlyList<PdfLink>> LinksAsync(int index) => await Enqueue(() => Links(index)) ?? [];

    // Espera o pedido em curso terminar antes de fechar o arquivo.
    public async void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        await _oneAtATime.WaitAsync();
        Close();
        _oneAtATime.Release();
    }

    private async Task<T?> Enqueue<T>(Func<T> work) where T : class
    {
        await _oneAtATime.WaitAsync();
        try
        {
            return _disposed ? null : await Task.Run(work);
        }
        finally
        {
            _oneAtATime.Release();
        }
    }

    // A cor do papel entra nos pixels crus, antes de comprimir: inverter um JPEG acende manchas em volta das letras.
    // Noturno: inverte só a claridade (o vermelho continua vermelho) e sobe um pouco o preto, para a página
    // não virar um buraco na tela nem o texto brilhar demais. Sépia: multiplica pelo tom do papel.
    private static byte[] Finish(SKBitmap page, PdfPaper paper, PdfWatermark? watermark)
    {
        if (paper == PdfPaper.White && watermark is null) return Compress(page);
        using var result = new SKBitmap(page.Width, page.Height);
        using var canvas = new SKCanvas(result);
        using var invert = SKColorFilter.CreateHighContrast(false, SKHighContrastConfigInvertStyle.InvertLightness, 0);
        using var soften = SKColorFilter.CreateColorMatrix([0.84f, 0, 0, 0, 0.07f, 0, 0.84f, 0, 0, 0.08f, 0, 0, 0.84f, 0, 0.12f, 0, 0, 0, 1, 0]);
        using var night = SKColorFilter.CreateCompose(soften, invert);
        using var sepia = SKColorFilter.CreateBlendMode(SKColor.Parse("#F6E9D2"), SKBlendMode.Multiply);
        using var paint = new SKPaint { ColorFilter = paper switch { PdfPaper.Night => night, PdfPaper.Sepia => sepia, _ => null } };
        canvas.DrawBitmap(page, 0, 0, paint);
        watermark?.Draw(canvas, page.Width, page.Height, dark: paper == PdfPaper.Night);
        canvas.Flush();
        return Compress(result);
    }

    private static byte[] Compress(SKBitmap page)
    {
        using var data = page.Encode(SKEncodedImageFormat.Jpeg, 92);
        return data.ToArray();
    }

#if ANDROID
    /// <summary>Quantos pontos (1/72 de polegada) vale a unidade de <see cref="Sizes"/>.</summary>
    public const double PointsPerUnit = 1;

    private Android.OS.ParcelFileDescriptor? _file;
    private Android.Graphics.Pdf.PdfRenderer? _document;

    /// <summary>Este sistema lê o texto: há busca, cópia, leitura em voz alta e links.</summary>
    [SupportedOSPlatformGuard("android35.0")]
    public static bool ReadsText => OperatingSystem.IsAndroidVersionAtLeast(35);

    [SupportedOSPlatformGuard("android35.0")]
    public static bool OpensWithPassword => OperatingSystem.IsAndroidVersionAtLeast(35);

    private void Open(string path, string? password)
    {
        using var file = new Java.IO.File(path);
        _file = Android.OS.ParcelFileDescriptor.Open(file, Android.OS.ParcelFileMode.ReadOnly)!;
        if (password is not null && OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            using var builder = new Android.Graphics.Pdf.LoadParams.Builder();
            _document = new Android.Graphics.Pdf.PdfRenderer(_file, builder.SetPassword(password)!.Build()!);
        }
        else
        {
            _document = new Android.Graphics.Pdf.PdfRenderer(_file);
        }

        var sizes = new Size[_document.PageCount];
        for (var i = 0; i < sizes.Length; i++) sizes[i] = OnPage(i, page => new Size(page.Width, page.Height));
        Sizes = sizes;
    }

    private T OnPage<T>(int index, Func<Android.Graphics.Pdf.PdfRenderer.Page, T> read)
    {
        using var page = _document!.OpenPage(index)!;
        try { return read(page); }
        finally { page.Close(); }
    }

    private byte[] Render(int index, int width, int height, Func<SKBitmap, byte[]> finish)
    {
        // Fundo branco: o PDF não pinta o papel, e sem isso a página sairia transparente.
        using var bitmap = Android.Graphics.Bitmap.CreateBitmap(width, height, Android.Graphics.Bitmap.Config.Argb8888!)!;
        bitmap.EraseColor(Android.Graphics.Color.White);
        OnPage(index, page =>
        {
            page.Render(bitmap, null, null, Android.Graphics.Pdf.PdfRenderMode.ForDisplay);
            return true;
        });
        // O Skia lê os mesmos pixels, sem copiar.
        using var page = new SKBitmap();
        page.InstallPixels(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul), bitmap.LockPixels(), bitmap.RowBytes);
        try { return finish(page); }
        finally { bitmap.UnlockPixels(); bitmap.Recycle(); }
    }

    private List<PdfMatch> Search(int index, string text) => ReadsText ? SearchPage(index, text) : [];

    private string Text(int index) => ReadsText ? ReadPage(index) : "";

    private List<PdfLink> Links(int index) => ReadsText ? LinksOf(index) : [];

    [SupportedOSPlatform("android35.0")]
    private List<PdfMatch> SearchPage(int index, string text) =>
        OnPage(index, page => page.SearchText(text).Select(m => new PdfMatch(index, Areas(m.Bounds, index))).ToList());

    [SupportedOSPlatform("android35.0")]
    private string ReadPage(int index) =>
        OnPage(index, page => string.Join("\n", page.TextContents.Select(t => t.Text)).Trim());

    [SupportedOSPlatform("android35.0")]
    private List<PdfLink> LinksOf(int index) => OnPage(index, page =>
    {
        var links = page.GotoLinks.Select(l => new PdfLink(Areas(l.Bounds, index), l.GetDestination().PageNumber, null)).ToList();
        links.AddRange(page.LinkContents.Select(l => new PdfLink(Areas(l.Bounds, index), null, l.Uri.ToString())));
        return links;
    });

    private List<Rect> Areas(IList<Android.Graphics.RectF> bounds, int index)
    {
        var size = Sizes[index];
        return [.. bounds.Select(b => new Rect(b.Left / size.Width, b.Top / size.Height, b.Width() / size.Width, b.Height() / size.Height))];
    }

    private void Close()
    {
        _document?.Close();
        _document = null;
        _file?.Close();
        _file = null;
    }

    private static bool IsPasswordError(Exception error) => error is Java.Lang.SecurityException;
#elif WINDOWS
    // O Windows mede em 1/96 de polegada.
    public const double PointsPerUnit = 0.75;

    private const int WrongPassword = unchecked((int)0x8007052B);
    private Windows.Data.Pdf.PdfDocument? _document;

    public static bool ReadsText => false;

    public static bool OpensWithPassword => true;

    private void Open(string path, string? password)
    {
        var file = Windows.Storage.StorageFile.GetFileFromPathAsync(path).AsTask().GetAwaiter().GetResult();
        var loading = password is null
            ? Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file)
            : Windows.Data.Pdf.PdfDocument.LoadFromFileAsync(file, password);
        _document = loading.AsTask().GetAwaiter().GetResult();
        var sizes = new Size[_document.PageCount];
        for (var i = 0; i < sizes.Length; i++)
        {
            using var page = _document.GetPage((uint)i);
            sizes[i] = new Size(page.Size.Width, page.Size.Height);
        }
        Sizes = sizes;
    }

    private byte[] Render(int index, int width, int height, Func<SKBitmap, byte[]> finish)
    {
        using var page = _document!.GetPage((uint)index);
        using var stream = new Windows.Storage.Streams.InMemoryRandomAccessStream();
        var options = new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)width, DestinationHeight = (uint)height };
        page.RenderToStreamAsync(stream, options).AsTask().GetAwaiter().GetResult();
        stream.Seek(0);
        using var bitmap = SKBitmap.Decode(stream.AsStreamForRead());
        return finish(bitmap);
    }

    // O Windows.Data.Pdf só desenha: não entrega texto nem links.
    private List<PdfMatch> Search(int index, string text) => [];

    private string Text(int index) => "";

    private List<PdfLink> Links(int index) => [];

    private void Close() => _document = null;

    private static bool IsPasswordError(Exception error) => error.HResult == WrongPassword;
#else
    public const double PointsPerUnit = 1;

    public static bool ReadsText => false;

    public static bool OpensWithPassword => false;

    private void Open(string path, string? password) => throw new PlatformNotSupportedException();

    private byte[] Render(int index, int width, int height, Func<SKBitmap, byte[]> finish) => throw new PlatformNotSupportedException();

    private List<PdfMatch> Search(int index, string text) => [];

    private string Text(int index) => "";

    private List<PdfLink> Links(int index) => [];

    private void Close() { }

    private static bool IsPasswordError(Exception error) => false;
#endif
}
// /snippet:control.pdfpages
