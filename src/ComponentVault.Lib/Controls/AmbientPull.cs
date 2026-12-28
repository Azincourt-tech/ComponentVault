namespace ComponentVault.Lib.Controls;

// snippet:control.ambientpull
/// <summary>
/// Quanto uma mancha de luz pende para o dedo ou o ponteiro. Só a conta, sem MAUI: o fundo chama
/// <see cref="Step"/> a cada quadro que já ia desenhar, e a reação não custa nenhum quadro a mais.
/// </summary>
/// <param name="strength">Que parte da distância ela vence, de 0 a 1. As maiores andam menos, e isso dá profundidade.</param>
public sealed class AmbientPull(double strength)
{
    /// <summary>Tempo, em segundos, para vencer uns dois terços do caminho até o toque.</summary>
    public const double Approach = 0.35;

    /// <summary>E para voltar depois dele: mais devagar, como quem se solta.</summary>
    public const double Release = 0.9;

    public double X { get; private set; }

    public double Y { get; private set; }

    /// <summary>Um quadro a mais.</summary>
    /// <param name="seconds">Tempo desde o quadro anterior.</param>
    /// <param name="touch">Onde está o dedo ou o ponteiro; nulo sem nenhum dos dois.</param>
    /// <param name="centerX">Onde o meio da mancha estaria sem a inclinação.</param>
    /// <param name="centerY">O mesmo, na vertical.</param>
    /// <param name="limit">O máximo que ela se afasta do próprio caminho.</param>
    public void Step(double seconds, (double X, double Y)? touch, double centerX, double centerY, double limit)
    {
        var (targetX, targetY) = (0d, 0d);
        if (touch is { } at && limit > 0)
        {
            var (dx, dy) = (at.X - centerX, at.Y - centerY);
            var distance = Math.Sqrt((dx * dx) + (dy * dy));
            if (distance > 0.5)
            {
                // De perto, segue; de longe, encosta no limite sem bater nele. E nunca passa do toque.
                var reach = limit * (1 - Math.Exp(-distance * strength / limit));
                (targetX, targetY) = (dx / distance * reach, dy / distance * reach);
            }
        }

        // Aproximação exponencial pelo tempo, e não por quadro: 30 ou 60 por segundo dão o mesmo movimento.
        var follow = 1 - Math.Exp(-Math.Max(seconds, 0) / (touch is null ? Release : Approach));
        X += (targetX - X) * follow;
        Y += (targetY - Y) * follow;
    }

    /// <summary>De volta ao próprio caminho, na hora.</summary>
    public void Reset() => X = Y = 0;
}

/// <summary>
/// Que cor da paleta cada mancha usa, para cada seção ter a sua luz. As cores são sempre as três da paleta: muda
/// quem fica com qual, e o contraste do texto por cima continua o mesmo.
/// </summary>
public static class AmbientTones
{
    // Na ordem das manchas: a do alto, a da direita, a de baixo e a do meio, que mistura as outras.
    private static readonly string[] s_tones = ["TRBT", "BTRB", "RTBR", "BRTR", "RBTB", "TBRB", "BRRT", "RTTB"];

    private const string Default = "BTRT";

    public static int Count => s_tones.Length;

    /// <summary>Chave do pincel da mancha. Tom negativo é o do app, sem seção.</summary>
    public static string BrushKey(int tone, int blob) => (tone < 0 ? Default : s_tones[tone % s_tones.Length])[blob] switch
    {
        'B' => "AmbientBlue",
        'T' => "AmbientTeal",
        _ => "AmbientRose",
    };

    /// <summary>Em que ponto do ciclo a luz começa, de 0 a 1: duas seções não abrem com as manchas no mesmo lugar.</summary>
    public static double Start(int tone) => tone < 0 ? 0 : (tone % s_tones.Length + 0.5) / s_tones.Length;
}
// /snippet:control.ambientpull
