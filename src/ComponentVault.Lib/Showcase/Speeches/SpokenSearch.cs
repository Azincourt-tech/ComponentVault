namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.spokensearch
/// <summary>
/// Busca feita para a fala. Tira o "quero ver" do começo, aceita uma letra trocada e, quando o reconhecedor manda mais
/// de um palpite, fica com o que acha alguma coisa: entre "pedra auta" e "pedra alta", ganha o segundo.
/// </summary>
public static class SpokenSearch
{
    private static readonly string[] Fillers =
    [
        "procura", "procurar", "procure", "busca", "buscar", "busque", "pesquisa", "pesquisar", "quero", "queria", "ver", "me", "mostra", "mostrar", "mostre",
        "abre", "abrir", "por", "a", "o", "as", "os", "um", "uma", "de", "da", "do", "das", "dos",
    ];

    /// <summary>O texto que vai para o campo: "quero ver a Pedra Alta" vira "Pedra Alta".</summary>
    public static string Clean(string phrase)
    {
        var words = SpokenWords.Split(phrase);
        var start = 0;
        while (start < words.Length && Fillers.Contains(SpokenWords.Fold(words[start]))) start++;
        return start == words.Length ? string.Join(' ', words) : string.Join(' ', words[start..]);
    }

    public static (string Query, IReadOnlyList<string> Items) Find(IReadOnlyList<string> guesses, IReadOnlyList<string> items)
    {
        var tries = guesses.Select(Clean).Where(guess => guess.Length > 0).DefaultIfEmpty("").Select(guess => (Query: guess, Found: Rank(guess, items))).ToList();
        // Empate fica com o primeiro palpite, que é o mais provável para o reconhecedor.
        var best = tries.MaxBy(attempt => attempt.Found.Count == 0 ? 0 : attempt.Found[0].Score);
        return (best.Query, [.. best.Found.Select(found => found.Item)]);
    }

    private static List<(string Item, double Score)> Rank(string query, IReadOnlyList<string> items)
    {
        var words = SpokenWords.Split(query).Select(SpokenWords.Fold).Where(word => !Fillers.Contains(word)).ToArray();
        if (words.Length == 0) return [.. items.Select(item => (item, 0.0))];
        return [.. items.Select(item => (Item: item, Score: Score(words, SpokenWords.Split(item).Select(SpokenWords.Fold).ToArray()))).Where(found => found.Score > 0).OrderByDescending(found => found.Score)];
    }

    // Toda palavra dita precisa bater com alguma do item; quanto mais exata, mais pontos.
    private static double Score(string[] said, string[] item)
    {
        var total = 0.0;
        foreach (var word in said)
        {
            var best = item.Max(target => target == word ? 1 : target.StartsWith(word, StringComparison.Ordinal) ? 0.8 : Near(word, target) ? 0.5 : 0);
            if (best == 0) return 0;
            total += best;
        }

        return total / said.Length;
    }

    private static bool Near(string word, string target) => word.Length >= 4 && SpokenWords.Distance(word, target) <= (word.Length >= 7 ? 2 : 1);
}
// /snippet:control.spokensearch
