using System.Globalization;
using System.Text;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codecontent
/// <summary>O que um código traz dentro.</summary>
public enum CodeKind { Text, Link, Wifi, Contact, Email, Phone, Sms, Location, Event, Pix, Boleto, Bill, Invoice, Product, Book }

/// <summary>
/// O conteúdo de um código, já entendido: o tipo, o que vale a pena mostrar e um aviso quando há risco ou
/// erro. O leitor só devolve texto; é isto que transforma "WIFI:T:WPA;S:Casa;..." em algo útil.
/// </summary>
/// <param name="Title">O principal, numa linha.</param>
/// <param name="Fields">Os detalhes, na ordem de leitura.</param>
/// <param name="Copy">O que copiar, quando não é o texto inteiro (a senha do Wi-Fi, a linha digitável).</param>
public sealed record CodeContent(CodeKind Kind, string Title, IReadOnlyList<(string Name, string Value)> Fields, string Raw, string? Copy = null, string? Warning = null)
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>O nome do tipo, para mostrar.</summary>
    public string KindName => Kind switch
    {
        CodeKind.Link => "Link",
        CodeKind.Wifi => "Rede Wi-Fi",
        CodeKind.Contact => "Contato",
        CodeKind.Email => "E-mail",
        CodeKind.Phone => "Telefone",
        CodeKind.Sms => "Mensagem",
        CodeKind.Location => "Local",
        CodeKind.Event => "Evento",
        CodeKind.Pix => "Pix",
        CodeKind.Boleto => "Boleto",
        CodeKind.Bill => "Conta de consumo ou tributo",
        CodeKind.Invoice => "Nota fiscal",
        CodeKind.Product => "Produto",
        CodeKind.Book => "Livro",
        _ => "Texto",
    };

    public static CodeContent Read(string text, DateOnly today)
    {
        text = text.Trim();
        var upper = text.ToUpperInvariant();
        if (upper.StartsWith("HTTP://") || upper.StartsWith("HTTPS://")) return ReadLink(text);
        if (upper.StartsWith("WWW.") && !text.Contains(' ')) return ReadLink("https://" + text) with { Raw = text };
        if (upper.StartsWith("WIFI:")) return ReadWifi(text);
        if (upper.StartsWith("BEGIN:VCARD")) return ReadCard(text);
        if (upper.StartsWith("MECARD:")) return ReadMeCard(text);
        if (upper.StartsWith("BEGIN:VEVENT") || upper.StartsWith("BEGIN:VCALENDAR")) return ReadEvent(text);
        if (upper.StartsWith("MAILTO:")) return ReadEmail(text);
        if (upper.StartsWith("TEL:")) return new(CodeKind.Phone, text[4..], [], text, text[4..]);
        if (upper.StartsWith("SMSTO:") || upper.StartsWith("SMS:")) return ReadSms(text);
        if (upper.StartsWith("GEO:") && ReadLocation(text) is { } place) return place;
        if (text.StartsWith("000201")) { if (ReadPix(text) is { } pix) return pix; }
        if (CodeDigits.Only(text) is { } digits && ReadDigits(digits, text, today) is { } known) return known;
        return new(CodeKind.Text, FirstLine(text), [], text);
    }

    // ----- Link -----

    private static readonly string[] Shorteners = ["bit.ly", "tinyurl.com", "t.co", "goo.gl", "is.gd", "cutt.ly", "encurtador.com.br", "shorturl.at"];

    // Um QR não mostra para onde leva: o endereço do site aparece antes, com o que há de estranho nele.
    private static CodeContent ReadLink(string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)) return new(CodeKind.Text, FirstLine(text), [], text);
        var host = uri.IdnHost;
        var warning =
            uri.UserInfo.Length > 0 ? $"O endereço esconde o site de verdade, que é {host}." :
            uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6 ? "O endereço é só um número, sem o nome do site." :
            host.Contains("xn--") ? "O nome do site usa letras que imitam outras. Confira antes de abrir." :
            Shorteners.Contains(host) ? "Link encurtado: ele leva a outro site, que só aparece depois de abrir." :
            uri.Scheme == "http" ? "Site sem conexão segura. Não digite senhas nem dados nele." : null;
        List<(string, string)> fields = [("Site", host)];
        if (uri.PathAndQuery.Length > 1) fields.Add(("Página", uri.PathAndQuery));
        return new(CodeKind.Link, host.StartsWith("www.") ? host[4..] : host, fields, text, null, warning);
    }

    // ----- Wi-Fi, contato, evento e mensagens -----

    private static CodeContent ReadWifi(string text)
    {
        var parts = Parts(text[5..]);
        var name = parts.GetValueOrDefault("S", "");
        var password = parts.GetValueOrDefault("P", "");
        var kind = parts.GetValueOrDefault("T", "").ToUpperInvariant();
        var open = password.Length == 0 || kind is "" or "NOPASS";
        List<(string, string)> fields = [("Rede", name), ("Segurança", open ? "Aberta, sem senha" : kind)];
        if (!open) fields.Insert(1, ("Senha", password));
        if (parts.GetValueOrDefault("H", "").Equals("true", StringComparison.OrdinalIgnoreCase)) fields.Add(("Visibilidade", "Rede oculta"));
        return new(CodeKind.Wifi, name, fields, text, open ? null : password, open || kind == "WEP" ? "Rede sem proteção: outras pessoas podem ver o que passa por ela." : null);
    }

    private static CodeContent ReadCard(string text)
    {
        List<(string, string)> fields = [];
        string name = "", formal = "";
        foreach (var (key, value) in Lines(text))
        {
            switch (key)
            {
                case "FN": name = value; break;
                case "N": formal = string.Join(' ', value.Split(';').Take(2).Reverse().Where(p => p.Length > 0)); break;
                case "ORG": fields.Add(("Empresa", value.Replace(";", " · ").TrimEnd(' ', '·'))); break;
                case "TITLE": fields.Add(("Cargo", value)); break;
                case "TEL": fields.Add(("Telefone", value.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ? value[4..] : value)); break;
                case "EMAIL": fields.Add(("E-mail", value)); break;
                case "URL": fields.Add(("Site", value)); break;
                case "ADR": fields.Add(("Endereço", string.Join(", ", value.Split(';').Where(p => p.Length > 0)))); break;
                case "NOTE": fields.Add(("Nota", value)); break;
            }
        }
        return new(CodeKind.Contact, name.Length > 0 ? name : formal.Length > 0 ? formal : "Contato sem nome", fields, text);
    }

    private static CodeContent ReadMeCard(string text)
    {
        var parts = Parts(text[7..]);
        var name = string.Join(' ', parts.GetValueOrDefault("N", "Contato sem nome").Split(',').Reverse().Select(p => p.Trim()));
        List<(string, string)> fields = [];
        foreach (var (key, title) in new[] { ("TEL", "Telefone"), ("EMAIL", "E-mail"), ("ORG", "Empresa"), ("URL", "Site"), ("ADR", "Endereço"), ("NOTE", "Nota") })
            if (parts.TryGetValue(key, out var value) && value.Length > 0) fields.Add((title, value));
        return new(CodeKind.Contact, name, fields, text);
    }

    private static CodeContent ReadEvent(string text)
    {
        List<(string, string)> fields = [];
        var title = "Evento";
        foreach (var (key, value) in Lines(text))
        {
            switch (key)
            {
                case "SUMMARY": title = value; break;
                case "DTSTART": fields.Add(("Começa", When(value))); break;
                case "DTEND": fields.Add(("Termina", When(value))); break;
                case "LOCATION": fields.Add(("Local", value)); break;
                case "DESCRIPTION": fields.Add(("Detalhes", value)); break;
            }
        }
        return new(CodeKind.Event, title, fields, text);

        static string When(string value)
        {
            if (DateTime.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) return day.ToString("d 'de' MMMM 'de' yyyy", Brazil);
            var utc = value.EndsWith('Z');
            if (!DateTime.TryParseExact(value.TrimEnd('Z'), "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)) return value;
            if (utc) time = DateTime.SpecifyKind(time, DateTimeKind.Utc).ToLocalTime();
            return time.ToString("d 'de' MMMM 'de' yyyy, HH:mm", Brazil);
        }
    }

    private static CodeContent ReadEmail(string text)
    {
        var parts = text[7..].Split('?', 2);
        List<(string, string)> fields = [];
        foreach (var pair in parts.Length > 1 ? parts[1].Split('&') : [])
        {
            var (key, value) = Split(pair, '=');
            if (key.Equals("subject", StringComparison.OrdinalIgnoreCase)) fields.Add(("Assunto", Uri.UnescapeDataString(value)));
            if (key.Equals("body", StringComparison.OrdinalIgnoreCase)) fields.Add(("Mensagem", Uri.UnescapeDataString(value)));
        }
        return new(CodeKind.Email, Uri.UnescapeDataString(parts[0]), fields, text, Uri.UnescapeDataString(parts[0]));
    }

    private static CodeContent ReadSms(string text)
    {
        var (number, body) = Split(text[(text.IndexOf(':') + 1)..], ':');
        if (body.Length == 0 && number.Contains('?'))
        {
            (number, body) = Split(number, '?');
            body = Uri.UnescapeDataString(body.StartsWith("body=", StringComparison.OrdinalIgnoreCase) ? body[5..] : body);
        }
        return new(CodeKind.Sms, number, body.Length > 0 ? [("Mensagem", body)] : [], text, number, "Alguns números cobram pela mensagem. Confira antes de enviar.");
    }

    private static CodeContent? ReadLocation(string text)
    {
        var point = text[4..].Split('?', ';')[0].Split(',');
        if (point.Length < 2 || !double.TryParse(point[0], CultureInfo.InvariantCulture, out var latitude) || !double.TryParse(point[1], CultureInfo.InvariantCulture, out var longitude)) return null;
        if (Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180) return null;
        return new(CodeKind.Location, $"{latitude.ToString("0.#####", Brazil)}; {longitude.ToString("0.#####", Brazil)}", [("Latitude", latitude.ToString("0.#####", Brazil)), ("Longitude", longitude.ToString("0.#####", Brazil))], text);
    }

    // ----- Pix -----

    // "Copia e cola": blocos de identificador, tamanho e valor, com um CRC no fim (padrão EMV).
    private static CodeContent? ReadPix(string text)
    {
        if (Blocks(text) is not { } all) return null;
        var account = Enumerable.Range(26, 26).Select(i => all.GetValueOrDefault(i.ToString("00")))
            .Select(v => v is null ? null : Blocks(v)).FirstOrDefault(b => b?.GetValueOrDefault("00", "").Equals("br.gov.bcb.pix", StringComparison.OrdinalIgnoreCase) == true);
        if (account is null) return null;

        var name = all.GetValueOrDefault("59", "Sem nome");
        List<(string, string)> fields = [("Para", name)];
        fields.Add(("Valor", decimal.TryParse(all.GetValueOrDefault("54"), CultureInfo.InvariantCulture, out var value) ? value.ToString("C", Brazil) : "Quem paga escolhe"));
        if (account.TryGetValue("01", out var key)) fields.Add(("Chave", key));
        if (account.TryGetValue("25", out var url)) fields.Add(("Cobrança", url));
        if (account.TryGetValue("02", out var note)) fields.Add(("Descrição", note));
        if (all.TryGetValue("60", out var city)) fields.Add(("Cidade", city));
        var broken = !all.TryGetValue("63", out var crc) || !crc.Equals(CodeDigits.Crc16(text[..^4]), StringComparison.OrdinalIgnoreCase);
        return new(CodeKind.Pix, name, fields, text, text, broken ? "A conferência do código não bate: ele está incompleto ou foi alterado." : "Confira o nome de quem recebe no app do banco antes de pagar.");
    }

    private static Dictionary<string, string>? Blocks(string text)
    {
        var blocks = new Dictionary<string, string>();
        for (var i = 0; i < text.Length;)
        {
            if (i + 4 > text.Length || !int.TryParse(text.AsSpan(i + 2, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var length) || i + 4 + length > text.Length) return null;
            blocks[text.Substring(i, 2)] = text.Substring(i + 4, length);
            i += 4 + length;
        }
        return blocks;
    }

    // ----- Só números: boleto, conta, nota fiscal, livro e produto -----

    private static CodeContent? ReadDigits(string digits, string raw, DateOnly today)
    {
        if (digits.Length is 47 or 48 && CodeDigits.FromTyped(digits) is { } bars) digits = bars;
        if (digits.Length == 44)
        {
            // A nota fiscal também tem 44 números: quem decide é o dígito de cada um.
            if (CodeDigits.IsInvoice(digits)) return ReadInvoice(digits, raw);
            if (digits[0] == '8' && CodeDigits.IsBill(digits)) return ReadBill(digits, raw);
            if (CodeDigits.IsBoleto(digits)) return ReadBoleto(digits, raw, today);
            return null;
        }
        if (digits.Length is not (8 or 12 or 13 or 14) || !CodeDigits.IsProduct(digits)) return null;
        if (digits.Length == 13 && (digits.StartsWith("978") || digits.StartsWith("979")))
            return new(CodeKind.Book, $"ISBN {digits}", [("Grupo", digits.StartsWith("97885") || digits.StartsWith("97865") ? "Brasil" : "Outro país")], raw, digits);
        List<(string, string)> fields = [("Padrão", digits.Length switch { 8 => "EAN-8", 12 => "UPC-A", 14 => "DUN-14 (caixa fechada)", _ => "EAN-13" })];
        var origin = digits.Length == 14 ? digits[1..] : digits;
        if (origin.Length == 13) fields.Add(("Registro", origin[0] == '2' ? "Uso interno da loja" : origin.StartsWith("789") || origin.StartsWith("790") ? "Brasil" : "Outro país"));
        return new(CodeKind.Product, digits, fields, raw, digits);
    }

    private static CodeContent ReadBoleto(string bars, string raw, DateOnly today)
    {
        var value = decimal.Parse(bars.AsSpan(9, 10), CultureInfo.InvariantCulture) / 100;
        var due = CodeDigits.DueDate(int.Parse(bars.AsSpan(5, 4), CultureInfo.InvariantCulture), today);
        var typed = CodeDigits.TypedBoleto(bars);
        List<(string, string)> fields =
        [
            ("Valor", value > 0 ? value.ToString("C", Brazil) : "Não informado"),
            ("Vencimento", due is { } date ? date.ToString("d 'de' MMMM 'de' yyyy", Brazil) : "Contra apresentação"),
            ("Banco", bars[..3]),
            ("Linha digitável", typed),
        ];
        return new(CodeKind.Boleto, value > 0 ? value.ToString("C", Brazil) : "Boleto sem valor", fields, raw, typed, due < today ? "Boleto vencido: pode haver multa e juros." : null);
    }

    private static readonly string[] BillAreas = ["", "Prefeitura", "Saneamento", "Energia ou gás", "Telecomunicações", "Órgão público", "Carnê ou assemelhado", "Multa de trânsito", "", "Uso do banco"];

    private static CodeContent ReadBill(string bars, string raw)
    {
        var typed = CodeDigits.TypedBill(bars);
        var hasValue = bars[2] is '6' or '8'; // nos outros, o campo guarda uma referência, e não reais
        var value = decimal.Parse(bars.AsSpan(4, 11), CultureInfo.InvariantCulture) / 100;
        return new(CodeKind.Bill, hasValue ? value.ToString("C", Brazil) : "Valor na conta impressa",
            [("Tipo", BillAreas[bars[1] - '0'] is { Length: > 0 } area ? area : "Outro"), ("Linha digitável", typed)], raw, typed);
    }

    private static readonly Dictionary<string, string> States = new()
    {
        ["11"] = "RO", ["12"] = "AC", ["13"] = "AM", ["14"] = "RR", ["15"] = "PA", ["16"] = "AP", ["17"] = "TO", ["21"] = "MA", ["22"] = "PI",
        ["23"] = "CE", ["24"] = "RN", ["25"] = "PB", ["26"] = "PE", ["27"] = "AL", ["28"] = "SE", ["29"] = "BA", ["31"] = "MG", ["32"] = "ES",
        ["33"] = "RJ", ["35"] = "SP", ["41"] = "PR", ["42"] = "SC", ["43"] = "RS", ["50"] = "MS", ["51"] = "MT", ["52"] = "GO", ["53"] = "DF",
    };

    private static CodeContent ReadInvoice(string key, string raw)
    {
        var number = int.Parse(key.AsSpan(25, 9), CultureInfo.InvariantCulture);
        var company = key.Substring(6, 14);
        return new(CodeKind.Invoice, $"Nota nº {number.ToString("N0", Brazil)}",
        [
            ("Documento", key.Substring(20, 2) switch { "55" => "NF-e", "65" => "NFC-e (consumidor)", "57" => "CT-e (transporte)", _ => "Modelo " + key.Substring(20, 2) }),
            ("Emitida em", $"{key.Substring(4, 2)}/20{key.Substring(2, 2)}, {States.GetValueOrDefault(key[..2], "outro estado")}"),
            ("CNPJ", $"{company[..2]}.{company[2..5]}.{company[5..8]}/{company[8..12]}-{company[12..]}"),
            ("Série", int.Parse(key.AsSpan(22, 3), CultureInfo.InvariantCulture).ToString(Brazil)),
            ("Chave de acesso", string.Join(' ', key.Chunk(4).Select(c => new string(c)))),
        ], raw, key);
    }

    // ----- Utilitários -----

    private static string FirstLine(string text) => text.Split('\n', 2)[0].Trim();

    private static (string Left, string Right) Split(string text, char mark) =>
        text.IndexOf(mark) is >= 0 and var at ? (text[..at], text[(at + 1)..]) : (text, "");

    // "S:Casa;P:a\;b;;": ponto e vírgula separa, e a barra invertida protege.
    private static Dictionary<string, string> Parts(string text)
    {
        var parts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var piece = new StringBuilder();
        string? key = null;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length) { piece.Append(text[++i]); continue; }
            if (text[i] == ':' && key is null) { key = piece.ToString(); piece.Clear(); continue; }
            if (text[i] == ';') { End(); continue; }
            piece.Append(text[i]);
        }
        End();
        return parts;

        void End()
        {
            if (key is { Length: > 0 }) parts.TryAdd(key, piece.ToString());
            key = null;
            piece.Clear();
        }
    }

    // vCard e iCalendar: uma propriedade por linha, com parâmetros depois do ";", e linha longa quebrada com um espaço.
    private static IEnumerable<(string Key, string Value)> Lines(string text)
    {
        var joined = text.Replace("\r\n", "\n").Replace("\n ", "").Replace("\n\t", "");
        foreach (var line in joined.Split('\n'))
        {
            var (key, value) = Split(line, ':');
            if (value.Length > 0) yield return (Split(key, ';').Left.Trim().ToUpperInvariant(), value.Trim().Replace("\\n", "\n").Replace("\\,", ",").Replace("\\;", ";"));
        }
    }
}
// /snippet:control.codecontent
