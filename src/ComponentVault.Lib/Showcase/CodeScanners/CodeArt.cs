using SkiaSharp;
using ZXing;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codeart
/// <summary>O formato de cada ponto do QR.</summary>
public enum CodeDots { Square, Smooth, Round }

/// <summary>A aparência de um código. Com duas cores escuras, elas viram um degradê.</summary>
/// <param name="Mark">Uma ou duas letras no centro do QR.</param>
public sealed record CodeStyle(SKColor Dark, SKColor Light, CodeDots Dots = CodeDots.Square, SKColor? DarkEnd = null, string? Mark = null)
{
    public static CodeStyle Plain { get; } = new(SKColors.Black, SKColors.White);
}

/// <summary>Desenha qualquer código com SkiaSharp: o mesmo desenho vai para a tela e para o arquivo PNG.</summary>
public static class CodeArt
{
    /// <summary>Largura ÷ altura do desenho, com a margem clara em volta que o leitor exige.</summary>
    public static float Ratio(CodeMatrix code) => code.Rows == 1 ? 2.1f : (code.Columns + 8f) / (code.Rows + 8f);

    public static void Draw(SKCanvas canvas, SKRect area, CodeMatrix code, CodeStyle style, string? caption = null, SKTypeface? typeface = null)
    {
        using var light = new SKPaint { Color = style.Light, IsAntialias = true };
        canvas.DrawRect(area, light);
        using var dark = new SKPaint { Color = style.Dark, IsAntialias = true };
        if (style.DarkEnd is { } end)
            dark.Shader = SKShader.CreateLinearGradient(new(area.Left, area.Top), new(area.Right, area.Bottom), [style.Dark, end], SKShaderTileMode.Clamp);

        if (code.Rows == 1) DrawBars(canvas, area, code, dark, caption, typeface);
        else DrawDots(canvas, area, code, style, dark, light, typeface);
        dark.Shader?.Dispose();
    }

    private static void DrawBars(SKCanvas canvas, SKRect area, CodeMatrix code, SKPaint dark, string? caption, SKTypeface? typeface)
    {
        var cell = area.Width / (code.Columns + 20); // 10 larguras de barra livres de cada lado
        var text = string.IsNullOrEmpty(caption) ? 0 : area.Height * 0.13f;
        var top = area.Top + area.Height * 0.1f;
        var height = area.Height * 0.8f - text * 1.35f;
        dark.IsAntialias = false; // barra nítida: a borda suave atrapalha o leitor
        for (var x = 0; x < code.Columns;)
        {
            var from = x;
            while (x < code.Columns && code.Dark[x, 0]) x++;
            if (x > from) canvas.DrawRect(area.Left + (10 + from) * cell, top, (x - from) * cell, height, dark);
            else x++;
        }
        if (text <= 0) return;
        dark.IsAntialias = true;
        using var font = new SKFont(typeface ?? SKTypeface.Default, text);
        var wide = font.MeasureText(caption);
        if (wide > area.Width * 0.9f) font.Size *= area.Width * 0.9f / wide;
        canvas.DrawText(caption, area.MidX, area.Bottom - area.Height * 0.1f, SKTextAlign.Center, font, dark);
    }

