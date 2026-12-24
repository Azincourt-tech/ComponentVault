using System.ComponentModel;
using System.Globalization;

namespace ComponentVault.Lib.Controls;

// snippet:control.textmask
/// <summary>
/// Máscara de texto que se refaz a cada tecla, sem depender do MAUI. No desenho, <c>0</c> é um número,
/// <c>A</c> uma letra e <c>*</c> os dois; o resto é pontuação, que só aparece quando há algo depois
/// dela. Assim o apagar nunca fica preso num ponto, e colar com ou sem pontuação dá no mesmo.
/// </summary>
[TypeConverter(typeof(TextMaskConverter))]
public sealed class TextMask
{
    public static readonly TextMask Cpf = new("000.000.000-00");
    public static readonly TextMask Cep = new("00000-000");
    public static readonly TextMask Date = new("00/00/0000");
    public static readonly TextMask Expiry = new("00/00");

    /// <summary>Fixo ou celular: o 9 depois do DDD já muda o desenho, sem o hífen pular no último número.</summary>
    public static readonly TextMask Phone = new(
        typed => typed.Length > 2 && typed[2] == '9' ? "(00) 00000-0000" : "(00) 0000-0000",
        prepare: DropCountryCode);

    /// <summary>Um campo só para os dois documentos: vira CNPJ no 12º número ou na primeira letra.</summary>
    public static readonly TextMask CpfOrCnpj = new(
        typed => typed.Length > 11 || typed.Any(char.IsLetter) ? "**.***.***/****-00" : "000.000.000-00", letters: true);

    /// <summary>Cartão: grupos de quatro; no American Express, 4-6-5.</summary>
    public static readonly TextMask Card = new(
        typed => typed.StartsWith("34") || typed.StartsWith("37") ? "0000 000000 00000" : "0000 0000 0000 0000");

    private readonly Func<string, string> _choose;
    private readonly Func<string, string> _prepare;
    private readonly bool _letters;

    public TextMask(string pattern) : this(_ => pattern, pattern.Any(c => c is 'A' or '*')) { }

    /// <param name="choose">Escolhe o desenho pelo que já foi digitado (só letras e números).</param>
    /// <param name="letters">Se as letras contam. Quando não, elas são ignoradas.</param>
    /// <param name="prepare">Acerta o que foi colado, antes de escolher o desenho.</param>
    public TextMask(Func<string, string> choose, bool letters = false, Func<string, string>? prepare = null) =>
        (_choose, _letters, _prepare) = (choose, letters, prepare ?? (typed => typed));

    /// <summary>Só o que a pessoa digitou, sem a pontuação.</summary>
    public string Clean(string? text) => _prepare(Typed(text));

    public string Apply(string? text) => Fill(Clean(text)).Text;

    public bool IsComplete(string? text) => Apply(text).Length == _choose(Clean(text)).Length;

    /// <summary>
    /// O texto com a máscara e onde fica o cursor, comparando o campo antes e depois da tecla. Sem isso,
    /// corrigir um número no meio jogaria o cursor para o fim.
    /// </summary>
    public (string Text, int Cursor) Edit(string? before, string? after)
    {
        (before, after) = (before ?? "", after ?? "");
        var limit = Math.Min(before.Length, after.Length);
        var start = 0;
        while (start < limit && before[start] == after[start]) start++;
        var end = 0;
        while (end < limit - start && before[^(end + 1)] == after[^(end + 1)]) end++;

        // Quantos caracteres digitados estão antes do cursor: esse número não muda com a pontuação.
        var typedBefore = Typed(after[..^end]).Length - (Typed(after).Length - Clean(after).Length);
        var (text, ends) = Fill(Clean(after));
        return (text, typedBefore <= 0 ? 0 : typedBefore >= ends.Count ? text.Length : ends[typedBefore - 1]);
    }

    private string Typed(string? text) => new([.. (text ?? "")
        .Where(c => char.IsAsciiDigit(c) || (_letters && char.IsAsciiLetter(c)))
        .Select(char.ToUpperInvariant)]);

    // Devolve também a posição logo depois de cada caractere digitado.
    private (string Text, List<int> Ends) Fill(string typed)
    {
        var text = new System.Text.StringBuilder();
        var ends = new List<int>();
        var pending = "";
        var next = 0;
        foreach (var slot in _choose(typed))
        {
            if (slot is not ('0' or 'A' or '*')) { pending += slot; continue; }
            while (next < typed.Length && !Fits(slot, typed[next])) next++;
            if (next == typed.Length) break;
            text.Append(pending).Append(typed[next++]);
            ends.Add(text.Length);
            pending = "";
        }
        return (text.ToString(), ends);
    }

    private static bool Fits(char slot, char c) =>
        slot switch { '0' => char.IsAsciiDigit(c), 'A' => char.IsAsciiLetter(c), _ => char.IsAsciiLetterOrDigit(c) };

    // "+55 11 98765-4321" e "011 98765-4321", como vêm da agenda.
    private static string DropCountryCode(string typed)
    {
        if (typed.Length > 11 && typed.StartsWith("55")) typed = typed[2..];
        return typed.StartsWith('0') ? typed[1..] : typed;
    }
}

/// <summary>No XAML, <c>Mask="Cpf"</c> usa a máscara pronta e <c>Mask="AAA-0*00"</c> cria uma.</summary>
public sealed class TextMaskConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => value switch
    {
        nameof(TextMask.Cpf) => TextMask.Cpf,
        nameof(TextMask.Cep) => TextMask.Cep,
        nameof(TextMask.Date) => TextMask.Date,
        nameof(TextMask.Expiry) => TextMask.Expiry,
        nameof(TextMask.Phone) => TextMask.Phone,
        nameof(TextMask.CpfOrCnpj) => TextMask.CpfOrCnpj,
        nameof(TextMask.Card) => TextMask.Card,
        string pattern when pattern.Length > 0 => new TextMask(pattern),
        _ => null,
    };
}
// /snippet:control.textmask
