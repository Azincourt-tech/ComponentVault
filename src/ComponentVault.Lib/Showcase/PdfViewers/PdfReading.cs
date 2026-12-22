namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfreading
/// <summary>Onde a leitura parou e as páginas marcadas, guardados por documento entre uma abertura e outra.</summary>
public sealed class PdfReading(string document)
{
    private readonly string _pageKey = $"pdf.{document}.page";
    private readonly string _marksKey = $"pdf.{document}.marks";

    /// <summary>Contando do zero.</summary>
    public int Page
    {
        get => Preferences.Default.Get(_pageKey, 0);
        set => Preferences.Default.Set(_pageKey, value);
    }

    /// <summary>Leitura obrigatória: até que página já foi liberado; igual ao total quando terminou.</summary>
    public int Released
    {
        get => Preferences.Default.Get($"pdf.{document}.released", 0);
        set => Preferences.Default.Set($"pdf.{document}.released", value);
    }

    public IReadOnlySet<int> Marks =>
        Preferences.Default.Get(_marksKey, "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet();

    /// <summary>Marca a página, ou tira a marca. Devolve se ficou marcada.</summary>
    public bool ToggleMark(int page)
    {
        var marks = Marks.ToHashSet();
        var marked = marks.Add(page);
        if (!marked) marks.Remove(page);
        Preferences.Default.Set(_marksKey, string.Join(',', marks.Order()));
        return marked;
    }
}
// /snippet:control.pdfreading