    private static void DrawDots(SKCanvas canvas, SKRect area, CodeMatrix code, CodeStyle style, SKPaint dark, SKPaint light, SKTypeface? typeface)
    {
        var cell = Math.Min(area.Width / (code.Columns + 8), area.Height / (code.Rows + 8));
        var left = area.MidX - code.Columns * cell / 2;
        var top = area.MidY - code.Rows * cell / 2;
        var isQr = code.Columns == code.Rows && code.Columns >= 21 && (code.Columns - 21) % 4 == 0 && code.Dark[0, 0] && code.Dark[6, 6] && !code.Dark[7, 7];
        var hole = isQr && style.Mark is { Length: > 0 } ? (int)(code.Columns * 0.24) | 1 : 0; // ímpar, para ficar no centro
        var holeFrom = (code.Columns - hole) / 2;

        bool Dark(int x, int y) => x >= 0 && y >= 0 && x < code.Columns && y < code.Rows && code.Dark[x, y]
            && !(hole > 0 && x >= holeFrom && x < holeFrom + hole && y >= holeFrom && y < holeFrom + hole)
            && !(isQr && style.Dots != CodeDots.Square && IsEye(x, y, code.Columns));

        using var path = new SKPath();
        for (var y = 0; y < code.Rows; y++)
        {
            for (var x = 0; x < code.Columns; x++)
            {
                if (!Dark(x, y)) continue;
                var dot = SKRect.Create(left + x * cell, top + y * cell, cell, cell);
                if (style.Dots == CodeDots.Round) { path.AddCircle(dot.MidX, dot.MidY, cell * 0.46f); continue; }
                if (style.Dots == CodeDots.Square) { path.AddRect(SKRect.Inflate(dot, 0.2f, 0.2f)); continue; }
                // Suave: arredonda só os cantos sem vizinho, e os pontos juntos viram uma forma só.
                bool up = Dark(x, y - 1), down = Dark(x, y + 1), before = Dark(x - 1, y), after = Dark(x + 1, y);
                var soft = new SKPoint(cell * 0.48f, cell * 0.48f);
                using var shape = new SKRoundRect();
                shape.SetRectRadii(SKRect.Inflate(dot, 0.2f, 0.2f), [up || before ? default : soft, up || after ? default : soft, down || after ? default : soft, down || before ? default : soft]);
                path.AddRoundRect(shape);
            }
        }
        canvas.DrawPath(path, dark);

        if (isQr && style.Dots != CodeDots.Square)
        {
            // Os três "olhos" são o que o leitor procura primeiro: ficam inteiros, só com os cantos macios.
            foreach (var (x, y) in new[] { (0, 0), (code.Columns - 7, 0), (0, code.Rows - 7) })
            {
                var eye = SKRect.Create(left + x * cell, top + y * cell, 7 * cell, 7 * cell);
                canvas.DrawRoundRect(eye, cell * 2, cell * 2, dark);
                canvas.DrawRoundRect(SKRect.Inflate(eye, -cell, -cell), cell * 1.3f, cell * 1.3f, light);
                canvas.DrawRoundRect(SKRect.Inflate(eye, -2 * cell, -2 * cell), cell * 0.9f, cell * 0.9f, dark);
            }
        }
        if (hole == 0) return;
        var mark = SKRect.Create(left + (holeFrom + 0.4f) * cell, top + (holeFrom + 0.4f) * cell, (hole - 0.8f) * cell, (hole - 0.8f) * cell);
        canvas.DrawRoundRect(mark, mark.Width * 0.26f, mark.Width * 0.26f, dark);
        using var font = new SKFont(typeface ?? SKTypeface.Default, mark.Height * (style.Mark!.Length > 1 ? 0.5f : 0.62f)) { Embolden = true };
        canvas.DrawText(style.Mark, mark.MidX, mark.MidY + font.Size * 0.36f, SKTextAlign.Center, font, light);
    }

    private static bool IsEye(int x, int y, int side) => (x < 7 && y < 7) || (x >= side - 7 && y < 7) || (x < 7 && y >= side - 7);

    /// <summary>De 1 a 21, como nas regras de acessibilidade. Abaixo de 4, muitos leitores falham.</summary>
    public static double Contrast(CodeStyle style)
    {
        static double Light(SKColor c)
        {
            static double Line(byte v) => v / 255d is var x && x <= 0.03928 ? x / 12.92 : Math.Pow((v / 255d + 0.055) / 1.055, 2.4);
            return 0.2126 * Line(c.Red) + 0.7152 * Line(c.Green) + 0.0722 * Line(c.Blue);
        }
        var dark = Math.Max(Light(style.Dark), Light(style.DarkEnd ?? style.Dark));
        return (Light(style.Light) + 0.05) / (dark + 0.05);
    }

    /// <summary>O código num PNG, com a largura pedida.</summary>
    public static byte[] Png(CodeMatrix code, CodeStyle style, int width = 1024, string? caption = null, SKTypeface? typeface = null)
    {
        var height = (int)(width / Ratio(code));
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        Draw(surface.Canvas, SKRect.Create(width, height), code, style, caption, typeface);
        return ToPng(surface);
    }

    /// <summary>Uma folha com vários códigos e os nomes, para mostrar noutra tela ou imprimir.</summary>
    public static byte[] Sheet(IReadOnlyList<(string Name, string Text, BarcodeFormat Format)> codes, SKTypeface? typeface = null)
    {
        const int wide = 620, tall = 560, columns = 4;
        var rows = (codes.Count + columns - 1) / columns;
        using var surface = SKSurface.Create(new SKImageInfo(wide * columns, tall * rows));
        surface.Canvas.Clear(SKColors.White);
        using var ink = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var font = new SKFont(typeface ?? SKTypeface.Default, 30);
        for (var i = 0; i < codes.Count; i++)
        {
            var (name, text, format) = codes[i];
            var code = CodeWriter.Encode(text, format);
            float x = i % columns * wide, y = i / columns * tall;
            var width = code.Rows == 1 ? 560f : 400f;
            var height = width / Ratio(code);
            if (height > 420) (width, height) = (420 * Ratio(code), 420);
            Draw(surface.Canvas, SKRect.Create(x + (wide - width) / 2, y + 30 + (420 - height) / 2, width, height), code, CodeStyle.Plain, code.Rows == 1 && text.Length < 20 ? text : null, typeface);
            surface.Canvas.DrawText(name, x + wide / 2f, y + 495, SKTextAlign.Center, font, ink);
        }
        return ToPng(surface);
    }

    private static byte[] ToPng(SKSurface surface)
    {
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
// /snippet:control.codeart
