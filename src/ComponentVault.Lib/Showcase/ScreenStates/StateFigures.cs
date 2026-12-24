using System.Numerics;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.statefigures
/// <summary>
/// Um desenho feito de três traços: o contorno e duas marcas. Todos os desenhos têm a mesma quantidade de
/// pontos em cada traço, e é isso que deixa um virar o outro: basta andar com cada ponto até o par dele.
/// </summary>
/// <param name="Mark">Quanto a primeira marca aparece, de 0 a 1.</param>
/// <param name="Dot">Quanto a segunda marca aparece.</param>
public sealed record StateFigure(Vector2[] Outline, Vector2[] MarkLine, Vector2[] DotLine, float Mark, float Dot);

/// <summary>Os desenhos dos estados, num quadrado de -1 a 1. Os contornos começam em cima e seguem o relógio.</summary>
public static class StateFigures
{
    public const int OutlinePoints = 96, MarkPoints = 24, DotPoints = 4;

    private static readonly Vector2 Center = Vector2.Zero;

    /// <summary>Um anel com um pedaço aberto, que gira.</summary>
    public static StateFigure Loading { get; } = Make(Arc(0.8f, 0, 270), [Center, Center], [Center, Center], 0, 0);

    /// <summary>O anel se fecha, e a marca de pronto é traçada dentro dele.</summary>
    public static StateFigure Ready { get; } = Make(Arc(0.8f, 0, 360), [new(-0.36f, 0.02f), new(-0.1f, 0.28f), new(0.38f, -0.26f)], [Center, Center], 1, 0);

    /// <summary>Uma bandeja sem nada dentro.</summary>
    public static StateFigure Empty { get; } = Make(
        Round([new(0, -0.62f), new(0.5f, -0.62f), new(0.8f, 0), new(0.8f, 0.6f), new(-0.8f, 0.6f), new(-0.8f, 0), new(-0.5f, -0.62f)], 0.14f),
        [new(-0.8f, 0), new(-0.34f, 0), new(-0.2f, 0.24f), new(0.2f, 0.24f), new(0.34f, 0), new(0.8f, 0)], [Center, Center], 1, 0);

    /// <summary>Triângulo de atenção.</summary>
    public static StateFigure Failed { get; } = Make(
        Round([new(0, -0.8f), new(0.88f, 0.68f), new(-0.88f, 0.68f)], 0.22f), [new(0, -0.24f), new(0, 0.18f)], [new(0, 0.42f), new(0, 0.422f)], 1, 1);

    /// <summary>Nuvem cortada.</summary>
    public static StateFigure Offline { get; } = Make(Cloud(), [new(-0.62f, -0.72f), new(0.62f, 0.72f)], [Center, Center], 1, 0);

    public static StateFigure For(ScreenState state) => state switch
    {
        ScreenState.Ready => Ready,
        ScreenState.Empty or ScreenState.NoMatch => Empty,
        ScreenState.Failed or ScreenState.Stopped => Failed,
        ScreenState.Offline => Offline,
        _ => Loading,
    };

    /// <summary>O desenho no meio do caminho entre dois. Em 0 é o primeiro; em 1, o segundo.</summary>
    public static StateFigure Blend(StateFigure from, StateFigure to, float t) => new(
        Mix(from.Outline, to.Outline, t), Mix(from.MarkLine, to.MarkLine, t), Mix(from.DotLine, to.DotLine, t),
        from.Mark + (to.Mark - from.Mark) * t, from.Dot + (to.Dot - from.Dot) * t);

    private static Vector2[] Mix(Vector2[] from, Vector2[] to, float t)
    {
        var mixed = new Vector2[from.Length];
        for (var i = 0; i < mixed.Length; i++) mixed[i] = Vector2.Lerp(from[i], to[i], t);
        return mixed;
    }

