using ComponentVault.Lib.Resources.Theme;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Documents;

public enum DocPaper { Theme, White, Sepia, Night }

public enum DocFont { Sans, Serif, Mono }

// snippet:control.doclook
/// <summary>Como o documento é mostrado: tamanho, letra, entrelinha e papel. Fica guardado entre uma leitura e outra.</summary>
public sealed record DocLook(double Size = 16, DocFont Font = DocFont.Sans, double Spacing = 1.45, DocPaper Paper = DocPaper.Theme)
{
    public const double MinSize = 12, MaxSize = 28;

    public static DocLook Load() => new(
        Math.Clamp(Preferences.Default.Get("doc.size", 16d), MinSize, MaxSize),
        (DocFont)Math.Clamp(Preferences.Default.Get("doc.font", 0), 0, 2),
        Math.Clamp(Preferences.Default.Get("doc.spacing", 1.45), 1.1, 2),
        (DocPaper)Math.Clamp(Preferences.Default.Get("doc.paper", 0), 0, 3));

    public void Save()
    {
        Preferences.Default.Set("doc.size", Size);
        Preferences.Default.Set("doc.font", (int)Font);
        Preferences.Default.Set("doc.spacing", Spacing);
        Preferences.Default.Set("doc.paper", (int)Paper);
    }

    // A Jakarta tem um arquivo por peso; as letras do sistema engrossam pelo atributo.
    public (string Family, FontAttributes Attributes) Face(bool bold, bool italic) => Font switch
    {
        DocFont.Serif => (DeviceInfo.Platform == DevicePlatform.WinUI ? "Georgia" : "serif", Attributes(bold, italic)),
        DocFont.Mono => ("JetBrainsMono", Attributes(bold, italic)),
        _ => (bold ? "JakartaBold" : "JakartaRegular", Attributes(false, italic)),
    };

    private static FontAttributes Attributes(bool bold, bool italic) =>
        (bold ? FontAttributes.Bold : FontAttributes.None) | (italic ? FontAttributes.Italic : FontAttributes.None);

    /// <summary>
    /// As cores do papel, com as mesmas chaves da paleta do app. Entram em <c>Resources</c> da página: tudo que
    /// usa DynamicResource dentro dela troca de cor sozinho, e o resto do app não muda.
    /// </summary>
    public ResourceDictionary Colors()
    {
        var night = Paper == DocPaper.Night || Paper == DocPaper.Theme && VaultThemeManager.Current == VaultPalette.Dark;
        ResourceDictionary colors = Paper == DocPaper.Theme && VaultThemeManager.Current == VaultPalette.Glass ? new GlassPalette()
            : night ? new DarkPalette() : new LightPalette();
        if (Paper == DocPaper.White) Set(colors, ("Ground", "#FFFFFF"), ("SurfaceAlt", "#F4F1ED"));
        if (Paper == DocPaper.Sepia)
            Set(colors, ("Ground", "#F6E9D2"), ("SurfaceOpaque", "#FBF2E1"), ("SurfaceAlt", "#ECDCC0"), ("Hairline", "#E0CDAB"),
                ("HairlineStrong", "#CDB58D"), ("FieldFill", "#F1E2C6"), ("Ink", "#33241A"), ("InkSecondary", "#665242"), ("SyntaxPlain", "#33241A"),
                ("InfoTint", "#E9E0D2"), ("SuccessTint", "#E3E8CC"), ("WarningTint", "#F8DFB4"), ("DangerTint", "#F5D5C6"));
        return colors;
    }

    private static void Set(ResourceDictionary colors, params (string Key, string Hex)[] values)
    {
        foreach (var (key, hex) in values) colors[key] = Color.FromArgb(hex);
    }
}
// /snippet:control.doclook

// snippet:control.textpiece
/// <summary>
/// Um Label do documento e os trechos que ele mostra. As cores são fixas nos trechos (com DynamicResource em
/// cada Span, trocar o tema travaria a tela) e refeitas de uma vez em <see cref="Paint"/>, que também pinta
/// os resultados da busca.
/// </summary>
public sealed class TextPiece(Label label, VisualElement owner, IReadOnlyList<(string Text, Action<Span, Func<string, Color>> Style)> parts)
{
    private static readonly Color Found = Color.FromArgb("#80FFBA08");
    private static readonly Color Current = Color.FromArgb("#E85D04");

    private readonly double _lineHeight = TakeLineHeight(label);

    public Label Label { get; } = label;

    public string Text { get; } = string.Concat(parts.Select(p => p.Text));

    /// <summary>
    /// Entrelinha para pôr em cada trecho. No Android, a do Label sai de cena: ao trocar o texto de um Label que
    /// já está na tela, as duas se somavam e a linha ficava uma vez e meia mais alta.
    /// </summary>
    public static double TakeLineHeight(Label label)
    {
        var height = label.LineHeight;
        if (DeviceInfo.Platform == DevicePlatform.Android) label.LineHeight = 1; // -1 não desfaz o que já foi para a tela
        return height;
    }

    /// <summary>Onde o termo aparece no texto, sem diferenciar maiúsculas nem acentos.</summary>
    public IReadOnlyList<(int Start, int Length)> Find(string? term) => Find(Text, term);

    public static IReadOnlyList<(int Start, int Length)> Find(string text, string? term)
    {
        var found = new List<(int, int)>();
        if (string.IsNullOrEmpty(term)) return found;
        var compare = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;
        const System.Globalization.CompareOptions Loose = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;
        for (var from = 0; from < text.Length;)
        {
            var at = compare.IndexOf(text.AsSpan(from), term, Loose, out var length);
            if (at < 0 || length == 0) break;
            found.Add((from + at, length));
            from += at + length;
        }
        return found;
    }

    public void Paint(string? term = null, int current = -1)
    {
        Color Resolve(string key) => ThemeColors.ResolveFrom(owner, key, Colors.Gray);

        var marks = Find(term);
        var text = new FormattedString();
        var position = 0;
        foreach (var (part, style) in parts)
        {
            for (var at = 0; at < part.Length;)
            {
                // Corta o trecho nas bordas dos resultados.
                var absolute = position + at;
                var mark = -1;
                var end = part.Length;
                for (var m = 0; m < marks.Count; m++)
                {
                    var (start, length) = marks[m];
                    if (absolute >= start && absolute < start + length) { mark = m; end = Math.Min(end, start + length - position); break; }
                    if (start > absolute) { end = Math.Min(end, start - position); break; }
                }
                var span = new Span { Text = part[at..end] };
                if (_lineHeight > 0) span.LineHeight = _lineHeight;
                style(span, Resolve);
                if (mark >= 0)
                {
                    span.BackgroundColor = mark == current ? Current : Found;
                    if (mark == current) span.TextColor = Colors.White;
                }
                text.Spans.Add(span);
                at = end;
            }
            position += part.Length;
        }
        Label.FormattedText = text;
    }
}
// /snippet:control.textpiece
