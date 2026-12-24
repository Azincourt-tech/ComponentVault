namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.touchmath
/// <summary>Contas dos controles de toque, sem MAUI, para testar sem tela.</summary>
public static class TouchMath
{
    /// <summary>
    /// Para onde o cartão inclina com o dedo num ponto: o canto tocado afunda, como numa placa apoiada no centro.
    /// Fora do cartão vale a borda.
    /// </summary>
    public static (double RotationX, double RotationY) Tilt(double x, double y, double width, double height, double max)
    {
        if (width <= 0 || height <= 0) return (0, 0);
        var (fx, fy) = (Math.Clamp(x / width, 0, 1) * 2 - 1, Math.Clamp(y / height, 0, 1) * 2 - 1);
        // O zero negativo apareceria como "-0" num texto.
        return (-fy * max + 0.0, fx * max + 0.0);
    }

    /// <summary>O raio que cobre o retângulo inteiro a partir do ponto tocado: a distância até o canto mais longe.</summary>
    public static double Reach(double x, double y, double width, double height)
    {
        var (dx, dy) = (Math.Max(Math.Abs(x), Math.Abs(width - x)), Math.Max(Math.Abs(y), Math.Abs(height - y)));
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>
/// O ritmo de quem segura o + ou o −: uma pausa antes de repetir (um toque comum não vira dois), depois
/// passos cada vez mais rápidos e, no fim, maiores.
/// </summary>
public static class HoldPace
{
    public const int FirstWait = 400;
    private const int Slowest = 180;
    private const int Fastest = 45;

    /// <summary>Quanto esperar antes da repetição de número <paramref name="repeat"/> (a primeira é 0).</summary>
    public static int Wait(int repeat) => repeat <= 0 ? FirstWait : (int)Math.Max(Fastest, Slowest * Math.Pow(0.88, repeat - 1));

    /// <summary>De quanto em quanto a repetição anda. Só acelera quando cai num número redondo, para o valor não ficar quebrado.</summary>
    public static int Step(int repeat, int value) => repeat switch
    {
        >= 40 when value % 10 == 0 => 10,
        >= 20 when value % 5 == 0 => 5,
        _ => 1,
    };
}
// /snippet:control.touchmath
