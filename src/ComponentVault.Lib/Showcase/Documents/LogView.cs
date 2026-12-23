using ComponentVault.Lib.Showcase.Chips;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.logview
/// <summary>Registro com filtro por nível. O número de cada nível aparece no próprio filtro.</summary>
public class LogView : VerticalStackLayout
{
    private static readonly (string Name, string[] Marks)[] Levels = [("Tudo", []), ("Avisos", [" WARN"]), ("Erros", [" ERROR", " FATAL"])];

    private readonly ChoiceChipGroup _filter = new();
    private readonly CodeBlock _code = new();
    private string[] _lines = [];
    private double _size;

    public LogView()
    {
        Spacing = 12;
        Children.Add(_filter);
        Children.Add(_code);
        _filter.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ChoiceChipGroup.SelectedIndex)) Refresh(); };
    }

    public CodeBlock Code => _code;

    public void Show(string log, double size = 12)
    {
        _size = size;
        _lines = log.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        _filter.Options = [.. Levels.Select(l => l.Marks.Length == 0 ? l.Name : $"{l.Name} {_lines.Count(line => Has(line, l.Marks))}")];
        Refresh();
    }

    private void Refresh()
    {
        var marks = Levels[Math.Clamp(_filter.SelectedIndex, 0, Levels.Length - 1)].Marks;
        _code.Show(string.Join('\n', marks.Length == 0 ? _lines : _lines.Where(l => Has(l, marks))), "log", _size);
    }

    private static bool Has(string line, string[] marks) => marks.Any(m => line.Contains(m, StringComparison.Ordinal));
}
// /snippet:control.logview
