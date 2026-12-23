namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.photoframes
/// <summary>Um pedaço da foto, em frações de 0 a 1.</summary>
public readonly record struct PhotoBox(double X, double Y, double Width, double Height)
{
    public static PhotoBox Whole => new(0, 0, 1, 1);
}

/// <summary>
/// As contas do enquadramento. A imagem ao vivo preenche a moldura e perde as sobras; a foto que a câmera
/// entrega é inteira. Aqui se descobre que parte dela a pessoa viu, para guardar só isso.
/// </summary>
public static class PhotoFrames
{
    /// <summary>A parte de uma foto que aparece numa moldura preenchida por ela, pelo centro.</summary>
    public static PhotoBox Visible(double photoWidth, double photoHeight, double viewWidth, double viewHeight)
    {
        if (photoWidth <= 0 || photoHeight <= 0 || viewWidth <= 0 || viewHeight <= 0) return PhotoBox.Whole;
        // Aparelho deitado com a rotação travada: a foto sai deitada, e a moldura na tela continua em pé.
        if (photoWidth > photoHeight != viewWidth > viewHeight && photoWidth != photoHeight && viewWidth != viewHeight)
            (viewWidth, viewHeight) = (viewHeight, viewWidth);
        var photo = photoWidth / photoHeight;
        var view = viewWidth / viewHeight;
        return photo > view
            ? new PhotoBox((1 - view / photo) / 2, 0, view / photo, 1)
            : new PhotoBox(0, (1 - photo / view) / 2, 1, photo / view);
    }

    /// <summary>A guia desenhada na tela, dentro da foto inteira. <paramref name="guide"/> é uma fração da moldura.</summary>
    public static PhotoBox Inside(PhotoBox visible, PhotoBox guide) => new(
        visible.X + guide.X * visible.Width,
        visible.Y + guide.Y * visible.Height,
        guide.Width * visible.Width,
        guide.Height * visible.Height);

    /// <summary>
    /// A maior guia com esta proporção (largura ÷ altura) no centro da moldura, com uma folga nas bordas.
    /// A folga é uma fração do lado menor.
    /// </summary>
    public static PhotoBox Guide(double viewWidth, double viewHeight, double ratio, double margin)
    {
        if (viewWidth <= 0 || viewHeight <= 0) return PhotoBox.Whole;
        var space = Math.Min(viewWidth, viewHeight) * margin;
        var width = viewWidth - 2 * space;
        var height = width / ratio;
        if (height > viewHeight - 2 * space)
        {
            height = viewHeight - 2 * space;
            width = height * ratio;
        }
        return new PhotoBox((1 - width / viewWidth) / 2, (1 - height / viewHeight) / 2, width / viewWidth, height / viewHeight);
    }

    /// <summary>O maior retângulo com esta proporção (largura ÷ altura) que cabe no espaço.</summary>
    public static (double Width, double Height) Fit(double width, double height, double ratio) =>
        width / height > ratio ? (height * ratio, height) : (width, width / ratio);

    /// <summary>Quanto o aparelho está torto, em graus de -45 a 45, em pé ou deitado. Nulo com ele virado para cima.</summary>
    public static double? Tilt(double x, double y, double z)
    {
        if (Math.Abs(z) > 0.88) return null;
        var angle = Math.Atan2(x, y) * 180 / Math.PI;
        return angle - Math.Round(angle / 90) * 90;
    }

    /// <summary>
    /// A resolução para pedir à câmera: a maior na proporção 4:3 até o limite de largura. Ela é a do sensor
    /// na maioria dos aparelhos, então nada do que a lente vê se perde antes do corte.
    /// </summary>
    public static (double Width, double Height)? BestSize(IEnumerable<(double Width, double Height)> sizes, double maxWidth = 3300)
    {
        (double Width, double Height)? best = null;
        foreach (var size in sizes)
        {
            if (size.Height <= 0 || Math.Abs(size.Width / size.Height - 4 / 3d) > 0.02 || size.Width > maxWidth) continue;
            if (best is null || size.Width > best.Value.Width) best = size;
        }
        return best;
    }
}
// /snippet:control.photoframes
