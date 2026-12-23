using System.IO.Compression;
using System.Xml.Linq;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.wordreader
/// <summary>
/// Lê um .docx sem biblioteca: ele é um .zip com XML dentro. Traz títulos, negrito, itálico, sublinhado,
/// riscado, listas, tabelas, links e imagens. O que é de página (margens, colunas, cabeçalho, rodapé)
/// fica de fora: aqui o texto se ajusta à largura da tela.
/// </summary>
public static class WordReader
{
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";

    /// <summary>Falha com InvalidDataException quando o arquivo não é um .docx (o .doc antigo, por exemplo).</summary>
    public static IReadOnlyList<DocBlock> Read(Stream file)
    {
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        var body = Load(zip, "word/document.xml")?.Root?.Element(W + "body") ?? throw new InvalidDataException("Não é um documento do Word (.docx).");
        return new Session(zip, body).Blocks(body);
    }

    private static XDocument? Load(ZipArchive zip, string name)
    {
        if (zip.GetEntry(name) is not { } entry) return null;
        using var stream = entry.Open();
        return XDocument.Load(stream);
    }

    private sealed class Session
    {
        private readonly ZipArchive _zip;
        private readonly Dictionary<string, string> _targets;       // id → arquivo ou endereço
        private readonly Dictionary<string, int> _headings = [];    // estilo → nível do título
        private readonly Dictionary<string, XElement> _lists = [];  // numId → definição da lista
        private readonly Dictionary<string, int[]> _counters = [];
        private readonly string? _title;
        private readonly int _shift; // com um título do documento, os outros descem um nível

        public Session(ZipArchive zip, XElement body)
        {
            _zip = zip;
            _targets = Load(zip, "word/_rels/document.xml.rels")?.Root?.Elements()
                .ToDictionary(e => (string?)e.Attribute("Id") ?? "", e => (string?)e.Attribute("Target") ?? "") ?? [];

            // O id do estilo muda com o idioma do Word (Heading1, Ttulo1); o nome interno e o nível, não.
            foreach (var style in Load(zip, "word/styles.xml")?.Root?.Elements(W + "style") ?? [])
            {
                var id = (string?)style.Attribute(W + "styleId") ?? "";
                var name = Value(style.Element(W + "name"))?.ToLowerInvariant() ?? "";
                if (name == "title") _title = id;
                else if (name.StartsWith("heading ", StringComparison.Ordinal) && int.TryParse(name[8..], out var level)) _headings[id] = level;
                else if (int.TryParse(Value(style.Element(W + "pPr")?.Element(W + "outlineLvl")), out var outline) && outline < 6) _headings[id] = outline + 1;
            }

            if (_title is not null && body.Descendants(W + "pStyle").Any(s => Value(s) == _title)) _shift = 1;

            var numbering = Load(zip, "word/numbering.xml")?.Root;
            foreach (var num in numbering?.Elements(W + "num") ?? [])
            {
                var definition = Value(num.Element(W + "abstractNumId"));
                var list = numbering!.Elements(W + "abstractNum").FirstOrDefault(a => (string?)a.Attribute(W + "abstractNumId") == definition);
                if (list is not null) _lists[(string?)num.Attribute(W + "numId") ?? ""] = list;
            }
        }

        public List<DocBlock> Blocks(XElement parent)
        {
            var blocks = new List<DocBlock>();
            foreach (var element in parent.Elements())
            {
                if (element.Name == W + "p") Paragraph(element, blocks);
                else if (element.Name == W + "tbl") blocks.Add(Table(element));
                else if (element.Name == W + "sdt" && element.Element(W + "sdtContent") is { } content) blocks.AddRange(Blocks(content));
            }
            return blocks;
        }

