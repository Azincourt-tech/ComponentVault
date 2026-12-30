namespace ComponentVault.Lib.Showcase.ColorPickers;

/// <summary>O nome de uma cor, para quem não a vê. Um código como #E85D04 não diz nada em voz alta.</summary>
public static class ColorWords
{
    // Onde cada nome termina, em graus do círculo de cores.
    private static readonly (double Until, string Name)[] s_hues =
        [(14, "vermelho"), (42, "laranja"), (68, "amarelo"), (160, "verde"), (195, "verde-água"), (250, "azul"), (290, "roxo"), (340, "rosa"), (360, "vermelho")];

    /// <summary>Matiz, saturação e brilho, de 0 a 1.</summary>
    public static string Name(double hue, double saturation, double value)
    {
        if (value < 0.12) return "preto";
        if (saturation < 0.1) return value switch { > 0.95 => "branco", > 0.7 => "cinza claro", < 0.35 => "cinza escuro", _ => "cinza" };
        var name = s_hues.First(h => hue * 360 <= h.Until).Name;
        if (value < 0.5) return $"{name} escuro";
        return saturation < 0.45 ? $"{name} claro" : name;
    }
}
