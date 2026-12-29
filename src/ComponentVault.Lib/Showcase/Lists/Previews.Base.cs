using System.Collections.ObjectModel;

namespace ComponentVault.Lib.Showcase.Lists;

[ShowcasePreview("list.base")]
public partial class ListBasePreview : ContentView
{
    // snippet:list.base.code
    private const int PageSize = 15;
    private const int Total = 60;

    private readonly string[] _groceries = ["Arroz", "Feijão", "Café", "Leite", "Ovos", "Pão"];
    private readonly ObservableCollection<string> _orders = [];
    private readonly ObservableCollection<string> _tasks =
        ["Revisar o contrato", "Ligar para o cliente", "Enviar o orçamento", "Marcar a reunião", "Publicar a versão"];

    private bool _fetching;

    public ListBasePreview()
    {
        InitializeComponent();
        Groceries.ItemsSource = _groceries;
        Contacts.ItemsSource = new List<ContactGroup>
        {
            new("A", ["Ana Souza", "André Reis", "Alice Prado"]),
            new("B", ["Beatriz Melo", "Bruno Lima", "Breno Dias"]),
            new("C", ["Carla Mendes", "Caio Nunes", "Célia Ramos"]),
            new("D", ["Diego Rocha", "Dora Pires", "Davi Castro"]),
        };
        Tasks.ItemsSource = _tasks;
        ShowTasks();
        AddPage();
        Orders.ItemsSource = _orders;
    }

    private void OnFolderChanged(object? sender, SelectionChangedEventArgs e) =>
        FolderLabel.Text = e.CurrentSelection is [string folder] ? $"Pasta: {folder}" : "Nenhuma pasta escolhida";

    // UpdateSelectedItems troca a seleção inteira de uma vez.
    private void OnPickAll(object? sender, EventArgs e) => Groceries.UpdateSelectedItems([.. _groceries]);

    private void OnPickNone(object? sender, EventArgs e) => Groceries.UpdateSelectedItems([]);

    private void OnGroceriesChanged(object? sender, SelectionChangedEventArgs e) =>
        GroceriesLabel.Text = e.CurrentSelection.Count == 0 ? "Nada escolhido" : $"Escolhidos: {string.Join(", ", e.CurrentSelection)}";

    // O aviso se repete enquanto se rola perto do fim: sem a trava, a mesma página viria várias vezes.
    private async void OnNeedMore(object? sender, EventArgs e)
    {
        if (_fetching || _orders.Count >= Total) return;

        _fetching = true;
        await Task.Delay(700); // aqui entra a chamada à API
        AddPage();
        _fetching = false;
    }

    private void AddPage()
    {
        for (var i = 0; i < PageSize; i++) _orders.Add($"Pedido nº {_orders.Count + 1}");
        OrdersLabel.Text = $"{_orders.Count} de {Total} carregados";
        if (_orders.Count < Total) return;

        OrdersFooter.Text = "É tudo.";
        Orders.RemainingItemsThreshold = -1; // para de avisar
    }

    // No centro, e não no começo: o ScrollTo só mira itens, e a letra do grupo ficaria escondida logo acima.
    private void OnJump(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: string group })
            Contacts.ScrollTo(0, int.Parse(group), ScrollToPosition.Center);
    }

    // A lista muda a ordem da própria ObservableCollection: aqui só se mostra (ou se salva) o resultado.
    private void OnReordered(object? sender, EventArgs e) => ShowTasks();

    private void ShowTasks() => TasksLabel.Text = $"Primeira: {_tasks[0]}. Última: {_tasks[^1]}.";
    // /snippet:list.base.code
}

/// <summary>Um grupo da lista: os itens e o que o cabeçalho mostra.</summary>
public sealed class ContactGroup(string letter, IEnumerable<string> names) : List<string>(names)
{
    public string Letter { get; } = letter;
}
