using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ComponentVault.Lib.Showcase.Lotties;

// snippet:lottie.file
/// <summary>Um trecho com nome dentro do arquivo, em segundos.</summary>
public sealed record LottieMarker(string Name, double Start, double End);

/// <summary>
/// O que o arquivo diz de si. O Skottie informa a duração e o tamanho, mas não lê os marcadores: eles saem do JSON.
/// </summary>
public sealed record LottieFile(string Json, double Width, double Height, double Fps, double Duration, int Layers, IReadOnlyList<LottieMarker> Markers)
{
    private const int MaxBytes = 20 * 1024 * 1024;

    /// <summary>Lê um .json ou um .lottie, que é um zip com o JSON dentro.</summary>
    public static async Task<LottieFile> ReadAsync(Stream stream)
    {
        using var copy = new MemoryStream();
        var buffer = new byte[81920];
        for (int read; (read = await stream.ReadAsync(buffer)) > 0;)
        {
            if (copy.Length + read > MaxBytes) throw new InvalidDataException("O arquivo passa de 20 MB.");
            copy.Write(buffer, 0, read);
        }
        copy.Position = 0;
        var isZip = copy.Length > 1 && copy.ReadByte() == 'P' && copy.ReadByte() == 'K';
        copy.Position = 0;
        return Parse(isZip ? Unzip(copy) : Encoding.UTF8.GetString(copy.GetBuffer(), 0, (int)copy.Length));
    }

    public static LottieFile Parse(string json)
    {
        json = json.TrimStart('\uFEFF');
        JsonDocument document;
        try { document = JsonDocument.Parse(json); }
        catch (JsonException e) { throw new InvalidDataException("O arquivo não é um JSON válido.", e); }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("layers", out var layers) || layers.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("O JSON não é uma animação Lottie.");

            var (fps, first, last) = (Number(root, "fr"), Number(root, "ip"), Number(root, "op"));
            if (fps <= 0 || last <= first) throw new InvalidDataException("A animação não tem duração.");

            return new(json, Number(root, "w"), Number(root, "h"), fps, (last - first) / fps, layers.GetArrayLength(), Marks(root, fps, first, last));
        }
    }

    public LottieMarker? Find(string name) => Markers.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));

    private static List<LottieMarker> Marks(JsonElement root, double fps, double first, double last)
    {
        List<LottieMarker> found = [];
        if (!root.TryGetProperty("markers", out var markers) || markers.ValueKind != JsonValueKind.Array) return found;

        foreach (var marker in markers.EnumerateArray())
        {
            if (marker.ValueKind != JsonValueKind.Object || !marker.TryGetProperty("cm", out var name) || name.ValueKind != JsonValueKind.String) continue;

            var start = Math.Clamp(Number(marker, "tm"), first, last);
            var end = Math.Clamp(Number(marker, "tm") + Number(marker, "dr"), start, last);
            // O último quadro do trecho já é o primeiro do seguinte: parar um triz antes não mostra o que vem depois.
            found.Add(new(name.GetString()!, (start - first) / fps, Math.Max(start - first, end - first - 0.01) / fps));
        }
        return found;
    }

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;

    private static string Unzip(Stream stream)
    {
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            // animations/ na primeira versão do formato, a/ na segunda.
            var entry = zip.Entries.FirstOrDefault(e =>
                (e.FullName.StartsWith("animations/", StringComparison.Ordinal) || e.FullName.StartsWith("a/", StringComparison.Ordinal))
                && e.FullName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException("O .lottie não tem animação dentro.");
            // Conta o que sai do zip, e não o que ele diz ter: um arquivo pequeno pode se abrir em gigabytes.
            using var content = entry.Open();
            using var text = new MemoryStream();
            var buffer = new byte[81920];
            for (int read; (read = content.Read(buffer)) > 0;)
            {
                if (text.Length + read > MaxBytes) throw new InvalidDataException("A animação passa de 20 MB.");
                text.Write(buffer, 0, read);
            }
            return Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length);
        }
        catch (InvalidDataException) { throw; }
        catch (Exception e) when (e is IOException or NotSupportedException) { throw new InvalidDataException("O .lottie está danificado.", e); }
    }
}
// /snippet:lottie.file

// snippet:lottie.tint
/// <summary>
/// Troca as cores antes de o Skottie ler o arquivo, porque depois ele não deixa mais. Quem desenha a animação dá
/// ao preenchimento ou ao traço o nome "tema:Accent", e a cor passa a vir dessa chave. As outras ficam como estão.
/// </summary>
public static class LottieTint
{
    public const string Prefix = "tema:";

    public static string Apply(string json, Func<string, (double Red, double Green, double Blue)?> color)
    {
        if (!json.Contains(Prefix, StringComparison.Ordinal)) return json;

        var root = JsonNode.Parse(json)!;
        Walk(root, color);
        return root.ToJsonString();
    }

    private static void Walk(JsonNode? node, Func<string, (double Red, double Green, double Blue)?> color)
    {
        if (node is JsonArray list)
        {
            foreach (var item in list) Walk(item, color);
            return;
        }
        if (node is not JsonObject shape) return;

        if (shape["nm"] is JsonValue name && name.TryGetValue<string>(out var text) && text.StartsWith(Prefix, StringComparison.Ordinal)
            && shape["c"] is JsonObject paint && color(text[Prefix.Length..]) is { } to)
        {
            paint["a"] = 0;
            paint["k"] = new JsonArray(to.Red, to.Green, to.Blue, 1);
            return;
        }
        foreach (var (_, child) in shape) Walk(child, color);
    }
}
// /snippet:lottie.tint
