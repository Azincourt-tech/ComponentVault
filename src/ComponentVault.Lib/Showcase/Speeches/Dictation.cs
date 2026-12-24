using System.Text;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.dictation
/// <summary>
/// O texto de um ditado. "Vírgula" e "ponto final" viram pontuação, a frase começa com maiúscula, e "apaga isso"
/// tira a última fala. Enquanto a pessoa fala, <see cref="Firm"/> já não muda e <see cref="Tentative"/> ainda pode mudar.
/// </summary>
public sealed class Dictation
{
    private static readonly (string[] Said, string Written)[] Marks =
    [
        (["ponto", "de", "interrogacao"], "?"), (["ponto", "de", "exclamacao"], "!"), (["ponto", "e", "virgula"], ";"),
        (["dois", "pontos"], ":"), (["ponto", "final"], "."), (["virgula"], ","), (["reticencias"], "…"),
        (["novo", "paragrafo"], "\n\n"), (["nova", "linha"], "\n"),
        (["abre", "aspas"], "“"), (["fecha", "aspas"], "”"), (["abre", "parenteses"], "("), (["fecha", "parenteses"], ")"),
    ];

    private static readonly string[] EraseLast = ["apaga isso", "apague isso", "apagar isso", "desfaz", "desfazer"];
    private static readonly string[] EraseAll = ["apaga tudo", "apague tudo", "apagar tudo"];

    private string _start = "";                  // o que já estava escrito antes de falar
    private readonly List<string> _pieces = []; // uma por fala, já escrita
    private string[] _hearing = [];
    private int _steady; // quantas palavras do que está sendo ouvido não mudaram desde a última vez

    public string Text => _start + string.Concat(_pieces);
    public bool IsEmpty => Text.Length == 0;

    /// <summary>Há fala para desfazer. O que foi digitado não conta.</summary>
    public bool CanUndo => _pieces.Count > 0;

    /// <summary>O que já não muda: as falas terminadas e o começo da atual.</summary>
    public string Firm => Heard[..FirmLength];

    /// <summary>As últimas palavras, que o reconhecedor ainda pode trocar.</summary>
    public string Tentative => Heard[FirmLength..];

    private string Heard => Text + Write(Text, string.Join(' ', _hearing));

    private int FirmLength
    {
        get
        {
            // "Ponto de" ainda não é nada; com "interrogação" no fim, vira "?". Só é firme o que os dois textos têm em comum.
            var steady = Text + Write(Text, string.Join(' ', _hearing[.._steady]));
            return steady.AsSpan().CommonPrefixLength(Heard);
        }
    }

    /// <summary>Texto provisório: sempre a fala inteira até agora, e não só o pedaço novo.</summary>
    public void Hear(string partial)
    {
        var words = partial.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var same = 0;
        while (same < words.Length && same < _hearing.Length && words[same] == _hearing[same]) same++;
        // A última palavra costuma chegar pela metade: ela só firma quando vem outra depois.
        (_hearing, _steady) = (words, Math.Min(same, Math.Max(0, words.Length - 1)));
    }

    /// <summary>A fala terminou. Devolve falso quando era uma ordem, e não texto.</summary>
    public bool Settle(string spoken)
    {
        (_hearing, _steady) = ([], 0);
        var order = string.Join(' ', SpokenWords.Split(spoken).Select(SpokenWords.Fold));
        if (order.Length == 0) return false;
        if (EraseAll.Contains(order)) { Clear(); return false; }
        if (EraseLast.Contains(order)) { Undo(); return false; }
        _pieces.Add(Write(Text, spoken));
        return true;
    }

    /// <summary>Continua um texto que a pessoa pode ter corrigido à mão desde a última fala.</summary>
    public void Continue(string text)
    {
        Forget();
        if (text == Text) return;
        _pieces.Clear();
        _start = text;
    }

    public void Undo()
    {
        if (_pieces.Count > 0) _pieces.RemoveAt(_pieces.Count - 1);
    }

    /// <summary>Desistir no meio: some o que ainda era provisório.</summary>
    public void Forget() => (_hearing, _steady) = ([], 0);

    public void Clear()
    {
        _start = "";
        _pieces.Clear();
        Forget();
    }

    /// <summary>Como a fala fica escrita depois do que já existe: espaço, maiúscula e pontuação.</summary>
    public static string Write(string before, string spoken)
    {
        var words = spoken.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var folded = words.Select(word => SpokenWords.Fold(word).Trim(',', '.')).ToArray();
        var text = new StringBuilder(before);
        for (var i = 0; i < words.Length;)
        {
            // "A palavra vírgula" escreve vírgula por extenso.
            var literal = i > 0 && folded[i - 1] == "palavra";
            var mark = literal ? default : Marks.FirstOrDefault(m => folded.AsSpan(i).StartsWith(m.Said));
            if (mark.Said is null) Append(text, words[i++]);
            else
            {
                if (mark.Written is "“" or "(") Append(text, mark.Written);
                else text.Append(mark.Written);
                i += mark.Said.Length;
            }
        }

        return text.ToString()[before.Length..];
    }

    private static void Append(StringBuilder text, string word)
    {
        var last = text.Length == 0 ? '\n' : text[^1];
        if (last is not ('\n' or '“' or '(') && word[0] is not (',' or '.' or ';' or ':' or '!' or '?' or '…')) text.Append(' ');

        // Maiúscula no começo e depois de ponto, mesmo com aspas no meio.
        var at = text.Length - 1;
        while (at >= 0 && text[at] is ' ' or '“' or '(') at--;
        var starts = at < 0 || text[at] is '\n' or '.' or '!' or '?';
        text.Append(starts ? char.ToUpper(word[0]) + word[1..] : word);
    }
}
// /snippet:control.dictation