    private static StateFigure Make(Vector2[] outline, Vector2[] mark, Vector2[] dot, float markShown, float dotShown) =>
        new(Resample(outline, OutlinePoints), Resample(mark, MarkPoints), Resample(dot, DotPoints), markShown, dotShown);

    /// <summary>A mesma linha, com outra quantidade de pontos, todos à mesma distância um do outro.</summary>
    public static Vector2[] Resample(Vector2[] line, int count)
    {
        var length = 0f;
        for (var i = 1; i < line.Length; i++) length += Vector2.Distance(line[i - 1], line[i]);
        if (length == 0) return [.. Enumerable.Repeat(line[0], count)];

        var result = new Vector2[count];
        result[0] = line[0];
        var (step, passed, at) = (length / (count - 1), 0f, 1);
        for (var i = 1; i < count - 1; i++)
        {
            var target = step * i;
            while (at < line.Length - 1 && passed + Vector2.Distance(line[at - 1], line[at]) < target)
            {
                passed += Vector2.Distance(line[at - 1], line[at]);
                at++;
            }

            var piece = Vector2.Distance(line[at - 1], line[at]);
            result[i] = Vector2.Lerp(line[at - 1], line[at], piece == 0 ? 0 : Math.Clamp((target - passed) / piece, 0, 1));
        }

        result[^1] = line[^1];
        return result;
    }

    /// <summary>Graus a partir do alto, no sentido do relógio.</summary>
    private static Vector2 At(float radius, float degrees)
    {
        var angle = degrees * MathF.PI / 180;
        return new(radius * MathF.Sin(angle), -radius * MathF.Cos(angle));
    }

    private static Vector2[] Arc(float radius, float from, float to) =>
        [.. Enumerable.Range(0, 73).Select(i => At(radius, from + (to - from) * i / 72))];

    /// <summary>Fecha a forma e arredonda os cantos. O primeiro ponto fica no meio do canto dele.</summary>
    private static Vector2[] Round(Vector2[] corners, float radius)
    {
        List<Vector2> line = [];
        for (var i = 0; i < corners.Length; i++)
        {
            var (before, corner, after) = (corners[(i + corners.Length - 1) % corners.Length], corners[i], corners[(i + 1) % corners.Length]);
            var start = corner + Vector2.Normalize(before - corner) * radius;
            var end = corner + Vector2.Normalize(after - corner) * radius;
            for (var step = 0; step <= 8; step++)
            {
                var t = step / 8f;
                line.Add(Vector2.Lerp(Vector2.Lerp(start, corner, t), Vector2.Lerp(corner, end, t), t));
            }
        }

        // Começa no meio do primeiro canto, para o topo casar com o topo dos outros desenhos.
        return [.. line.Skip(4), .. line.Take(5)];
    }

    /// <summary>Três círculos e uma base reta: de cada ângulo, vale a borda mais distante do centro.</summary>
    private static Vector2[] Cloud()
    {
        (Vector2 Center, float Radius)[] puffs = [(new(-0.06f, -0.18f), 0.44f), (new(-0.5f, 0.2f), 0.32f), (new(0.46f, 0.16f), 0.36f)];
        var middle = new Vector2(0, 0.1f);
        var line = new Vector2[181];
        for (var i = 0; i < line.Length; i++)
        {
            var direction = At(1, i * 2);
            var far = 0f;
            foreach (var (center, radius) in puffs)
            {
                var along = Vector2.Dot(center - middle, direction);
                var across = (center - middle - direction * along).LengthSquared();
                if (across <= radius * radius) far = MathF.Max(far, along + MathF.Sqrt(radius * radius - across));
            }

            // A base: do meio do círculo da esquerda ao da direita.
            if (direction.Y > 0)
            {
                var down = (0.52f - middle.Y) / direction.Y;
                if (MathF.Abs(direction.X * down) <= 0.5f) far = MathF.Max(far, down);
            }

            line[i] = middle + direction * far;
        }

        return line;
    }
}
// /snippet:control.statefigures
