namespace ComponentVault.Lib.Theming;

/// <summary>
/// O <c>LineHeight</c> do MAUI quer dizer uma coisa em cada sistema: no Windows, é múltiplo do tamanho da letra; no
/// Android, da altura natural da linha, que na Plus Jakarta já é 1,26 vez a letra. O mesmo 1,45 dava 1,45 num e 1,83
/// no outro. Aqui o Android passa a seguir o Windows, inclusive no limite: a linha nunca fica menor que a natural.
/// </summary>
public static class LineSpacing
{
#if ANDROID
    private static readonly Dictionary<string, float> Natural = [];

    internal static void Register()
    {
        Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping(nameof(ILabel.LineHeight), (handler, label) => Apply(handler.PlatformView, label));
        Microsoft.Maui.Handlers.LabelHandler.Mapper.AppendToMapping(nameof(ITextStyle.Font), (handler, label) => Apply(handler.PlatformView, label));
    }

    private static void Apply(Android.Widget.TextView view, ILabel label)
    {
        if (label.LineHeight < 0) return;
        view.SetLineSpacing(0, (float)Multiplier(label.LineHeight, Measure(view.Typeface, label.Font.Family)));
    }

    // Medir pede duas idas ao Java, e há poucas letras no app: uma vez para cada.
    private static float Measure(Android.Graphics.Typeface? typeface, string? family)
    {
        family ??= "";
        if (Natural.TryGetValue(family, out var known)) return known;
        using var paint = new Android.Text.TextPaint { TextSize = 1000 };
        paint.SetTypeface(typeface);
        using var metrics = paint.GetFontMetrics();
        return Natural[family] = metrics is null ? 1 : (metrics.Descent - metrics.Ascent) / 1000;
    }

    private static double Multiplier(double lineHeight, double natural) => Math.Max(1, lineHeight / natural);

    /// <summary>A entrelinha para um <see cref="Span"/>, que não passa pelo <see cref="Label"/>.</summary>
    public static double ForSpan(double lineHeight, string? family)
    {
        if (lineHeight < 0) return lineHeight;
        if (!Natural.TryGetValue(family ?? "", out var natural))
        {
            var fonts = IPlatformApplication.Current?.Services.GetService<IFontManager>();
            natural = Measure(fonts?.GetTypeface(Microsoft.Maui.Font.OfSize(family, 14)), family);
        }
        return Multiplier(lineHeight, natural);
    }
#else
    internal static void Register()
    {
    }

    /// <summary>No Windows, já é o que o MAUI faz.</summary>
    public static double ForSpan(double lineHeight, string? family) => lineHeight;
#endif
}
