namespace ComponentVault.Lib.Controls;

// snippet:control.ambientscene
/// <summary>
/// O caminho das manchas de luz, sem MAUI. O fundo desenha com esta conta, e o teste de contraste a percorre inteira
/// para saber o fundo mais claro que pode aparecer atrás de um texto.
/// </summary>
public static class AmbientScene
{
    /// <summary>Uma mancha: a área dela na página e o seu passeio.</summary>
    /// <param name="X">Lugar na horizontal, como fração do espaço que sobra ao lado dela.</param>
    /// <param name="Y">O mesmo, na vertical.</param>
    /// <param name="Width">Largura, como fração da página.</param>
    /// <param name="Height">Altura, como fração da página.</param>
    /// <param name="Fx">Voltas no eixo X por ciclo. Inteiras, para o fim encontrar o começo.</param>
    /// <param name="Fy">Voltas no eixo Y por ciclo.</param>
    /// <param name="Phase">Defasagem, para as manchas não andarem juntas.</param>
    /// <param name="Spin">Sentido e velocidade do giro (voltas por ciclo).</param>
    /// <param name="Pull">Que parte da distância até o toque ela vence (<see cref="AmbientPull"/>).</param>
    public sealed record Blob(double X, double Y, double Width, double Height, int Fx, int Fy, double Phase, int Spin, double Pull);

    /// <summary>Onde a mancha está: deslocamento do meio, escala antes do giro e giro em graus.</summary>
    public readonly record struct Pose(double X, double Y, double ScaleX, double ScaleY, double Rotation);

    /// <summary>Quanto a luz pode pender para o toque, em fração do lado menor da página.</summary>
    /// <remarks>Mais que isto junta as manchas embaixo do dedo e clareia o fundo atrás do texto.</remarks>
    public const double Reach = 0.17;

    /// <summary>Amplitude do movimento no Vidro.</summary>
    public const double GlassMotion = 1;

    /// <summary>No Claro e no Escuro, mais contida, para não disputar atenção com o conteúdo.</summary>
    public const double MetalMotion = 0.65;

    public static IReadOnlyList<Blob> Blobs { get; } =
    [
        new(-0.2, -0.25, 0.9, 0.8, 1, 2, 0.0, 1, 0.18),
        new(1.2, 0.2, 0.75, 0.7, 2, 1, 2.1, -1, 0.22),
        new(0.3, 1.25, 0.95, 0.75, 1, 3, 4.2, 1, 0.18),
        // Quarta mancha, menor, que atravessa o meio e mistura as outras.
        new(0.55, 0.45, 0.6, 0.55, 3, 2, 1.0, -1, 0.4),
    ];

    /// <summary>Meio da mancha parada, numa página deste tamanho.</summary>
    public static (double X, double Y) Center(Blob blob, double width, double height) =>
        ((width * (1 - blob.Width) * blob.X) + (width * blob.Width / 2), (height * (1 - blob.Height) * blob.Y) + (height * blob.Height / 2));

    /// <param name="time">Ponto do ciclo, de 0 a 1.</param>
    /// <param name="intensity">Amplitude do movimento: <see cref="GlassMotion"/> ou <see cref="MetalMotion"/>.</param>
    public static Pose At(Blob blob, double time, double width, double height, double intensity)
    {
        var angle = time * Math.PI * 2;
        var p = blob.Phase;
        // Escalas fora de fase em X e Y: a mancha "respira" e se alonga como uma gota.
        return new(
            Math.Sin((angle * blob.Fx) + p) * width * 0.16 * intensity,
            Math.Cos((angle * blob.Fy) + (p * 1.3)) * height * 0.14 * intensity,
            1 + (Math.Sin((angle * 2) + p) * 0.22 * intensity),
            1 + (Math.Cos((angle * 3) + (p * 0.7)) * 0.18 * intensity),
            ((time * 360 * blob.Spin) + (p * 57.3)) % 360);
    }
}
// /snippet:control.ambientscene
