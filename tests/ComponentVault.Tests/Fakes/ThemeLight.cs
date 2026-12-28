using System.Globalization;
using System.Xml.Linq;
using ComponentVault.Lib.Controls;

namespace ComponentVault.Tests.Fakes;

/// <summary>
/// O fundo do app, pintado sem tela: lê uma paleta do XAML, percorre o ciclo inteiro das manchas de luz e acha a cor
/// que mais atrapalha a leitura.
/// </summary>
public sealed class ThemeLight
{
    public readonly record struct Rgba(double R, double G, double B, double A = 1)
    {
        public double Luminance => (0.2126 * Linear(R)) + (0.7152 * Linear(G)) + (0.0722 * Linear(B));

        /// <summary>Esta cor pintada por cima de outra, opaca.</summary>
        public Rgba Over(Rgba under, double fade = 1)
        {
            var a = A * fade;
            return new((R * a) + (under.R * (1 - a)), (G * a) + (under.G * (1 - a)), (B * a) + (under.B * (1 - a)));
        }

        /// <summary>Contraste do WCAG, de 1 a 21, já contando a transparência do texto.</summary>
        public double On(Rgba back)
        {
            var (a, b) = (Over(back).Luminance, back.Luminance);
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }

        private static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        public static Rgba Parse(string hex)
        {
            var n = uint.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new(((n >> 16) & 255) / 255d, ((n >> 8) & 255) / 255d, (n & 255) / 255d, hex.Length == 9 ? (n >> 24) / 255d : 1);
        }

        public override string ToString() => $"#{(int)Math.Round(R * 255):X2}{(int)Math.Round(G * 255):X2}{(int)Math.Round(B * 255):X2}";
    }

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly Dictionary<string, (double Offset, Rgba Color)[]> _stops = [];

    public ThemeLight(string path)
    {
        foreach (var item in XDocument.Load(path).Root!.Elements())
        {
            if (item.Attribute(X + "Key")?.Value is not { } key) continue;
            _stops[key] = item.Name.LocalName switch
            {
                "Color" => [(0, Rgba.Parse(item.Value))],
                "SolidColorBrush" => [(0, Rgba.Parse(item.Attribute("Color")!.Value))],
                _ => [.. item.Descendants().Where(s => s.Name.LocalName == "GradientStop")
                    .Select(s => (double.Parse(s.Attribute("Offset")!.Value, CultureInfo.InvariantCulture), Rgba.Parse(s.Attribute("Color")!.Value)))],
            };
        }
        IsLight = this["Ground"].Luminance > 0.5;
    }

    public bool IsLight { get; }

    /// <summary>A cor; num degradê, a primeira parada.</summary>
    public Rgba this[string key] => _stops[key][0].Color;

    /// <summary>O fundo mais difícil para o texto do tema: o mais claro no Escuro e no Vidro, o mais escuro no Claro.</summary>
    /// <param name="intensity">Amplitude do movimento, como no <see cref="AmbientBackground"/>.</param>
    public Rgba WorstGround(double intensity, double width, double height)
    {
        var worst = this["Ground"];
        var limit = Math.Min(width, height) * AmbientScene.Reach * intensity;
        (double X, double Y)?[] touches = [null, .. from x in new[] { 0.15, 0.5, 0.85 } from y in new[] { 0.15, 0.4, 0.65, 0.9 } select ((double, double)?)(x * width, y * height)];
        const int columns = 12, rows = 20, steps = 84;
        // As cores de cada tom, achadas uma vez só: procurar pelo nome a cada ponto levava quase todo o tempo.
        var tones = Enumerable.Range(-1, AmbientTones.Count + 1).Select(tone => Enumerable.Range(0, 4).Select(b => _stops[AmbientTones.BrushKey(tone, b)]).ToArray()).ToArray();
        var ground = worst;
        var gate = new Lock();

        Parallel.For(0, steps, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, step =>
        {
            var (alpha, mine, record) = (new double[4], ground, ground.Luminance);
            foreach (var touch in touches)
            {
                var blobs = AmbientScene.Blobs.Select(blob =>
                {
                    var pose = AmbientScene.At(blob, (double)step / steps, width, height, intensity);
                    var (cx, cy) = AmbientScene.Center(blob, width, height);
                    var pull = new AmbientPull(blob.Pull);
                    pull.Step(100, touch, cx + pose.X, cy + pose.Y, limit); // o dedo parado ali: a luz já chegou
                    var (sin, cos) = Math.SinCos(pose.Rotation * Math.PI / 180);
                    return (X: cx + pose.X + pull.X, Y: cy + pose.Y + pull.Y, Rx: blob.Width * width / 2 * pose.ScaleX, Ry: blob.Height * height / 2 * pose.ScaleY, sin, cos);
                }).ToArray();

                for (var i = 0; i < columns; i++)
                    for (var j = 0; j < rows; j++)
                    {
                        var (x, y) = ((i + 0.5) / columns * width, (j + 0.5) / rows * height);
                        for (var b = 0; b < 4; b++)
                        {
                            // O MAUI estica e depois gira: para achar o ponto dentro da mancha, desgira e desestica.
                            var (dx, dy) = (x - blobs[b].X, y - blobs[b].Y);
                            var (u, v) = (((dx * blobs[b].cos) + (dy * blobs[b].sin)) / blobs[b].Rx, ((dy * blobs[b].cos) - (dx * blobs[b].sin)) / blobs[b].Ry);
                            alpha[b] = Math.Sqrt((u * u) + (v * v));
                        }
                        foreach (var tone in tones)
                        {
                            var color = ground;
                            for (var b = 0; b < 4; b++) if (alpha[b] < 1) color = At(tone[b], alpha[b]).Over(color);
                            var luminance = color.Luminance;
                            if (IsLight ? luminance < record : luminance > record) (mine, record) = (color, luminance);
                        }
                    }
            }
            lock (gate) if (IsLight ? record < worst.Luminance : record > worst.Luminance) worst = mine;
        });
        return worst;
    }

    /// <summary>A pior cor depois de pintar as superfícies, uma sobre a outra. Num degradê, vale a pior parada.</summary>
    public Rgba Stack(Rgba ground, params ReadOnlySpan<string> surfaces)
    {
        foreach (var key in surfaces)
        {
            var under = ground;
            var painted = _stops[key].Select(stop => stop.Color.Over(under));
            ground = IsLight ? painted.MinBy(c => c.Luminance) : painted.MaxBy(c => c.Luminance);
        }
        return ground;
    }

    private static Rgba At((double Offset, Rgba Color)[] stops, double distance)
    {
        if (distance >= 1) return stops[^1].Color;
        for (var i = 1; i < stops.Length; i++)
        {
            if (distance > stops[i].Offset) continue;
            var t = (distance - stops[i - 1].Offset) / (stops[i].Offset - stops[i - 1].Offset);
            return stops[i].Color with { A = stops[i - 1].Color.A + ((stops[i].Color.A - stops[i - 1].Color.A) * t) };
        }
        return stops[^1].Color;
    }
}
