using ComponentVault.Lib.Showcase.Cameras;
using ZXing;
using ZXing.Common;
using ZXing.QrCode.Internal;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codereader
/// <summary>Uma imagem só com o brilho de cada ponto (0 é preto). É tudo o que o leitor precisa.</summary>
public sealed record LumaFrame(byte[] Pixels, int Width, int Height)
{
    /// <summary>Vira no sentido horário, de 90 em 90 graus.</summary>
    public LumaFrame Rotate(int degrees)
    {
        degrees = (degrees % 360 + 360) % 360;
        if (degrees == 0) return this;
        var turned = new byte[Pixels.Length];
        var (width, height) = degrees == 180 ? (Width, Height) : (Height, Width);
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var (toX, toY) = degrees switch { 90 => (Height - 1 - y, x), 180 => (Width - 1 - x, Height - 1 - y), _ => (y, Width - 1 - x) };
                turned[toY * width + toX] = Pixels[y * Width + x];
            }
        }
        return new(turned, width, height);
    }

    /// <summary>Troca claro por escuro, para códigos brancos em fundo preto.</summary>
    public LumaFrame Invert()
    {
        var swapped = new byte[Pixels.Length];
        for (var i = 0; i < swapped.Length; i++) swapped[i] = (byte)(255 - Pixels[i]);
        return this with { Pixels = swapped };
    }

    public LumaFrame Crop(PhotoBox box)
    {
        var (left, top, width, height) = Pixel(box);
        if (width == Width && height == Height) return this;
        var piece = new byte[width * height];
        for (var y = 0; y < height; y++) Array.Copy(Pixels, (top + y) * Width + left, piece, y * width, width);
        return new(piece, width, height);
    }

    /// <summary>Uma cópia com esse pedaço em branco.</summary>
    public LumaFrame Cover(PhotoBox box)
    {
        var copy = (byte[])Pixels.Clone();
        var (left, top, width, height) = Pixel(box);
        for (var y = top; y < top + height; y++) Array.Fill(copy, (byte)255, y * Width + left, width);
        return this with { Pixels = copy };
    }

    private (int Left, int Top, int Width, int Height) Pixel(PhotoBox box)
    {
        var left = Math.Clamp((int)(box.X * Width), 0, Width - 1);
        var top = Math.Clamp((int)(box.Y * Height), 0, Height - 1);
        return (left, top, Math.Clamp((int)(box.Width * Width), 1, Width - left), Math.Clamp((int)(box.Height * Height), 1, Height - top));
    }
}
/// <summary>Um código achado: o texto, o tipo e onde está, em frações da imagem.</summary>
public sealed record ScannedCode(string Text, BarcodeFormat Format, PhotoBox Box, bool Typed = false)
{
    public string FormatName => Typed ? "Digitado" : Format switch
    {
        BarcodeFormat.QR_CODE => "QR Code",
        BarcodeFormat.DATA_MATRIX => "Data Matrix",
        BarcodeFormat.AZTEC => "Aztec",
        BarcodeFormat.PDF_417 => "PDF417",
        BarcodeFormat.EAN_13 => "EAN-13",
        BarcodeFormat.EAN_8 => "EAN-8",
        BarcodeFormat.UPC_A => "UPC-A",
        BarcodeFormat.UPC_E => "UPC-E",
        BarcodeFormat.CODE_128 => "Code 128",
        BarcodeFormat.CODE_39 => "Code 39",
        BarcodeFormat.CODE_93 => "Code 93",
        BarcodeFormat.ITF => "ITF (boleto e caixa)",
        BarcodeFormat.CODABAR => "Codabar",
        _ => Format.ToString().Replace('_', ' '),
    };
}

/// <summary>
/// Acha códigos numa imagem com o ZXing.Net, que é C# puro: funciona sem internet, sem serviço do Google e
/// igual no Android e no Windows. Um leitor por fluxo: ele não aceita duas leituras ao mesmo tempo.
/// </summary>
public sealed class CodeReader
{
    public static IReadOnlyList<BarcodeFormat> Squares { get; } = [BarcodeFormat.QR_CODE, BarcodeFormat.DATA_MATRIX, BarcodeFormat.AZTEC, BarcodeFormat.PDF_417];

    public static IReadOnlyList<BarcodeFormat> Products { get; } = [BarcodeFormat.EAN_13, BarcodeFormat.EAN_8, BarcodeFormat.UPC_A, BarcodeFormat.UPC_E];