        private void Paragraph(XElement paragraph, List<DocBlock> blocks)
        {
            var properties = paragraph.Element(W + "pPr");
            var runs = Runs(paragraph, null).ToList();
            if (!string.IsNullOrWhiteSpace(DocText.Plain(runs)))
            {
                var style = Value(properties?.Element(W + "pStyle")) ?? "";
                var numbering = properties?.Element(W + "numPr");
                if (style == _title) blocks.Add(new DocHeading(1, runs));
                else if (_headings.TryGetValue(style, out var level)) blocks.Add(new DocHeading(Math.Clamp(level + _shift, 1, 6), runs));
                else if (Value(numbering?.Element(W + "numId")) is { } list && list != "0")
                {
                    _ = int.TryParse(Value(numbering!.Element(W + "ilvl")), out var depth);
                    blocks.Add(new DocItem(depth, Marker(list, depth), null, runs));
                }
                else blocks.Add(new DocParagraph(runs));
            }

            foreach (var picture in paragraph.Descendants(A + "blip"))
            {
                if ((string?)picture.Attribute(R + "embed") is not { } id || !_targets.TryGetValue(id, out var target) || _zip.GetEntry($"word/{target}") is not { } entry) continue;
                using var stream = entry.Open();
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                var description = (string?)picture.Ancestors(W + "drawing").FirstOrDefault()?.Descendants(Wp + "docPr").FirstOrDefault()?.Attribute("descr");
                blocks.Add(new DocImage(target, description ?? "", bytes.ToArray()));
            }
        }

        private IEnumerable<DocRun> Runs(XElement parent, string? link)
        {
            foreach (var element in parent.Elements())
            {
                if (element.Name == W + "hyperlink")
                {
                    var address = (string?)element.Attribute(R + "id") is { } id ? _targets.GetValueOrDefault(id) : null;
                    foreach (var run in Runs(element, address)) yield return run;
                }
                else if (element.Name == W + "ins" || element.Name == W + "smartTag")
                {
                    foreach (var run in Runs(element, link)) yield return run; // texto incluído na revisão; o excluído (w:del) não entra
                }
                else if (element.Name == W + "r")
                {
                    var text = string.Concat(element.Elements().Select(e =>
                        e.Name == W + "t" ? e.Value : e.Name == W + "tab" ? "\t" : e.Name == W + "br" ? "\n" : ""));
                    if (text.Length == 0) continue;
                    var format = element.Element(W + "rPr");
                    var style = DocStyle.None;
                    if (On(format, "b")) style |= DocStyle.Bold;
                    if (On(format, "i")) style |= DocStyle.Italic;
                    if (On(format, "strike")) style |= DocStyle.Strike;
                    if (On(format, "u") && link is null) style |= DocStyle.Underline;
                    yield return new DocRun(text, style, link);
                }
            }
        }

        private DocTable Table(XElement table)
        {
            var rows = table.Elements(W + "tr").Select(row => (IReadOnlyList<IReadOnlyList<DocRun>>)row.Elements(W + "tc")
                .Select(cell => (IReadOnlyList<DocRun>)cell.Elements(W + "p").SelectMany((p, i) => i == 0 ? Runs(p, null) : Runs(p, null).Prepend(new DocRun("\n"))).ToList())
                .ToList()).ToList();
            var columns = rows.Count == 0 ? 0 : rows.Max(r => r.Count);
            // Coluna toda à direita no Word (valores) continua à direita aqui.
            var align = Enumerable.Range(0, columns).Select(c =>
                table.Elements(W + "tr").Skip(1).Select(r => r.Elements(W + "tc").ElementAtOrDefault(c)?.Element(W + "p")?.Element(W + "pPr")?.Element(W + "jc"))
                    .All(j => Value(j) is "right" or "end") && rows.Count > 1 ? DocAlign.End : DocAlign.Start).ToList();
            return new DocTable(align, [.. rows.Select(r => (IReadOnlyList<IReadOnlyList<DocRun>>)[.. r, .. Enumerable.Repeat<IReadOnlyList<DocRun>>([], columns - r.Count)])]);
        }

        private string Marker(string list, int depth)
        {
            var level = _lists.GetValueOrDefault(list)?.Elements(W + "lvl").FirstOrDefault(l => (string?)l.Attribute(W + "ilvl") == depth.ToString());
            if (Value(level?.Element(W + "numFmt")) is null or "bullet" or "none") return "•";
            if (!_counters.TryGetValue(list, out var counter)) _counters[list] = counter = new int[9];
            counter[depth]++;
            Array.Clear(counter, depth + 1, counter.Length - depth - 1);
            return $"{counter[depth]}.";
        }

        private static string? Value(XElement? element) => (string?)element?.Attribute(W + "val");

        // <w:b/> liga; <w:b w:val="0"/> desliga o que veio do estilo.
        private static bool On(XElement? format, string name) =>
            format?.Element(W + name) is { } mark && Value(mark) is not ("0" or "false" or "none");
    }
}
// /snippet:control.wordreader
