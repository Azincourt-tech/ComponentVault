using System.Globalization;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.spokenbooking
/// <summary>Uma reserva dita numa frase: "mesa para quatro, sexta às oito da noite". O que não foi dito fica nulo.</summary>
public sealed record SpokenBooking(int? People, DateOnly? Day, TimeOnly? Time)
{
    // O restaurante abre das 12h às 23h: é o que decide se "às oito", sem mais nada, é de manhã ou de noite.
    private const int Opens = 12, Closes = 23;
    private static readonly string[] Weekdays = ["domingo", "segunda", "terca", "quarta", "quinta", "sexta", "sabado"];

    public bool IsEmpty => People is null && Day is null && Time is null;

    /// <summary>Junta com o que já foi dito antes: a frase nova só troca o que ela menciona.</summary>
    public SpokenBooking Over(SpokenBooking before) => new(People ?? before.People, Day ?? before.Day, Time ?? before.Time);

    public static SpokenBooking Read(string phrase, DateOnly today)
    {
        var words = SpokenWords.Split(phrase.Replace("-feira", "", StringComparison.OrdinalIgnoreCase).Replace('-', ' ')).Select(SpokenWords.Fold).ToArray();
        return new(PeopleIn(words), DayIn(words, today), TimeIn(words));
    }

    private static int? PeopleIn(string[] words)
    {
        for (var i = 0; i < words.Length; i++)
        {
            var used = SpokenWords.ReadNumber(words, i, out var count);
            if (used == 0 || count is < 1 or > 50) continue;
            var next = At(words, i + used);
            if (next is "pessoa" or "pessoas" or "lugar" or "lugares" or "adultos") return count;
            // "Para quatro" é gente; "para as quatro" e "para quatro horas" são horário.
            if (At(words, i - 1) is "para" or "pra" or "somos" or "em" && next is not ("hora" or "horas" or "da" or "h") && !(next == "e" && At(words, i + used + 1) == "meia")) return count;
        }

        return null;
    }

    private static DateOnly? DayIn(string[] words, DateOnly today)
    {
        for (var i = 0; i < words.Length; i++)
        {
            if (words[i] == "hoje") return today;
            if (words[i] == "amanha") return today.AddDays(At(words, i - 2) == "depois" ? 2 : 1);
            if (words[i] == "dia" && SpokenWords.ReadNumber(words, i + 1, out var number) > 0 && number is >= 1 and <= 31)
            {
                for (var day = today; day < today.AddDays(62); day = day.AddDays(1)) if (day.Day == number) return day;
            }

            var weekday = Array.IndexOf(Weekdays, words[i]);
            if (weekday < 0) continue;
            // O próximo dia com esse nome. Hoje não conta: para hoje, a pessoa diz "hoje".
            var ahead = (weekday - (int)today.DayOfWeek + 7) % 7;
            return today.AddDays(ahead == 0 ? 7 : ahead);
        }

        return null;
    }

    private static TimeOnly? TimeIn(string[] words)
    {
        for (var i = 0; i < words.Length; i++)
        {
            if (words[i] == "meio" && At(words, i + 1) == "dia") return new TimeOnly(12, At(words, i + 2) == "e" && At(words, i + 3) == "meia" ? 30 : 0);
            if (words[i] == "meia" && At(words, i + 1) == "noite") return new TimeOnly(0, 0);

            // "20h", "20h30" e "20:30": alguns reconhecedores já escrevem assim.
            var digits = words[i].Split('h', ':');
            if (digits.Length == 2 && Whole(digits[0], 23) is { } written && (digits[1].Length == 0 ? 0 : Whole(digits[1], 59)) is { } rest) return Open(written, rest, At(words, i + 1) == "da" ? At(words, i + 2) : null);

            if (words[i] is not ("as" or "a") && At(words, i + 1) is not ("hora" or "horas")) continue;
            var start = words[i] is "as" or "a" ? i + 1 : i;
            var used = SpokenWords.ReadNumber(words, start, out var hour);
            if (used == 0 || hour > 23) continue;
            var at = start + used;
            if (At(words, at) is "hora" or "horas" or "h") at++;
            var minutes = 0;
            if (At(words, at) == "e")
            {
                if (At(words, at + 1) == "meia") (minutes, at) = (30, at + 2);
                else if (SpokenWords.ReadNumber(words, at + 1, out var extra) is > 0 and var length && extra < 60) (minutes, at) = (extra, at + 1 + length);
            }

            return Open(hour, minutes, At(words, at) == "da" ? At(words, at + 1) : null);
        }

        return null;
    }

    private static TimeOnly Open(int hour, int minutes, string? period)
    {
        if (hour < 12 && (period is "tarde" or "noite" || (period is null && hour < Opens && hour + 12 <= Closes))) hour += 12;
        return new TimeOnly(hour, minutes);
    }

    private static int? Whole(string text, int limit) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value <= limit ? value : null;

    private static string? At(string[] words, int index) => index >= 0 && index < words.Length ? words[index] : null;
}
// /snippet:control.spokenbooking

// snippet:control.spokencommands
/// <summary>Ordens para a casa: "acende a sala e desliga o ventilador" vira duas trocas, na ordem em que foram ditas.</summary>
public static class SpokenCommands
{
    private static readonly string[] On = ["acende", "acenda", "acender", "liga", "ligue", "ligar", "abre", "abra", "abrir"];
    private static readonly string[] Off = ["apaga", "apague", "apagar", "desliga", "desligue", "desligar", "fecha", "feche", "fechar"];

    public static IReadOnlyList<(string Name, bool On)> Read(string phrase, IReadOnlyList<string> names)
    {
        var orders = new List<(string, bool)>();
        bool? turn = null; // o verbo vale para tudo o que vem depois dele: "acende a sala e a varanda"
        foreach (var word in SpokenWords.Split(phrase).Select(SpokenWords.Fold))
        {
            if (On.Contains(word)) turn = true;
            else if (Off.Contains(word)) turn = false;
            else if (turn is not { } on) continue;
            else if (word is "tudo" or "todos" or "todas") orders.AddRange(names.Select(name => (name, on)));
            else if (names.FirstOrDefault(name => Same(SpokenWords.Fold(name), word)) is { } found) orders.Add((found, on));
        }

        return orders;
    }

    // "Portões" e "salas" também valem, e uma letra errada numa palavra comprida não atrapalha.
    private static bool Same(string name, string word) => word == name || word == name + "s" || (name.Length > 4 && SpokenWords.Distance(name, word) <= 1);
}
// /snippet:control.spokencommands
