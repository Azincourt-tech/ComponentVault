namespace ComponentVault.Lib.Theming;

/// <summary>
/// Vibração curta nos momentos que mudam o estado de um gesto: a opção da roda que encaixa, a linha
/// que passou do limite e vai confirmar ao soltar, o segurar que chegou ao fim. Só onde o dedo não
/// vê o resultado na hora; botão comum não vibra. No Windows não há motor de vibração e nada acontece.
/// </summary>
public static class Haptics
{
    /// <summary>Toque leve: encaixe, passagem de limite.</summary>
    public static void Tick() => Perform(HapticFeedbackType.Click);

    /// <summary>Toque mais firme: uma ação confirmada.</summary>
    public static void Confirm() => Perform(HapticFeedbackType.LongPress);

    private static void Perform(HapticFeedbackType type)
    {
        try
        {
            if (HapticFeedback.Default.IsSupported) HapticFeedback.Default.Perform(type);
        }
        catch
        {
            // Sem permissão ou sem motor: o gesto funciona igual, só sem vibrar.
        }
    }
}