    /// <summary>Os de uso comum. Quanto menos tipos, mais rápido e menos leitura falsa.</summary>
    public static IReadOnlyList<BarcodeFormat> All { get; } =
        [.. Squares, .. Products, BarcodeFormat.CODE_128, BarcodeFormat.CODE_39, BarcodeFormat.CODE_93, BarcodeFormat.ITF, BarcodeFormat.CODABAR];

    /// <summary>Quantas tentativas diferentes a leitura ao vivo reveza.</summary>
    public const int Attempts = 5;

    private readonly BarcodeReaderGeneric _quick;
    private readonly BarcodeReaderGeneric _thorough;
    private readonly BarcodeReaderGeneric _bars;
    private readonly bool _hasBars;
    private readonly bool _hasQr;
    private int _attempt;

    public CodeReader(IReadOnlyList<BarcodeFormat>? formats = null)
    {
        formats ??= All;
        // Os quadrados são lidos em qualquer posição; as barras e o PDF417, só deitados.
        BarcodeFormat[] bars = [.. formats.Where(f => f == BarcodeFormat.PDF_417 || !Squares.Contains(f))];
        _hasBars = bars.Length > 0;
        _hasQr = formats.Contains(BarcodeFormat.QR_CODE);
        _quick = Create(formats, thorough: false);
        _thorough = Create(formats, thorough: true);
        _bars = Create(_hasBars ? bars : formats, thorough: true);
    }

    private static BarcodeReaderGeneric Create(IReadOnlyList<BarcodeFormat> formats, bool thorough) => new()
    {
        AutoRotate = false, // quem vira é este código, que assim sabe onde o desenho está
        Options = new DecodingOptions { PossibleFormats = [.. formats], TryHarder = thorough },
    };

    /// <summary>Para uma foto: tenta de todo jeito antes de desistir.</summary>
    public IReadOnlyList<ScannedCode> Read(LumaFrame frame, bool all = false)
    {
        var (found, rest) = Search(_thorough, frame, all);
        if (found.Count > 0 && !all) return found;
        Join(found, Sideways(rest, all));
        if (all) Join(found, InPatches(rest, piece => Search(_thorough, piece, all: false).Found));
        if (found.Count == 0) found = Tilted(frame);
        if (found.Count == 0) found = Search(_thorough, frame.Invert(), all).Found;
        return found;
    }

    /// <summary>
    /// Para a câmera: uma tentativa por quadro. Fazer todas em cada um deixaria a leitura lenta justamente
    /// quando não há código à vista, que é quase o tempo todo. A que acerta é repetida até falhar; procurando
    /// vários códigos, elas sempre se revezam, porque cada um pode precisar de uma.
    /// </summary>
    public IReadOnlyList<ScannedCode> ReadLive(LumaFrame frame, bool all = false)
    {
        var found = _attempt switch
        {
            3 => Search(all ? _quick : _thorough, frame, all).Found,
            _ => all ? InPatches(frame, Try) : Try(frame),
        };
        if (found.Count == 0 || all) _attempt = (_attempt + 1) % Attempts;
        return found;

        List<ScannedCode> Try(LumaFrame image) => _attempt switch
        {
            1 when _hasBars => Sideways(image, all: false),
            2 when _hasQr => Tilted(image),
            4 => Search(_quick, image.Invert(), all: false).Found,
            _ => Search(_quick, image, all: false).Found,
        };
    }

    // Barras de lado: o leitor só varre linhas horizontais, e a imagem é virada para ele.
    private List<ScannedCode> Sideways(LumaFrame frame, bool all) => !_hasBars ? [] :
        [.. Search(_bars, frame.Rotate(90), all).Found.Select(c => c with { Box = new PhotoBox(c.Box.Y, 1 - c.Box.X - c.Box.Width, c.Box.Height, c.Box.Width) })];

