using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:form.passwordmeter
/// <summary>
/// Força da senha e o que falta nela. Quatro barras e quatro itens que se marcam enquanto a pessoa
/// digita: a cor nunca é a única pista, porque cada item também troca o sinal.
/// </summary>
public class PasswordMeter : ContentView
{
    public static readonly BindableProperty CheckProperty = BindableProperty.Create(
        nameof(Check), typeof(PasswordCheck), typeof(PasswordMeter), null, propertyChanged: (b, _, _) => ((PasswordMeter)b).Update());

    private static readonly string[] Names = [$"{PasswordCheck.Minimum} caracteres ou mais", "Maiúscula e minúscula", "Um número", "Um símbolo (opcional)"];

    private readonly BoxView[] _bars = new BoxView[4];
    private readonly Label[] _items = new Label[4];
    private readonly Label _verdict = new() { FontFamily = "JakartaMedium", FontSize = 13, LineBreakMode = LineBreakMode.NoWrap };

    public PasswordMeter()
    {
        var top = new Grid { ColumnSpacing = 6, ColumnDefinitions = [new(), new(), new(), new(), new(GridLength.Auto)] };
        var list = new Grid { ColumnSpacing = 12, RowSpacing = 6, ColumnDefinitions = [new(), new()], RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)] };
        for (var i = 0; i < 4; i++)
        {
            _bars[i] = new BoxView { HeightRequest = 4, CornerRadius = 2, VerticalOptions = LayoutOptions.Center };
            _items[i] = new Label { FontFamily = "JakartaRegular", FontSize = 13 };
            top.Add(_bars[i], i);
            list.Add(_items[i], i % 2, i / 2);
        }
        _verdict.Margin = new Thickness(6, 0, 0, 0);
        top.Add(_verdict, 4);
        Content = new VerticalStackLayout { Spacing = 10, Children = { top, list } };
        Update();
    }

    public PasswordCheck? Check { get => (PasswordCheck?)GetValue(CheckProperty); set => SetValue(CheckProperty, value); }

    private void Update()
    {
        var check = Check ?? PasswordCheck.Of("");
        var (color, text, textColor) = check switch
        {
            { Guessable: true } => ("Danger", "Fácil de adivinhar", "DangerText"),
            { Score: 0 } => ("HairlineStrong", "Força da senha", "InkTertiary"),
            { Score: 1 } => ("Danger", "Fraca", "DangerText"),
            { Score: 2 } => ("Warning", "Razoável", "WarningText"),
            { Score: 3 } => ("Success", "Boa", "SuccessText"),
            _ => ("Success", "Forte", "SuccessText"),
        };
        for (var i = 0; i < 4; i++) _bars[i].SetThemeColor(BoxView.ColorProperty, i < check.Score ? color : "HairlineStrong");
        _verdict.Text = text;
        _verdict.SetThemeColor(Label.TextColorProperty, textColor);

        bool[] done = [check.Long, check.Letters, check.Number, check.Symbol];
        for (var i = 0; i < 4; i++)
        {
            _items[i].Text = $"{(done[i] ? "✓" : "·")}  {Names[i]}";
            _items[i].SetThemeColor(Label.TextColorProperty, done[i] ? "SuccessText" : "InkSecondary");
            SemanticProperties.SetDescription(_items[i], $"{Names[i]}: {(done[i] ? "certo" : "falta")}");
        }
    }
}
// /snippet:form.passwordmeter
