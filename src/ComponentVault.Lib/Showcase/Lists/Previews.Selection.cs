using System.Collections.ObjectModel;

namespace ComponentVault.Lib.Showcase.Lists;

/// <summary>Opção de aviso do exemplo de escolher uma.</summary>
public sealed record AlertChoice(string Title, string Detail);

public partial class ListStyledPreview
{
    // snippet:list.selection.code
    private List<InboxItem>? _beforeArchive;

    public IReadOnlyList<AlertChoice> Alerts { get; } =
    [
        new("Todas as mensagens", "Avisa a cada mensagem nova"),
        new("Só as importantes", "Avisa quando citam você"),
        new("Nenhuma", "Só o número no ícone do app"),
    ];

    public ObservableCollection<InboxItem> Picks { get; } =
    [
        new("Diego Rocha", "Reunião remarcada para quinta", "Dom"),
        new("Elisa Fontes", "Nova versão do ícone", "Dom"),
        new("Gabriel Prado", "Os testes passaram no Android", "Sáb"),
        new("Helena Tavares", "Pode revisar o texto da Home?", "Sex"),
    ];

    private void OnPicksChanged(object? sender, SelectionChangedEventArgs e) => ShowPicks();

    private void ShowPicks()
    {
        var count = PickList.SelectedItems.Count;
        PickCount.Text = count switch { 0 => "Escolher mensagens", 1 => "1 escolhida", _ => $"{count} escolhidas" };
        PickAllButton.Text = count > 0 && count == Picks.Count ? "Limpar" : "Todas";
        PickAllButton.IsEnabled = Picks.Count > 0;
        ArchiveButton.IsEnabled = count > 0;
        PickEmpty.IsVisible = Picks.Count == 0;
    }

    private void OnPickAllClicked(object? sender, EventArgs e) =>
        PickList.UpdateSelectedItems(PickList.SelectedItems.Count == Picks.Count ? [] : [.. Picks]);

    private void OnArchiveClicked(object? sender, EventArgs e)
    {
        var chosen = PickList.SelectedItems.OfType<InboxItem>().ToList();
        if (chosen.Count == 0) return;

        _beforeArchive = [.. Picks];
        PickList.UpdateSelectedItems([]); // antes de tirar: a seleção não pode apontar para quem saiu
        foreach (var item in chosen) Picks.Remove(item);
        ArchiveLabel.Text = chosen.Count == 1 ? "1 mensagem arquivada" : $"{chosen.Count} mensagens arquivadas";
        ArchiveBar.IsVisible = true;
        ShowPicks();
    }

    private void OnArchiveUndoClicked(object? sender, EventArgs e)
    {
        if (_beforeArchive is not { } before) return;

        for (var i = 0; i < before.Count; i++)
        {
            if (i >= Picks.Count || Picks[i] != before[i]) Picks.Insert(i, before[i]);
        }
        _beforeArchive = null;
        ArchiveBar.IsVisible = false;
        ShowPicks();
    }
    // /snippet:list.selection.code
}
