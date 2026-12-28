namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfmarkplan
/// <summary>Começo da linha de base de cada texto, contado do meio da página, já no eixo inclinado; Y cresce para baixo.</summary>
public readonly record struct MarkSpot(double X, double Y);

/// <summary>
/// Onde a marca d'água vai, em proporção com a página. A mesma conta serve para a página na tela, em pixels, e para o
/// arquivo, em pontos: o que se vê na prévia é o que sai na cópia.
/// </summary>
/// <param name="Angle">Inclinação, em graus, no sentido contrário ao do relógio.</param>
/// <param name="Size">Tamanho da letra.</param>
public sealed record PdfMarkPlan(double Angle, double Size, IReadOnlyList<MarkSpot> Spots)
{
    /// <param name="textWidth">Largura do texto com a letra em tamanho 100.</param>
    /// <param name="tiled">Repetido em toda a folha, e não uma linha só de canto a canto.</param>
    public static PdfMarkPlan For(double width, double height, double textWidth, bool tiled)
    {
        textWidth = Math.Max(textWidth, 1);
        var diagonal = Math.Sqrt((width * width) + (height * height));
        if (!tiled)
        {
            // De canto a canto: o texto curto não passa de um sexto da largura, e o longo encolhe até caber.
            var single = Math.Min(100 * diagonal * 0.72 / textWidth, width * 0.16);
            return new(Math.Atan2(height, width) * 180 / Math.PI, single, [new(-textWidth * single / 200, single * 0.35)]);
        }

        const double angle = 30;
        var size = width * 0.032;
        var length = textWidth * size / 100;
        var (step, line) = (length + (width * 0.09), width * 0.13);
        var (sin, cos) = Math.SinCos(angle * Math.PI / 180);
        var spots = new List<MarkSpot>();
        var row = 0;
        for (var y = -diagonal / 2; y < diagonal / 2; y += line, row++)
            for (var x = (-diagonal / 2) - (row % 2 * step / 2); x < diagonal / 2; x += step)
            {
                // O que cairia inteiro fora da folha não entra: num arquivo, seria peso à toa.
                var (middleX, middleY) = (((x + (length / 2)) * cos) + (y * sin), (y * cos) - ((x + (length / 2)) * sin));
                var reach = (length / 2) + size;
                if (Math.Abs(middleX) <= (width / 2) + reach && Math.Abs(middleY) <= (height / 2) + reach) spots.Add(new(x, y));
            }
        return new(angle, size, spots);
    }
}
// /snippet:control.pdfmarkplan
