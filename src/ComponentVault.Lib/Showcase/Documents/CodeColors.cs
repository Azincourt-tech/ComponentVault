using System.Text.RegularExpressions;

namespace ComponentVault.Lib.Showcase.Documents;

public enum CodeKind { Plain, Keyword, Type, String, Number, Comment, Element, Attribute }

// snippet:control.codecolors
/// <summary>
/// Separa o código em trechos com cor: uma expressão por família de linguagem, sem biblioteca. Não entende
/// o código como um compilador, mas acerta o que os olhos procuram: palavras-chave, textos, números e comentários.
/// </summary>
public static partial class CodeColors
{
    private static readonly HashSet<string> Keywords = [.. (
        "abstract and as async await base bool break byte case catch char class const continue decimal def default del do double elif else enum " +
        "event except export extends finally float for foreach from function get global if import in int interface internal is lambda let long " +
        "namespace new nonlocal not null None object or override pass private protected public raise readonly record ref return sealed self set static " +
        "string struct super switch this throw true false True False try typeof using var virtual void when where while with yield " +
        "SELECT FROM WHERE JOIN LEFT INNER ON GROUP BY ORDER INSERT INTO VALUES UPDATE DELETE AND OR NOT NULL AS LIMIT").Split(' ')];

    public static string Name(string language) => language switch
    {
        "cs" or "csharp" or "c#" => "C#",
        "py" or "python" => "Python",
        "js" or "javascript" => "JavaScript",
        "ts" or "typescript" => "TypeScript",
        "json" => "JSON",
        "xml" => "XML",
        "xaml" => "XAML",
        "html" => "HTML",
        "sql" => "SQL",
        "log" => "Registro",
        "md" or "markdown" => "Markdown",
        "csv" => "CSV",
        "sh" or "bash" => "Terminal",
        "" or "txt" or "text" => "Texto",
        _ => language,
    };

    public static IReadOnlyList<(string Text, CodeKind Kind)> Split(string code, string language)
    {
        var regex = language switch
        {
            "" or "txt" or "text" => null,
            "xml" or "xaml" or "html" => MarkupRegex(),
            "log" => LogRegex(),
            "md" or "markdown" => MarkdownRegex(),
            "csv" or "tsv" => null,
            _ => CodeRegex(),
        };
        if (regex is null) return [(code, CodeKind.Plain)];

        var hash = language is "py" or "python" or "sh" or "bash" or "yaml" or "yml";
        var parts = new List<(string, CodeKind)>();
        var last = 0;
        foreach (Match match in regex.Matches(code))
        {
            var kind = Kind(match, code, hash, language);
            if (kind == CodeKind.Plain) continue;
            if (match.Index > last) parts.Add((code[last..match.Index], CodeKind.Plain));
            parts.Add((match.Value, kind));
            last = match.Index + match.Length;
        }
        if (last < code.Length) parts.Add((code[last..], CodeKind.Plain));
        return parts;
    }

    private static CodeKind Kind(Match match, string code, bool hash, string language)
    {
        if (match.Groups["comment"].Success) return CodeKind.Comment;
        if (match.Groups["hash"].Success) return hash ? CodeKind.Comment : CodeKind.Plain;
        if (match.Groups["string"].Success)
        {
            // No JSON, o texto antes dos dois-pontos é o nome do campo.
            var after = match.Index + match.Length;
            while (after < code.Length && code[after] == ' ') after++;
            return language == "json" && after < code.Length && code[after] == ':' ? CodeKind.Attribute : CodeKind.String;
        }
        if (match.Groups["number"].Success) return CodeKind.Number;
        if (match.Groups["element"].Success) return CodeKind.Element;
        if (match.Groups["attribute"].Success) return CodeKind.Attribute;
        if (match.Groups["word"].Success)
        {
            if (Keywords.Contains(match.Value)) return CodeKind.Keyword;
            return char.IsUpper(match.Value[0]) && match.Value.Any(char.IsLower) ? CodeKind.Type : CodeKind.Plain;
        }
        return CodeKind.Plain;
    }

    [GeneratedRegex("""(?<comment>//[^\n]*|/\*[\s\S]*?\*/)|(?<hash>\#[^\n]*)|(?<string>\"{3}[\s\S]*?\"{3}|[$@f]*"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])*')|(?<number>\b\d[\d_]*(?:\.\d+)?\b)|(?<word>[A-Za-z_]\w*)""", RegexOptions.ExplicitCapture)]
    private static partial Regex CodeRegex();

    [GeneratedRegex("""(?<comment><!--[\s\S]*?-->)|(?<element></?[\w:.\-]+|/?>)|(?<attribute>[\w:.\-]+(?==))|(?<string>"[^"]*")""", RegexOptions.ExplicitCapture)]
    private static partial Regex MarkupRegex();

    // Markdown: títulos, citações, marcadores, ênfase, código e links.
    [GeneratedRegex(@"(?<element>^\#{1,6} [^\n]*)|(?<comment>^>[^\n]*)|(?<string>`[^`\n]+`|^```\w*)|(?<number>^\s*(?:[-*+]|\d+\.)(?= )|\*\*[^*\n]+\*\*)|(?<attribute>!?\[[^\]\n]*\](?:\([^)\n]*\))?)", RegexOptions.Multiline | RegexOptions.ExplicitCapture)]
    private static partial Regex MarkdownRegex();

    // Log: hora apagada, nível em destaque e números de duração.
    [GeneratedRegex(@"(?<comment>^\S*\d{2}:\d{2}:\d{2}\S*)|(?<string>\bINFO\b)|(?<number>\bWARN(?:ING)?\b|\b\d+ ?ms\b)|(?<element>\bERROR\b|\bFATAL\b)|(?<attribute>\bDEBUG\b)", RegexOptions.Multiline | RegexOptions.ExplicitCapture)]
    private static partial Regex LogRegex();
}
// /snippet:control.codecolors
