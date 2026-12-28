using System.Globalization;
using System.Text;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.menutree
/// <summary>Um item do menu. Com <see cref="Children"/>, ele abre e fecha; sem, ele leva a algum lugar.</summary>
public sealed record MenuNode(string Id, string Title, string? Icon = null, int Count = 0, IReadOnlyList<MenuNode>? Children = null)
{
    public bool IsGroup => Children is { Count: > 0 };

    /// <summary>O número do item, ou a soma dos de dentro: fechado, o grupo não esconde que há algo novo.</summary>
    public int Total => IsGroup ? Children!.Sum(child => child.Total) : Count;
}

/// <summary>Uma linha à vista: o item, a profundidade e o trecho que casou com a busca.</summary>
public sealed record MenuRow(MenuNode Node, int Depth, bool IsOpen, int MatchStart = -1, int MatchLength = 0);

/// <summary>
/// O menu em árvore: quais grupos estão abertos, onde a pessoa está e o que a busca deixa à vista. A busca abre os
/// grupos sozinha para mostrar o que achou e, ao ser limpa, devolve o menu como estava.
/// </summary>
public sealed class MenuTree(IReadOnlyList<MenuNode> nodes)
{
    private readonly HashSet<string> _open = [];

    public string Query { get; set; } = "";
    public string? Selected { get; private set; }
    public bool IsSearching => Query.Trim().Length > 0;

    /// <summary>Marca o lugar atual e abre o caminho até ele.</summary>
    public void Select(string id)
    {
        var path = PathTo(id);
        if (path.Count == 0) return;
        Selected = id;
        foreach (var parent in path.SkipLast(1)) _open.Add(parent.Id);
    }

    public void Toggle(string id)
    {
        if (!_open.Remove(id)) _open.Add(id);
    }

    /// <summary>Do primeiro nível até o item, para mostrar o caminho e para acender o grupo fechado que o contém.</summary>
    public IReadOnlyList<MenuNode> PathTo(string? id) => Find(nodes, id) ?? [];

    /// <summary>O item está dentro deste grupo, que está fechado: é o grupo que mostra onde a pessoa está.</summary>
    public bool HoldsSelected(MenuNode node) => node.IsGroup && !_open.Contains(node.Id) && PathTo(Selected).Contains(node);

    public IReadOnlyList<MenuRow> Rows()
    {
        var rows = new List<MenuRow>();
        Add(rows, nodes, 0, Fold(Query.Trim()), parentMatched: false);
        return rows;
    }

    private bool Add(List<MenuRow> rows, IReadOnlyList<MenuNode> level, int depth, string query, bool parentMatched)
    {
        var any = false;
        foreach (var node in level)
        {
            var at = query.Length == 0 ? -1 : Fold(node.Title).IndexOf(query, StringComparison.Ordinal);
            var here = rows.Count;
            var isOpen = node.IsGroup && (query.Length > 0 || _open.Contains(node.Id));
            rows.Add(new MenuRow(node, depth, isOpen, at, at < 0 ? 0 : query.Length));

            // O grupo achado mostra tudo o que tem dentro; o que não foi achado só fica se tiver alguém dentro que foi.
            var inside = isOpen && Add(rows, node.Children!, depth + 1, query, parentMatched || at >= 0);
            if (query.Length > 0 && at < 0 && !inside && !parentMatched) rows.RemoveRange(here, rows.Count - here);
            else any = true;
        }
        return any;
    }

    private static List<MenuNode>? Find(IReadOnlyList<MenuNode> level, string? id)
    {
        foreach (var node in level)
        {
            if (node.Id == id) return [node];
            if (node.IsGroup && Find(node.Children!, id) is { } path) return [node, .. path];
        }
        return null;
    }

    /// <summary>Sem acento e em minúsculas, com o mesmo tamanho do original: a posição achada vale para o título.</summary>
    public static string Fold(string text)
    {
        var folded = new StringBuilder(text.Length);
        foreach (var letter in text)
        {
            // Metade de um emoji sozinha não pode ser normalizada.
            var plain = char.IsSurrogate(letter) ? letter : letter.ToString().Normalize(NormalizationForm.FormD)[0];
            folded.Append(char.ToLower(plain, CultureInfo.InvariantCulture));
        }
        return folded.ToString();
    }
}
// /snippet:control.menutree
