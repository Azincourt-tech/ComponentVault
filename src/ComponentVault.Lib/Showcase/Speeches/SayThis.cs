using ComponentVault.Lib.Showcase.Layouts;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.saythis
/// <summary>
/// Frases para experimentar. Mostram o que dá para dizer, que é a parte mais difícil de descobrir numa tela por voz,
/// e tocar numa delas a "fala" pela pessoa: funciona sem microfone e sem rede.
/// </summary>
public class SayThis : ContentView
{
    // FlowLayout (do componente Layouts), e não FlexLayout: quando as frases cabiam na linha por um triz, o FlexLayout media
    // uma linha, desenhava duas, e a segunda cobria o que vinha embaixo.
    private readonly FlowLayout _phrases = new() { Spacing = 8 };

    public SayThis()
    {
        var title = new Label { Text = TapWord.Say("Diga, ou toque para ver") };
        title.SetDynamicResource(StyleProperty, "BodySmall");
        Content = new VerticalStackLayout { Spacing = 8, Children = { title, _phrases } };
    }

    public VoiceEar? Ear { get; set; }

    public IList<string> Phrases
    {
        set
        {
            _phrases.Children.Clear();
            foreach (var phrase in value) _phrases.Children.Add(Chip(phrase));
        }
    }

    /// <summary>Outros palpites para uma frase, como o reconhecedor daria.</summary>
    public Dictionary<string, string[]> OtherGuesses { get; } = [];

    private Border Chip(string phrase)
    {
        var text = new Label { Text = $"“{phrase}”", FontFamily = "JakartaMedium", FontSize = 14, LineHeight = 1.2, VerticalOptions = LayoutOptions.Center };
        text.SetThemeColor(Label.TextColorProperty, "Ink");
        var chip = new Border { Padding = new Thickness(14, 10), MinimumHeightRequest = 44, StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = text };
        chip.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        chip.SetThemeBrush(Border.StrokeProperty, "Hairline");
        SemanticProperties.SetDescription(chip, $"Exemplo: {phrase}");
        Motion.SetPress(chip, true);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await SayAsync(phrase);
        chip.GestureRecognizers.Add(tap);
        return chip;
    }

    public async Task SayAsync(string phrase)
    {
        if (Ear is null) return;
        Ear.Cancel();
        await Ear.StartAsync(new SampleEngine(phrase, otherGuesses: OtherGuesses.GetValueOrDefault(phrase, [])));
    }
}
// /snippet:control.saythis
