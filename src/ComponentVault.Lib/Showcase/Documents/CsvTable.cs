using System.Globalization;
using ComponentVault.Lib.Showcase.DataGrids;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.csvtable
/// <summary>
/// CSV na DataTable: a largura de cada coluna sai do conteúdo, números vão para a direita e ordenam como
/// números, e a primeira coluna fica parada quando as outras rolam.
/// </summary>
public class CsvTable : DataTable<IReadOnlyList<string>>
{
    public const int RowLimit = 200; // cada célula é um Label: mais que isso pesa no celular

    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");
    private IReadOnlyList<IReadOnlyList<string>> _rows = [];
    private IReadOnlyList<TableColumn<IReadOnlyList<string>>> _columns = [];

    public int RowCount => _rows.Count;

    public void Show(string csv)
    {
        var all = CsvReader.Read(csv);
        if (all.Count == 0) return;
        _rows = [.. all.Skip(1)];
        _columns = [.. all[0].Select((title, c) =>
        {
            var values = _rows.Select(r => Cell(r, c)).ToList();
            var filled = values.Where(v => v.Length > 0).ToList();
            var numeric = filled.Count > 0 && filled.All(v => Number(v) is not null);
            var longest = Math.Max(title.Length + 3, values.Count == 0 ? 0 : values.Max(v => v.Length));
            return new TableColumn<IReadOnlyList<string>>(title, Math.Clamp(longest * 8.6 + 28, 84, c == 0 ? 190 : 260),
                r => Cell(r, c), r => numeric ? Number(Cell(r, c)) ?? double.MinValue : Cell(r, c), numeric);
        })];
        KeepOrder();
        Filter(null);
    }

    /// <summary>Deixa só as linhas que têm o texto. Devolve quantas são.</summary>
    public int Filter(string? text)
    {
        var compare = CultureInfo.InvariantCulture.CompareInfo;
        var rows = string.IsNullOrWhiteSpace(text) ? _rows
            : [.. _rows.Where(r => r.Any(v => compare.IndexOf(v, text.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))];
        if (_columns.Count > 0) Load(_columns, [.. rows.Take(RowLimit)]);
        return rows.Count;
    }

    private static string Cell(IReadOnlyList<string> row, int column) => column < row.Count ? row[column] : "";

    // "1.234,50" e "1234.50": com vírgula, o número é lido no formato brasileiro.
    private static double? Number(string value) =>
        double.TryParse(value, NumberStyles.Number, value.Contains(',') ? Brazil : CultureInfo.InvariantCulture, out var number) ? number : null;
}
// /snippet:control.csvtable
