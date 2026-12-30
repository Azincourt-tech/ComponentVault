namespace ComponentVault.Lib.Controls;

// snippet:control.ambientgrain
/// <summary>
/// Desenha uma mancha de luz como imagem, com um ruído fino. A luz é tão transparente que o degradê do sistema tem
/// poucos níveis para percorrer, e cada cor pula de um para o outro num raio diferente: apareciam anéis. Aqui, onde o
/// valor exato cairia entre dois níveis, parte dos pontos fica com um e parte com o outro.
/// </summary>
public static class AmbientGrain
{
    /// <summary>Lado da imagem. Ela é esticada até o tamanho da mancha, e a luz não tem detalhe a perder.</summary>
    public const int Side = 256;

    public readonly record struct Stop(double Offset, byte Red, byte Green, byte Blue, byte Alpha);

    /// <summary>Pontos com a cor já multiplicada pela transparência, como os dois sistemas pedem.</summary>
    /// <param name="stops">Do meio (0) à borda (1), em ordem.</param>
    /// <param name="blueFirst">Ordem do Windows (BGRA); falso é a do Android (RGBA).</param>
    public static byte[] Render(IReadOnlyList<Stop> stops, bool blueFirst)
    {
        var pixels = new byte[Side * Side * 4];
        const double middle = (Side - 1) / 2.0;
        // A mancha é simétrica: um quarto da conta, espelhado, basta. Isto roda na abertura do app.
        for (var y = 0; y < Side / 2; y++)
        {
            for (var x = 0; x < Side / 2; x++)
            {
                var distance = Math.Sqrt((x - middle) * (x - middle) + (y - middle) * (y - middle)) / (Side / 2.0);
                if (distance >= 1) continue;

                var (red, green, blue, alpha) = Mix(stops, distance);
                // Vizinhos recebem valores bem diferentes (interleaved gradient noise): com um sorteio comum, eles se
                // juntavam em manchas. O mesmo valor serve às quatro contas, senão o ruído seria colorido.
                var noise = Fraction(52.9829189 * Fraction(0.06711056 * x + 0.00583715 * y));
                var first = (byte)(alpha * (blueFirst ? blue : red) / 255 + noise);
                var second = (byte)(alpha * green / 255 + noise);
                var third = (byte)(alpha * (blueFirst ? red : blue) / 255 + noise);
                var last = (byte)(alpha + noise);
                foreach (var at in (ReadOnlySpan<int>)[y * Side + x, y * Side + Side - 1 - x, (Side - 1 - y) * Side + x, (Side - 1 - y) * Side + Side - 1 - x])
                {
                    pixels[at * 4] = first;
                    pixels[at * 4 + 1] = second;
                    pixels[at * 4 + 2] = third;
                    pixels[at * 4 + 3] = last;
                }
            }
        }
        return pixels;
    }

    private static double Fraction(double value) => value - Math.Floor(value);

    private static (double Red, double Green, double Blue, double Alpha) Mix(IReadOnlyList<Stop> stops, double at)
    {
        for (var i = 1; i < stops.Count; i++)
        {
            var (from, to) = (stops[i - 1], stops[i]);
            if (at > to.Offset && i < stops.Count - 1) continue;
            var part = to.Offset <= from.Offset ? 1 : Math.Clamp((at - from.Offset) / (to.Offset - from.Offset), 0, 1);
            double Between(byte a, byte b) => a + (b - a) * part;
            return (Between(from.Red, to.Red), Between(from.Green, to.Green), Between(from.Blue, to.Blue), Between(from.Alpha, to.Alpha));
        }
        return (stops[0].Red, stops[0].Green, stops[0].Blue, stops[0].Alpha);
    }
}
// /snippet:control.ambientgrain
