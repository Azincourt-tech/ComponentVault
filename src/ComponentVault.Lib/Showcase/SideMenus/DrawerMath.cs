namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.drawermath
/// <summary>
/// As contas do menu que segue o dedo. Tudo em função de <c>open</c>, de 0 (fechado) a 1 (aberto): o painel, o
/// fundo, o conteúdo e os itens saem do mesmo número, e por isso andam juntos tanto no arrasto quanto na animação.
/// </summary>
public static class DrawerMath
{
    /// <summary>Velocidade, em pontos por segundo, a partir da qual o gesto vale mais que a posição.</summary>
    public const double Fling = 450;

    /// <summary>Quanto o menu fica aberto depois de o dedo andar <paramref name="moved"/> para o lado que abre.</summary>
    /// <remarks>Passou do fim: ainda cede um pouco, cada vez menos, para o dedo sentir que chegou.</remarks>
    public static double Follow(double from, double moved, double width)
    {
        if (width <= 0) return from;
        var open = from + (moved / width);
        return open switch
        {
            < 0 => 0,
            > 1 => 1 + Give(open - 1),
            _ => open,
        };
    }

    /// <summary>O quanto o painel cede depois do limite: no máximo 6% da largura.</summary>
    public static double Give(double beyond) => beyond <= 0 ? 0 : 0.06 * (1 - (1 / (1 + (beyond * 6))));

    /// <summary>Ao soltar: um gesto rápido decide pela direção; um lento, por qual lado está mais perto.</summary>
    /// <param name="velocity">Positiva quando o dedo vai para o lado que abre.</param>
    public static bool Settles(double open, double velocity) =>
        Math.Abs(velocity) >= Fling ? velocity > 0 : open >= 0.5;

    /// <summary>
    /// Tempo que falta, em milissegundos: menos caminho e mais velocidade, menos tempo. Sem isto, soltar o menu quase
    /// aberto levava o mesmo tempo de abrir inteiro, e o fim do gesto parecia travar.
    /// </summary>
    public static uint Remaining(double open, bool opens, double velocity, double width)
    {
        var distance = Math.Abs((opens ? 1 : 0) - open) * width;
        var byDistance = 140 + (180 * Math.Min(1, width <= 0 ? 0 : distance / width));
        if (Math.Abs(velocity) < Fling) return (uint)byDistance;
        return (uint)Math.Clamp(distance / Math.Abs(velocity) * 2000, 110, byDistance);
    }

    /// <summary>
    /// Os itens chegam em sequência: o primeiro acompanha a borda e os de baixo vêm um pouco depois, todos prontos
    /// quando o menu termina de abrir. A cascata tem fim, senão uma lista longa terminaria vazia no meio do arrasto.
    /// </summary>
    public static double Arrival(double open, int index)
    {
        var start = 0.08 * Math.Min(Math.Max(index, 0), 6);
        return Math.Clamp((open - start) / (1 - start), 0, 1);
    }

    /// <summary>O dedo está indo para o lado que interessa e mais para os lados do que para cima ou para baixo?</summary>
    /// <param name="moved">Positivo para o lado que abre.</param>
    public static bool Takes(bool isOpen, double startFromEdge, double edge, double moved, double across)
    {
        if (Math.Abs(moved) <= Math.Abs(across)) return false;
        return isOpen ? moved < 0 : moved > 0 && startFromEdge <= edge;
    }
}

/// <summary>Velocidade do dedo nos últimos instantes. A média do gesto inteiro erraria quem para antes de soltar.</summary>
public sealed class VelocityMeter
{
    private const long Window = 100; // ms
    private readonly Queue<(double At, long Time)> _points = new();

    public void Reset() => _points.Clear();

    public void Add(double at, long time)
    {
        _points.Enqueue((at, time));
        while (_points.Count > 1 && time - _points.Peek().Time > Window) _points.Dequeue();
    }

    /// <summary>Pontos por segundo.</summary>
    public double Read(long now)
    {
        if (_points.Count < 2) return 0;
        var first = _points.Peek();
        var last = _points.Last();
        if (now - last.Time > Window || last.Time == first.Time) return 0; // parou antes de soltar
        return (last.At - first.At) * 1000 / (last.Time - first.Time);
    }
}

/// <summary>
/// A borda líquida: enquanto o dedo puxa, o painel estica na altura dele, como uma gota, e volta a ser reto quando
/// abre ou fecha de vez.
/// </summary>
public static class LiquidEdge
{
    /// <summary>Quanto a borda avança além do painel. O pico é no meio do caminho: nas duas pontas ela é reta.</summary>
    public static double Bulge(double open, double width) => Math.Sin(Math.PI * Math.Clamp(open, 0, 1)) * Math.Min(72, width * 0.28);

    /// <summary>O balanço que sobra quando o painel para: some em menos de meio segundo.</summary>
    /// <param name="time">De 0 a 1.</param>
    public static double Wobble(double time) => time is <= 0 or >= 1 ? 0 : Math.Exp(-5 * time) * Math.Sin(time * Math.PI * 4) * 16 * (1 - time);

    /// <summary>
    /// Os pontos de duas curvas de Bézier que formam a gota: começo, controles, ponta, controles e fim, de cima para
    /// baixo. A altura cresce com o avanço, e a gota não sai do painel quando o dedo está perto de uma ponta.
    /// </summary>
    public static (double X, double Y)[] Points(double edge, double bulge, double fingerY, double height)
    {
        var reach = Math.Min(height / 2, 70 + (bulge * 1.6));
        var center = Math.Clamp(fingerY, reach, Math.Max(reach, height - reach));
        var tip = edge + bulge;
        return
        [
            (edge, center - reach),
            (edge, center - (reach * 0.45)), (tip, center - (reach * 0.5)), (tip, center),
            (tip, center + (reach * 0.5)), (edge, center + (reach * 0.45)), (edge, center + reach),
        ];
    }
}
// /snippet:control.drawermath
