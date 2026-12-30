using System.ComponentModel;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Ratings;

[ShowcasePreview("rating.custom")]
public partial class RatingCustomPreview : ContentView
{
    private static readonly string[] Meanings = ["Sem nota", "Ruim", "Regular", "Bom", "Muito bom", "Excelente"];

    public RatingCustomPreview() => InitializeComponent();

    private void OnRatingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RatingView.Value) || sender is not RatingView rating || MeaningLabel is null) return;
        MeaningLabel.Text = Meanings[Math.Clamp((int)Math.Ceiling(rating.Value), 0, Meanings.Length - 1)];
    }
}

[ShowcasePreview("rating.base")]
public partial class RatingBasePreview : ContentView
{
    public RatingBasePreview() => InitializeComponent();

    // Cada botão marca a própria posição: os anteriores ficam com estrela cheia, os seguintes vazia.
    private void OnStarClicked(object? sender, EventArgs e)
    {
        var buttons = Stars.Children.OfType<Button>().ToList();
        var value = buttons.IndexOf((Button)sender!) + 1;
        for (var i = 0; i < buttons.Count; i++) buttons[i].Text = i < value ? "★" : "☆";
        ValueLabel.Text = $"Nota: {value} de 5";
    }
}

[ShowcasePreview("rating.toolkit")]
public partial class RatingToolkitPreview : ContentView
{
    private static readonly string[] Meanings = ["Sem nota", "Ruim", "Regular", "Bom", "Muito bom", "Excelente"];

    public RatingToolkitPreview()
    {
        InitializeComponent();
        foreach (var rating in new[] { DeliveryRating, HeartRating })
        {
            Loaded += (_, _) => NameShapes(rating);
            rating.RatingChanged += (_, _) => NameShapes(rating);
        }
    }

    // Cada figura da lib recebe o toque, mas não tem nome: o leitor de tela diria cinco vezes "sem rótulo".
    private static void NameShapes(CommunityToolkit.Maui.Views.RatingView rating)
    {
        var shapes = rating.GetVisualTreeDescendants().OfType<Border>().Where(b => b.GestureRecognizers.Count > 0).ToList();
        foreach (var (index, shape) in shapes.Index())
        {
            SemanticProperties.SetDescription(shape, $"{index + 1} de {shapes.Count}");
            Accessible.SetRole(shape, TouchRole.Choice);
            Accessible.SetIsOn(shape, index + 1 == (int)Math.Ceiling(rating.Rating));
        }
    }

    private void OnRatingChanged(object? sender, CommunityToolkit.Maui.Core.RatingChangedEventArgs e)
    {
        if (MeaningLabel is null) return;
        MeaningLabel.Text = Meanings[Math.Clamp((int)Math.Ceiling(e.Rating), 0, Meanings.Length - 1)];
    }
}
