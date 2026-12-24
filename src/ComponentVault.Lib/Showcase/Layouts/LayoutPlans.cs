namespace ComponentVault.Lib.Showcase.Layouts;

/// <summary>Onde um item fica e de que tamanho.</summary>
public readonly record struct Slot(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
}

/// <summary>O resultado de uma conta de layout: um lugar por item e o tamanho do conjunto.</summary>
public sealed record LayoutPlan(IReadOnlyList<Slot> Slots, double Width, double Height)
{
    public static LayoutPlan Empty { get; } = new([], 0, 0);
}

// snippet:control.layoutplans
/// <summary>
/// As contas dos layouts, sem MAUI. Quem mede e posiciona só pergunta o tamanho de cada item e aplica o
/// resultado, e por isso cada regra é testada com números.
/// </summary>
public static class LayoutPlans
{
    /// <summary>
    /// Quantas colunas de pelo menos <paramref name="min"/> cabem na largura. Conta os vãos: três colunas têm dois.
    /// </summary>
    public static int Columns(double width, double min, double gap, int max = int.MaxValue) =>
        double.IsInfinity(width) || min <= 0 ? Math.Max(1, max == int.MaxValue ? 1 : max) : Math.Clamp((int)((width + gap + 0.5) / (min + gap)), 1, Math.Max(1, max));

    /// <summary>
    /// Mural: colunas de mesma largura, itens de alturas diferentes. Cada um vai para a coluna mais curta, e
    /// empate fica com a da esquerda, para a ordem de leitura se manter no começo.
    /// </summary>
    public static LayoutPlan Masonry(int count, double width, int columns, double gap, Func<int, double, double> heightOf)
    {
        if (count == 0) return LayoutPlan.Empty;
        columns = Math.Max(1, columns);
        var column = Math.Max(0, (width - gap * (columns - 1)) / columns);
        var bottoms = new double[columns];
        var slots = new Slot[count];
        for (var i = 0; i < count; i++)
        {
            var shortest = 0;
            for (var c = 1; c < columns; c++) if (bottoms[c] < bottoms[shortest] - 0.5) shortest = c;
            var height = heightOf(i, column);
            slots[i] = new(shortest * (column + gap), bottoms[shortest], column, height);
            bottoms[shortest] += height + gap;
        }
        return new(slots, width, bottoms.Max() - gap);
    }

    /// <summary>
    /// Fila que quebra: cada item com o próprio tamanho, vão igual nas duas direções e a linha alinhada como se
    /// pedir. <paramref name="align"/>: 0 no começo, 0,5 no meio, 1 no fim. Com <paramref name="maxLines"/>, o que
    /// passa do limite some, e <paramref name="hidden"/> diz quantos foram, para um "+3".
    /// </summary>
    public static LayoutPlan Flow(IReadOnlyList<(double Width, double Height)> sizes, double width, double gap, double align, int maxLines, out int hidden)
    {
        hidden = 0;
        if (sizes.Count == 0) return LayoutPlan.Empty;
        var slots = new Slot[sizes.Count];
        double y = 0, widest = 0;
        var line = 0;
        for (var start = 0; start < sizes.Count; line++)
        {
            if (line == maxLines)
            {
                hidden = sizes.Count - start;
                break;
            }
            var end = start;
            double used = 0, tall = 0;
            while (end < sizes.Count)
            {
                var next = Math.Min(sizes[end].Width, width);
                if (end > start && used + gap + next > width + 0.5) break; // sozinho na linha, entra mesmo apertado
                used += (end > start ? gap : 0) + next;
                tall = Math.Max(tall, sizes[end].Height);
                end++;
            }
            var x = double.IsInfinity(width) ? 0 : (width - used) * align;
            for (var i = start; i < end; i++)
            {
                var own = Math.Min(sizes[i].Width, width);
                slots[i] = new(x, y + (tall - sizes[i].Height) / 2, own, sizes[i].Height);
                x += own + gap;
            }
            widest = Math.Max(widest, used);
            y += tall + gap;
            start = end;
        }
        return new(slots, double.IsInfinity(width) ? widest : width, y - gap);
    }

    /// <summary>
    /// Roda: itens em volta de um centro, o primeiro no alto, no sentido do relógio. <paramref name="turn"/> gira
    /// todos, em graus. O raio encolhe para o maior item caber dentro do quadrado.
    /// </summary>
    public static LayoutPlan Radial(IReadOnlyList<(double Width, double Height)> sizes, double side, double turn)
    {
        if (sizes.Count == 0) return LayoutPlan.Empty;
        var biggest = sizes.Max(s => Math.Max(s.Width, s.Height));
        var radius = Math.Max(0, (side - biggest) / 2);
        var slots = new Slot[sizes.Count];
        for (var i = 0; i < slots.Length; i++)
        {
            var angle = (turn + 360.0 * i / slots.Length - 90) * Math.PI / 180;
            slots[i] = new(side / 2 + radius * Math.Cos(angle) - sizes[i].Width / 2, side / 2 + radius * Math.Sin(angle) - sizes[i].Height / 2, sizes[i].Width, sizes[i].Height);
        }
        return new(slots, side, side);
    }

    /// <summary>Qual item está no alto da roda.</summary>
    public static int TopIndex(double turn, int count) => count == 0 ? -1 : (int)(((long)Math.Round(-turn * count / 360) % count + count) % count);

    /// <summary>O giro que põe o item no alto, pelo lado mais curto a partir do giro atual.</summary>
    public static double TurnTo(int index, int count, double from)
    {
        var turn = -360.0 * index / count;
        return turn + 360 * Math.Round((from - turn) / 360);
    }

    /// <summary>Quanto a roda gira quando o dedo vai de um ponto a outro em volta do centro, em graus.</summary>
    public static double TurnBetween(double fromX, double fromY, double toX, double toY, double side)
    {
        var center = side / 2;
        var angle = Math.Atan2(toY - center, toX - center) - Math.Atan2(fromY - center, fromX - center);
        return Math.IEEERemainder(angle * 180 / Math.PI, 360); // passar por trás do centro não dá a volta inteira
    }
}
// /snippet:control.layoutplans
