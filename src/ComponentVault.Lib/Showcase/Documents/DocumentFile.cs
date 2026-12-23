using System.Text;
using MauiIcons.Fluent;
using Path = System.IO.Path;

namespace ComponentVault.Lib.Showcase.Documents;

public enum DocumentKind { Text, Markdown, Word, Code, Log, Json, Table, Pdf, Image, Other }

// snippet:control.documentfile
/// <summary>Um arquivo pronto para mostrar: descobre o tipo, lê o conteúdo e resume o que há dentro.</summary>
public sealed class DocumentFile
{
    private const int MaxText = 2_000_000; // acima disso, só o começo: um log de 1 GB não pode travar o app

    private static readonly HashSet<string> CodeTypes = ["cs", "py", "js", "ts", "xml", "xaml", "html", "css", "sql", "sh", "yaml", "yml", "java", "kt", "swift", "c", "cpp", "h", "go", "rs"];

    public required string FilePath { get; init; }

    public required DocumentKind Kind { get; init; }

    public string Name => Path.GetFileName(FilePath);

    public string Extension => Path.GetExtension(FilePath).TrimStart('.').ToLowerInvariant();

    public long Size { get; private init; }

    public string Text { get; private init; } = "";

    /// <summary>O arquivo passou do limite e só o começo foi lido.</summary>
    public bool Truncated { get; private init; }

    /// <summary>Preenchido no Markdown e no Word.</summary>
    public IReadOnlyList<DocBlock> Blocks { get; private init; } = [];

    public static async Task<DocumentFile> OpenAsync(string path)
    {
        var extension = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        var size = new FileInfo(path).Length;
        var kind = extension switch
        {
            "md" or "markdown" => DocumentKind.Markdown,
            "docx" => DocumentKind.Word,
            "json" => DocumentKind.Json,
            "csv" or "tsv" => DocumentKind.Table,
            "log" => DocumentKind.Log,
            "pdf" => DocumentKind.Pdf,
            "png" or "jpg" or "jpeg" or "gif" or "webp" or "bmp" => DocumentKind.Image,
            _ when CodeTypes.Contains(extension) => DocumentKind.Code,
            _ => DocumentKind.Text,
        };
        if (kind is DocumentKind.Pdf or DocumentKind.Image) return new DocumentFile { FilePath = path, Kind = kind, Size = size };

        return await Task.Run(() =>
        {
            if (kind == DocumentKind.Word)
            {
                using var word = File.OpenRead(path);
                var blocks = WordReader.Read(word);
                return new DocumentFile { FilePath = path, Kind = kind, Size = size, Blocks = blocks, Text = DocText.Plain(blocks) };
            }

            var bytes = new byte[Math.Min(size, MaxText)];
            using (var file = File.OpenRead(path)) file.ReadExactly(bytes);
            if (Decode(bytes) is not { } text) return new DocumentFile { FilePath = path, Kind = DocumentKind.Other, Size = size };
            return new DocumentFile
            {
                FilePath = path,
                Kind = kind,
                Size = size,
                Text = text,
                Truncated = size > MaxText,
                Blocks = kind == DocumentKind.Markdown ? MarkdownReader.Read(text) : [],
            };
        });
    }

    // UTF-8 (com ou sem marca) ou UTF-16; o que não for UTF-8 válido vem de programa antigo, em Latin-1.
    // Um byte zero no começo diz que não é texto.
    private static string? Decode(byte[] bytes)
    {
        if (bytes is [0xFF, 0xFE, ..]) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes is [0xFE, 0xFF, ..]) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.AsSpan(0, Math.Min(bytes.Length, 4096)).Contains((byte)0)) return null;
        var start = bytes is [0xEF, 0xBB, 0xBF, ..] ? 3 : 0;
        // O corte no limite pode partir uma letra acentuada ao meio: até 3 bytes do fim são deixados de lado.
        var end = bytes.Length;
        if (bytes.Length == MaxText) while (end > start && bytes.Length - end < 3 && (bytes[end - 1] & 0x80) != 0) end--;
        try { return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes, start, end - start); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes); }
    }

    public string TypeName => Kind switch
    {
        DocumentKind.Markdown => "Markdown",
        DocumentKind.Word => "Word",
        DocumentKind.Json => "JSON",
        DocumentKind.Table => "Planilha",
        DocumentKind.Log => "Registro",
        DocumentKind.Pdf => "PDF",
        DocumentKind.Image => "Imagem",
        DocumentKind.Code => CodeColors.Name(Extension),
        DocumentKind.Text => "Texto",
        _ => Extension.Length > 0 ? Extension.ToUpperInvariant() : "Arquivo",
    };

    public FluentIcons Icon => Kind switch
    {
        DocumentKind.Markdown => FluentIcons.Markdown20,
        DocumentKind.Json => FluentIcons.Braces24,
        DocumentKind.Table => FluentIcons.DocumentTable24,
        DocumentKind.Log => FluentIcons.ClipboardTextLtr24,
        DocumentKind.Pdf => FluentIcons.DocumentPdf24,
        DocumentKind.Image => FluentIcons.Image24,
        DocumentKind.Code => FluentIcons.Code24,
        DocumentKind.Other => FluentIcons.Document24,
        _ => FluentIcons.DocumentText24,
    };

    /// <summary>O que ajuda a decidir se vale abrir: tempo de leitura, linhas ou colunas, e o tamanho.</summary>
    public string Details
    {
        get
        {
            var inside = Kind switch
            {
                DocumentKind.Text or DocumentKind.Markdown or DocumentKind.Word => $"{DocText.ReadingMinutes(Text)} min de leitura",
                DocumentKind.Code or DocumentKind.Log or DocumentKind.Json => Count(Text.TrimEnd().Split('\n').Length, "linha"),
                DocumentKind.Table when CsvReader.Read(Text) is { Count: > 0 } rows => $"{Count(rows.Count - 1, "linha")}, {Count(rows[0].Count, "coluna")}",
                _ => null,
            };
            return inside is null ? $"{TypeName} · {SizeText}" : $"{TypeName} · {inside} · {SizeText}";
        }
    }

    private static string Count(int n, string name) => n == 1 ? $"1 {name}" : $"{n} {name}s";

    private string SizeText => Size switch
    {
        < 1024 => $"{Size} B",
        < 1024 * 1024 => $"{Size / 1024d:0.#} KB",
        _ => $"{Size / 1024d / 1024:0.#} MB",
    };
}
// /snippet:control.documentfile
