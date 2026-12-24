using System.Globalization;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.rules
/// <summary>
/// As regras de cada campo, em C# puro. Cada uma devolve <b>o que está errado</b>, na frase que vai
/// embaixo do campo, ou nulo quando está certo: "faltam 3 números" ajuda mais que "CPF inválido".
/// Campo vazio não é problema delas: quem decide se ele é obrigatório é o formulário.
/// </summary>
public static class FormRules
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public static string Digits(string? text) => new([.. (text ?? "").Where(char.IsAsciiDigit)]);

    public static string? FullName(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (text.Any(char.IsDigit)) return "Nome não tem número.";
        return words.Length < 2 || words[^1].Length < 2 ? "Falta o sobrenome." : null;
    }

    public static string? Cpf(string text)
    {
        var digits = Digits(text);
        if (Missing(digits.Length, 11) is { } missing) return missing;
        // 111.111.111-11 passa na conta dos dígitos, mas não existe.
        if (digits.Distinct().Count() == 1) return "Esse CPF não existe.";
        return CheckDigits(digits, 9, 11) ? null : "O CPF não confere. Veja se trocou algum número.";
    }

    /// <summary>CNPJ, inclusive o novo, com letras: cada letra vale o código dela na tabela ASCII menos 48.</summary>
    public static string? Cnpj(string text)
    {
        var typed = new string([.. text.ToUpperInvariant().Where(char.IsAsciiLetterOrDigit)]);
        if (Missing(typed.Length, 14, "caractere") is { } missing) return missing;
        if (typed.Distinct().Count() == 1) return "Esse CNPJ não existe.";
        return char.IsAsciiDigit(typed[12]) && char.IsAsciiDigit(typed[13]) && CheckDigits(typed, 12, 9)
            ? null
            : "O CNPJ não confere. Veja se trocou algum caractere.";
    }

    public static string? CpfOrCnpj(string text) =>
        text.Count(char.IsAsciiLetterOrDigit) > 11 || text.Any(char.IsAsciiLetter) ? Cnpj(text) : Cpf(text);

    // Módulo 11, dígito por dígito. O CPF usa pesos sem limite; no CNPJ, eles voltam a 2 depois do 9.
    private static bool CheckDigits(string typed, int body, int maxWeight)
    {
        for (var length = body; length < body + 2; length++)
        {
            var sum = 0;
            for (var i = 0; i < length; i++) sum += (typed[length - 1 - i] - '0') * (2 + i % (maxWeight - 1));
            var digit = sum % 11 < 2 ? 0 : 11 - sum % 11;
            if (typed[length] - '0' != digit) return false;
        }
        return true;
    }

    public static string? Phone(string text)
    {
        var digits = Digits(text);
        if (digits.Length >= 2 && !AreaCodes.Contains(digits[..2])) return $"O DDD {digits[..2]} não existe.";
        if (digits.Length > 2 && digits[2] is '0' or '1') return "Depois do DDD, o número não começa com 0 ou 1.";
        return Missing(digits.Length, digits.Length > 2 && digits[2] == '9' ? 11 : 10);
    }

    public static string? Mobile(string text)
    {
        var digits = Digits(text);
        return digits.Length > 2 && digits[2] != '9' ? "Celular começa com 9 depois do DDD." : Phone(text) ?? Missing(digits.Length, 11);
    }

    private static readonly HashSet<string> AreaCodes =
    [
        "11", "12", "13", "14", "15", "16", "17", "18", "19", "21", "22", "24", "27", "28",
        "31", "32", "33", "34", "35", "37", "38", "41", "42", "43", "44", "45", "46", "47", "48", "49",
        "51", "53", "54", "55", "61", "62", "63", "64", "65", "66", "67", "68", "69",
        "71", "73", "74", "75", "77", "79", "81", "82", "83", "84", "85", "86", "87", "88", "89",
        "91", "92", "93", "94", "95", "96", "97", "98", "99",
    ];

    public static string? Cep(string text)
    {
        var digits = Digits(text);
        return Missing(digits.Length, 8) ?? (StateOfCep(digits) is null ? "Esse CEP não existe." : null);
    }

    /// <summary>O estado pela faixa do CEP: já dá para preencher algo enquanto a busca não volta.</summary>
    public static string? StateOfCep(string? cep)
    {
        var digits = Digits(cep);
        if (digits.Length < 5) return null;
        var start = int.Parse(digits[..5], CultureInfo.InvariantCulture);
        return start < 1000 ? null : CepRanges.First(range => start <= range.Last).State;
    }

    private static readonly (int Last, string State)[] CepRanges =
    [
        (19999, "SP"), (28999, "RJ"), (29999, "ES"), (39999, "MG"), (48999, "BA"), (49999, "SE"), (56999, "PE"),
        (57999, "AL"), (58999, "PB"), (59999, "RN"), (63999, "CE"), (64999, "PI"), (65999, "MA"), (68899, "PA"),
        (68999, "AP"), (69299, "AM"), (69399, "RR"), (69899, "AM"), (69999, "AC"), (72799, "DF"), (72999, "GO"),
        (73699, "DF"), (76799, "GO"), (76999, "RO"), (77999, "TO"), (78899, "MT"), (78999, "RO"), (79999, "MS"),
        (87999, "PR"), (89999, "SC"), (99999, "RS"),
    ];

    public static string? Email(string text)
    {
        text = text.Trim();
        var at = text.IndexOf('@');
        if (text.Any(char.IsWhiteSpace)) return "E-mail não tem espaço.";
        if (at < 0) return "Falta o @.";
        if (at == 0) return "Falta o nome antes do @.";
        var domain = text[(at + 1)..];
        if (domain.Length == 0) return "Falta o endereço depois do @.";
        if (domain.Contains('@')) return "Tem mais de um @.";
        var last = domain.LastIndexOf('.');
        if (last < 0 || domain.Length - last < 3) return "Falta o final, como .com ou .com.br.";
        return last == 0 || domain.Contains("..") ? "Confira o endereço depois do @." : null;
    }

    /// <summary>"ana@gmial.com" é um e-mail válido, mas ninguém recebe. Devolve o endereço provável, ou nulo.</summary>
    public static string? SuggestEmail(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || Email(text) is not null) return null;
        var parts = text.Trim().Split('@');
        var domain = parts[1].ToLowerInvariant();
        if (Providers.Contains(domain) || LookAlikes.Contains(domain)) return null;
        var closest = Providers.MinBy(provider => Distance(domain, provider))!;
        return Distance(domain, closest) <= 2 ? $"{parts[0]}@{closest}" : null;
    }

    private static readonly string[] Providers =
        ["gmail.com", "hotmail.com", "outlook.com", "yahoo.com.br", "yahoo.com", "icloud.com", "uol.com.br", "bol.com.br", "terra.com.br", "live.com"];

    // Existem de verdade e ficam a uma ou duas letras dos outros.
    private static readonly string[] LookAlikes = ["mail.com", "ymail.com", "email.com", "outlook.com.br", "hotmail.com.br", "ig.com.br", "aol.com.br", "me.com", "live.com.pt"];

    // Quantas letras separam as duas palavras. Duas trocadas de lugar ("gmial") contam como um erro só.
    private static int Distance(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
            }
        return d[a.Length, b.Length];
    }

    public static bool TryDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "dd/MM/yyyy", Brazil, DateTimeStyles.None, out date);

    public static string? BirthDate(string text, DateOnly today, int minimumAge = 0)
    {
        if (Missing(Digits(text).Length, 8) is { } missing) return missing;
        if (!TryDate(text, out var date)) return "Essa data não existe.";
        if (date > today) return "Essa data ainda não chegou.";
        var age = today.Year - date.Year - (date > today.AddYears(date.Year - today.Year) ? 1 : 0);
        if (age > 120) return "Confira o ano.";
        return age < minimumAge ? $"É preciso ter {minimumAge} anos ou mais." : null;
    }

    private static string? Missing(int have, int need, string what = "número") => have switch
    {
        _ when have > need => $"Tem {what} a mais.",
        _ when need - have == 1 => $"Falta 1 {what}.",
        _ when have < need => $"Faltam {need - have} {what}s.",
        _ => null,
    };
}
// /snippet:form.rules

