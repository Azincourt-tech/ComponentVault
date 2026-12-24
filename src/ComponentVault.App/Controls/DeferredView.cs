namespace ComponentVault.App.Controls;

/// <summary>
/// Monta o conteúdo só depois do primeiro quadro da página. Para o que fica abaixo da dobra na tela de
/// abertura: montar, medir e desenhar o que ninguém vê ainda atrasava o que se vê. O conteúdo entra uma vez
/// e fica; use com <c>Motion.Entrance</c>, para aparecer em vez de surgir de repente.
/// </summary>
[ContentProperty(nameof(ContentTemplate))]
public sealed class DeferredView : ContentView
{
    private bool _built;

    public DeferredView() => Loaded += OnLoaded;

    public DataTemplate? ContentTemplate { get; set; }

    /// <summary>Espera a mais depois do primeiro quadro, em ms, para duas partes não caírem no mesmo.</summary>
    public int Wait { get; set; }

    private async void OnLoaded(object? sender, EventArgs e)
    {
        if (_built) return;
        _built = true;
        Loaded -= OnLoaded;

        // O Loaded chega antes do primeiro quadro, e a primeira espera volta pela fila da tela, atrás dele. A
        // segunda deixa passar os acertos que a página faz assim que é medida: sem ela, a pílula da barra
        // aparecia estreita enquanto este conteúdo era montado.
        await Task.Delay(1);
        await Task.Delay(Math.Max(Wait, 32));
        if (ContentTemplate?.CreateContent() is View content) Content = content;
    }
}
