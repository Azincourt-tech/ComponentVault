using System.Text.Json;
using System.Text.RegularExpressions;

namespace ComponentVault.Core.Services.Updates;

/// <param name="Size">Em bytes.</param>
public sealed record ReleaseFile(string Name, Uri Address, long Size);

/// <summary>Uma versão publicada no GitHub, lida da resposta da API de Releases.</summary>
/// <param name="Changes">O que mudou, uma frase por item, sem marcação.</param>
public sealed partial record AppRelease(Version Version, Uri Page, DateTimeOffset? PublishedAt, IReadOnlyList<string> Changes, IReadOnlyList<ReleaseFile> Files)
{
    /// <summary>A lista dos SHA-256, que o CI do Release gera junto com os arquivos.</summary>
    public const string SumsName = "SHA256SUMS.txt";

    public ReleaseFile? Find(string? name) => name is null ? null : Files.FirstOrDefault(f => f.Name == name);

    /// <summary>Nulo quando a etiqueta não é uma versão (vX.Y.Z). Um texto que não é a resposta da API lança <see cref="JsonException"/>.</summary>
    public static AppRelease? Read(string json)
    {
        try
        {
            return ReadFields(json);
        }
        catch (Exception error) when (error is KeyNotFoundException or InvalidOperationException or FormatException or ArgumentException)
        {
            throw new JsonException("Falta um campo do Release.", error);
        }
    }

    private static AppRelease? ReadFields(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("tag_name", out var tag)) throw new JsonException("Não é um Release.");
        if (ReadVersion(tag.GetString()) is not { } version) return null;

        return new AppRelease(
            version,
            new Uri(root.GetProperty("html_url").GetString()!),
            root.TryGetProperty("published_at", out var at) && at.TryGetDateTimeOffset(out var published) ? published : null,
            ReadChanges(root.TryGetProperty("body", out var body) ? body.GetString() : null),
            [.. root.GetProperty("assets").EnumerateArray().Select(a => new ReleaseFile(
                a.GetProperty("name").GetString()!, new Uri(a.GetProperty("browser_download_url").GetString()!), a.GetProperty("size").GetInt64()))]);
    }

    /// <summary>Lê "0.2.0" ou "v0.2.0". Sempre três números: com dois ou quatro, a comparação daria errado.</summary>
    public static Version? ReadVersion(string? text) =>
        VersionPattern().Match(text ?? "") is { Success: true } match && Version.TryParse(match.Groups[1].Value, out var version) ? version : null;

    /// <summary>
    /// Os itens da seção "O que mudou" do texto do Release (.github/release-notes.md). O resto dele é para quem lê a
    /// página: qual arquivo baixar e como instalar.
    /// </summary>
    public static IReadOnlyList<string> ReadChanges(string? body)
    {
        var items = new List<string>();
        var inside = false;
        foreach (var raw in (body ?? "").ReplaceLineEndings("\n").Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('#'))
            {
                if (inside) break;
                inside = line.TrimStart('#').TrimStart().StartsWith("O que mudou", StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (!inside || line.Length == 0) continue;

            var isItem = line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal);
            var text = Plain(isItem ? line[2..].Trim() : line);
            // Uma linha recuada continua o item de cima.
            if (!isItem && items.Count > 0 && raw.StartsWith(' ')) items[^1] += " " + text;
            else items.Add(text);
        }
        return items;
    }

    private static string Plain(string markdown) => LinkPattern().Replace(markdown, "$1").Replace("**", "").Replace("`", "");

    [GeneratedRegex(@"^v?(\d{1,5}\.\d{1,5}\.\d{1,5})$")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")]
    private static partial Regex LinkPattern();
}
