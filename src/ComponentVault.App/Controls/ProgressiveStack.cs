using System.Collections;

namespace ComponentVault.App.Controls;

/// <summary>
/// Pilha que monta os itens um por vez: os primeiros na hora e o resto logo em seguida, com a tela livre
/// entre um e outro. O BindableLayout monta tudo de uma vez, e uma lista de cartões pesados travava a
/// aba Código por segundos no celular.
/// </summary>
public sealed class ProgressiveStack : VerticalStackLayout
{
    private const int First = 2;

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

    private async void Fill()
    {
        var version = ++_version;
        Clear();
        if (ItemsSource is null || ItemTemplate is not { } template) return;

        var count = 0;
        foreach (var item in ItemsSource.Cast<object>().ToList())
        {
            if (count++ >= First)
            {
                await Task.Delay(32); // dois quadros: dá tempo de rolar e tocar
                if (version != _version) return; // a lista mudou no meio
            }

            var view = (View)template.CreateContent();
            view.BindingContext = item;
            Add(view);
        }
    }
}
