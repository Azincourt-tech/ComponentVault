namespace ComponentVault.Lib.Showcase.Lotties;

// snippet:lottie.clock
/// <summary>O que fazer quando o trecho acaba.</summary>
public enum LottieRepeat { Once, Loop, PingPong }

/// <summary>
/// Em que segundo da animação a tela está. Recebe o tempo que passou de verdade, e não uma contagem de quadros:
/// se um quadro atrasa, a animação pula, mas não fica lenta. Velocidade negativa toca de trás para a frente.
/// </summary>
public sealed class LottieClock
{
    private int _way = 1; // no vai e volta, para que lado está indo

    public double From { get; private set; }
    public double To { get; private set; }
    public double Position { get; private set; }
    public double Speed { get; set; } = 1;
    public LottieRepeat Repeat { get; set; } = LottieRepeat.Loop;

    /// <summary>Chegou ao fim e não há o que repetir.</summary>
    public bool IsEnded => Repeat == LottieRepeat.Once && (Speed < 0 ? Position <= From : Position >= To);

    /// <summary>De 0 a 1, dentro do trecho.</summary>
    public double Progress
    {
        get => To > From ? (Position - From) / (To - From) : 0;
        set => Position = From + Math.Clamp(value, 0, 1) * (To - From);
    }

    /// <summary>Escolhe o trecho e volta ao começo dele (ou ao fim, se a velocidade for negativa).</summary>
    public void Play(double from, double to)
    {
        (From, To) = (from, Math.Max(from, to));
        Restart();
    }

    public void Restart()
    {
        _way = 1;
        Position = Speed < 0 ? To : From;
    }

    public void Advance(double seconds)
    {
        var length = To - From;
        if (length <= 0 || Speed == 0) return;

        var next = Position + seconds * Speed * (Repeat == LottieRepeat.PingPong ? _way : 1);
        switch (Repeat)
        {
            case LottieRepeat.Once:
                Position = Math.Clamp(next, From, To);
                break;
            case LottieRepeat.Loop:
                Position = From + Wrap(next - From, length);
                break;
            default:
                // Ida e volta é um percurso de duas vezes o trecho, dobrado ao meio.
                if (next >= From && next <= To) { Position = next; break; }
                var ahead = Speed * _way > 0;
                var folded = Wrap(ahead ? next - From : To - next, 2 * length);
                if (folded > length)
                {
                    _way = -_way;
                    folded = 2 * length - folded;
                }
                Position = ahead ? From + folded : To - folded;
                break;
        }
    }

    private static double Wrap(double value, double length) => value - Math.Floor(value / length) * length;
}
// /snippet:lottie.clock