// snippet:form.password
/// <summary>O que a senha já tem e quanto ela aguenta. A lista na tela mostra item por item, em vez de um "senha fraca".</summary>
public sealed record PasswordCheck(bool Long, bool Letters, bool Number, bool Symbol, bool Guessable)
{
    public const int Minimum = 8;

    private static readonly string[] Obvious = ["12345", "senha", "password", "qwerty", "abc123", "111111", "brasil"];

    public static PasswordCheck Of(string? text)
    {
        text ??= "";
        return new(
            text.Length >= Minimum,
            text.Any(char.IsUpper) && text.Any(char.IsLower),
            text.Any(char.IsDigit),
            text.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)),
            Obvious.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>De 0 a 4. Senha óbvia não passa de 1, mesmo com símbolo no fim.</summary>
    public int Score => Guessable ? Math.Min(1, Count) : Count;

    public string? Problem =>
        !Long ? $"Use {Minimum} caracteres ou mais." :
        !Letters ? "Misture letras maiúsculas e minúsculas." :
        !Number ? "Inclua um número." :
        Guessable ? "Essa é fácil de adivinhar." : null;

    private int Count => (Long ? 1 : 0) + (Letters ? 1 : 0) + (Number ? 1 : 0) + (Symbol ? 1 : 0);
}
// /snippet:form.password
