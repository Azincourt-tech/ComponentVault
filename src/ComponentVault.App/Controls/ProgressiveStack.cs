using System.Collections;

namespace ComponentVault.App.Controls;

/// <summary>
/// Pilha que monta os itens um por vez: os primeiros na hora e o resto logo em seguida, com a tela livre
/// entre um e outro. O BindableLayout monta tudo de uma vez, e uma lista de cartões pesados travava a
/// aba Código por segundos no celular.
/// <para>
/// Quando a lista muda, quem continua nela mantém a própria view, só em outro lugar: reordenar não refaz nada.
/// </para>
/// </summary>
public sealed class ProgressiveStack : StackLayout
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource), typeof(IEnumerable), typeof(ProgressiveStack), null,
        propertyChanged: (b, _, _) => ((ProgressiveStack)b).Fill());

    private int _version;

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public DataTemplate? ItemTemplate { get; set; }

    /// <summary>Quantos itens novos entram na hora: os que a tela mostra de saída.</summary>
    public int First { get; set; } = 2;

    private async void Fill()
    {
        var version = ++_version;
        var items = ItemsSource?.Cast<object>().ToList() ?? [];
        if (ItemTemplate is not { } template) items.Clear();

        foreach (var gone in Children.OfType<View>().Where(v => !items.Contains(v.BindingContext)).ToList()) Remove(gone);

        var built = 0;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (Children.OfType<View>().FirstOrDefault(v => Equals(v.BindingContext, item)) is { } kept)
            {
                if (IndexOf(kept) == i) continue;
                Remove(kept);
                Insert(i, kept);
                continue;
            }

            if (built++ >= First)
            {
                await Task.Delay(32); // dois quadros: dá tempo de rolar e tocar
                if (version != _version) return; // a lista mudou no meio
            }

            var view = (View)ItemTemplate!.CreateContent();
            view.BindingContext = item;
            Insert(i, view);
        }
    }
}