    // Data Matrix e Aztec são procurados a partir do meio da imagem: fora do meio, só aparecem num recorte em
    // volta deles. Recortes também são bem mais rápidos de ler que a imagem inteira.
    private static List<ScannedCode> InPatches(LumaFrame frame, Func<LumaFrame, List<ScannedCode>> read)
    {
        List<ScannedCode> found = [];
        foreach (var box in Patches(frame).Take(8))
            Join(found, read(frame.Crop(box)).Select(c => c with { Box = new PhotoBox(box.X + c.Box.X * box.Width, box.Y + c.Box.Y * box.Height, c.Box.Width * box.Width, c.Box.Height * box.Height) }));
        return found;
    }
    /// <summary>Divide a imagem em quadradinhos, junta os vizinhos que têm preto e branco e devolve os maiores grupos.</summary>
    private static IEnumerable<PhotoBox> Patches(LumaFrame frame)
    {
        var cell = Math.Max(8, Math.Min(frame.Width, frame.Height) / 40);
        int columns = frame.Width / cell, rows = frame.Height / cell;
        var sharp = new bool[columns, rows];
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                byte low = 255, high = 0;
                for (var y = row * cell; y < (row + 1) * cell; y++)
                    foreach (var value in frame.Pixels.AsSpan(y * frame.Width + column * cell, cell)) (low, high) = (Math.Min(low, value), Math.Max(high, value));
                sharp[column, row] = high - low > 90;
            }
        }

        // Num código, os vizinhos também têm contraste. Na borda de um papel ou de uma mesa, só os da linha.
        var busy = new bool[columns, rows];
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var around = 0;
                for (var y = Math.Max(0, row - 1); y <= Math.Min(rows - 1, row + 1); y++)
                    for (var x = Math.Max(0, column - 1); x <= Math.Min(columns - 1, column + 1); x++)
                        if (sharp[x, y]) around++;
                busy[column, row] = sharp[column, row] && around >= 5;
            }
        }

        List<(int Size, PhotoBox Box)> groups = [];
        var next = new Stack<(int X, int Y)>();
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                if (!busy[column, row]) continue;
                int size = 0, left = column, right = column, top = row, bottom = row;
                busy[column, row] = false;
                next.Push((column, row));
                while (next.TryPop(out var at))
                {
                    size++;
                    (left, right, top, bottom) = (Math.Min(left, at.X), Math.Max(right, at.X), Math.Min(top, at.Y), Math.Max(bottom, at.Y));
                    for (var y = Math.Max(0, at.Y - 1); y <= Math.Min(rows - 1, at.Y + 1); y++)
                        for (var x = Math.Max(0, at.X - 1); x <= Math.Min(columns - 1, at.X + 1); x++)
                            if (busy[x, y]) { busy[x, y] = false; next.Push((x, y)); }
                }
                if (size < 6) continue;
                double x0 = Math.Max(0, left - 2) * cell, y0 = Math.Max(0, top - 2) * cell;
                double x1 = Math.Min(frame.Width, (right + 3) * cell), y1 = Math.Min(frame.Height, (bottom + 3) * cell);
                groups.Add((size, new(x0 / frame.Width, y0 / frame.Height, (x1 - x0) / frame.Width, (y1 - y0) / frame.Height)));
            }
        }
        return groups.OrderByDescending(g => g.Size).Select(g => g.Box);
    }
    private static void Join(List<ScannedCode> found, IEnumerable<ScannedCode> more)
    {
        foreach (var code in more) if (found.All(f => f.Text != code.Text)) found.Add(code);
    }

    // Vários: cada código achado é coberto de branco, e a procura recomeça no que sobrou. O DecodeMultiple do
    // ZXing recorta a imagem em volta de cada um e chegava a levar 7 s por quadro.
    private static (List<ScannedCode> Found, LumaFrame Covered) Search(BarcodeReaderGeneric reader, LumaFrame frame, bool all)
    {
        List<ScannedCode> found = [];
        for (var i = 0; i < 24 && reader.Decode(Source(frame)) is { Text.Length: > 0 } result; i++)
        {
            var code = new ScannedCode(result.Text, result.BarcodeFormat, BoxOf(result.ResultPoints, result.BarcodeFormat, frame));
            Join(found, [code]);
            if (!all) break;
            frame = frame.Cover(code.Box);
        }
        return (found, frame);
    }
    private static Still Source(LumaFrame frame) => new(frame);

    /// <summary>
    /// Avisa que a imagem não pode ser virada. Sem isso, no modo cuidadoso, o ZXing vira por conta própria: leva
    /// o dobro do tempo e devolve a posição das barras em pé.
    /// </summary>
    private sealed class Still(LumaFrame frame) : RGBLuminanceSource(frame.Pixels, frame.Width, frame.Height, BitmapFormat.Gray8)
    {
        public override bool RotateSupported => false;
    }

    // ----- QR pequeno visto de lado -----

    private List<ScannedCode> Tilted(LumaFrame frame)
    {
        if (!_hasQr || new HybridBinarizer(Source(frame)).BlackMatrix is not { } image) return [];
        var detector = new TiltedQr(image);
        detector.detect(new Dictionary<DecodeHintType, object> { [DecodeHintType.TRY_HARDER] = true });
        return detector.Found is { } found ? [new(found.Text, BarcodeFormat.QR_CODE, BoxOf(found.Points, BarcodeFormat.QR_CODE, frame))] : [];
    }

    /// <summary>
    /// A menor versão do QR (21 × 21) não tem o quarto ponto de referência, e o ZXing supõe que o código está
    /// de frente. De lado, o quarto canto fica fora do lugar: aqui ele é procurado em volta do esperado.
    /// </summary>
    private sealed class TiltedQr(BitMatrix image) : Detector(image)
    {
        private const int Side = 21;
        private static readonly (float X, float Y)[] Offsets =
            [.. from x in Enumerable.Range(-4, 9) from y in Enumerable.Range(-4, 9) orderby x * x + y * y select (x * 0.5f, y * 0.5f)];
        private readonly BitMatrix _image = image;

        public (string Text, ResultPoint[] Points)? Found { get; private set; }

        protected override DetectorResult processFinderPatternInfo(FinderPatternInfo info)
        {
            ResultPoint a = info.TopLeft, b = info.TopRight, c = info.BottomLeft;
            const float near = 3.5f, far = Side - 3.5f;
            // Um módulo, em cada direção do código.
            var right = ((b.X - a.X) / (far - near), (b.Y - a.Y) / (far - near));
            var down = ((c.X - a.X) / (far - near), (c.Y - a.Y) / (far - near));
            var decoder = new Decoder();
            foreach (var (x, y) in Offsets)
            {
                var corner = new ResultPoint(b.X - a.X + c.X + x * right.Item1 + y * down.Item1, b.Y - a.Y + c.Y + x * right.Item2 + y * down.Item2);
                var warp = PerspectiveTransform.quadrilateralToQuadrilateral(near, near, far, near, far, far, near, far, a.X, a.Y, b.X, b.Y, corner.X, corner.Y, c.X, c.Y);
                if (GridSampler.Instance.sampleGrid(_image, Side, Side, warp) is not { } bits || decoder.decode(bits, null) is not { Text.Length: > 0 } result) continue;
                Found = (result.Text, [c, a, b, corner]);
                break;
            }
            return null!; // o resultado sai por Found; o caminho normal do ZXing já foi tentado antes
        }
    }

    // O ZXing devolve pontos de referência, e não o contorno: nos quadrados, o centro dos cantos; nas barras,
    // as pontas de uma linha. A caixa cresce o que falta em cada caso.
    private static PhotoBox BoxOf(ResultPoint[]? marks, BarcodeFormat format, LumaFrame frame)
    {
        var points = (marks ?? []).Where(p => p is not null).ToArray();
        if (points.Length == 0) return PhotoBox.Whole;
        double left = points.Min(p => p.X), right = points.Max(p => p.X), top = points.Min(p => p.Y), bottom = points.Max(p => p.Y);
        var side = Math.Max(right - left, bottom - top);
        var grow = side * (format == BarcodeFormat.QR_CODE ? 0.16 : 0.04);
        if (Squares.Contains(format)) { top -= grow; bottom += grow; }
        else (top, bottom) = BarsHeight(frame, left, right, (top + bottom) / 2);
        left = Math.Clamp(left - grow, 0, frame.Width);
        right = Math.Clamp(right + grow, 0, frame.Width);
        top = Math.Clamp(top, 0, frame.Height);
        bottom = Math.Clamp(bottom, 0, frame.Height);
        return new(left / frame.Width, top / frame.Height, (right - left) / frame.Width, (bottom - top) / frame.Height);
    }

    // Sobe e desce a partir da linha lida enquanto o desenho das barras continuar parecido com o da linha anterior.
    private static (double Top, double Bottom) BarsHeight(LumaFrame frame, double left, double right, double line)
    {
        const int samples = 96, step = 2;
        int Edge(int way)
        {
            var y = Math.Clamp((int)line, 0, frame.Height - 1);
            var before = Row(y);
            while (y + way * step is var next && next >= 0 && next < frame.Height)
            {
                var row = Row(next);
                if (row.Where((dark, i) => dark != before[i]).Count() > samples / 4) break;
                (y, before) = (next, row);
            }
            return y;
        }

        bool[] Row(int y)
        {
            var values = new int[samples];
            for (var i = 0; i < samples; i++) values[i] = frame.Pixels[y * frame.Width + Math.Clamp((int)(left + (right - left) * i / (samples - 1)), 0, frame.Width - 1)];
            int low = values.Min(), high = values.Max();
            return [.. values.Select(v => high - low > 40 && v < (low + high) / 2)]; // sem contraste, não há barra
        }

        return (Edge(-1), Edge(1) + 1);
    }
}
// /snippet:control.codereader
