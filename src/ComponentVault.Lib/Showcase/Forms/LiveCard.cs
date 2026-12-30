using System.ComponentModel;
using ComponentVault.Lib.Showcase.Cards;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:control.livecard
/// <summary>
/// O cartão que se preenche enquanto a pessoa digita: ela confere com o de verdade na mão. A cor vem da
/// bandeira, e o cartão vira quando o campo do código recebe o foco, porque é lá atrás que ele está.
/// </summary>
public class LiveCard : ContentView
{
    // Degradê de cada bandeira. São cores próprias, sem logotipo: a marca aparece só escrita.
    private static readonly Dictionary<CardBrand, (string Name, string From, string To)> Looks = new()
    {
        [CardBrand.Unknown] = ("", "#2A3140", "#12161F"),
        [CardBrand.Visa] = ("Visa", "#24457A", "#0B1A33"),
        [CardBrand.Mastercard] = ("Mastercard", "#9D2B08", "#370617"),
        [CardBrand.Amex] = ("American Express", "#11695F", "#062B2B"),
        [CardBrand.Elo] = ("Elo", "#4A3A12", "#0F0D07"),
        [CardBrand.Hipercard] = ("Hipercard", "#8E1220", "#33040C"),
    };

    private readonly FlipCard _flip = new();
    private readonly Label _number = Text("JetBrainsMono", 20);
    private readonly Label _holder = Text("JakartaMedium", 14);
    private readonly Label _expiry = Text("JetBrainsMono", 14);
    private readonly Label _brand = Text("JakartaBold", 16);
    private readonly Label _code = new() { FontFamily = "JetBrainsMono", FontSize = 16, TextColor = Color.FromArgb("#12161F"), VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.End };
    private readonly Border _front;
    private readonly Border _back;
    private CardForm? _form;
    private CardBrand _shown = (CardBrand)(-1);
    private bool _wantsBack;

    public LiveCard()
    {
        _holder.LineBreakMode = LineBreakMode.TailTruncation;
        _number.HorizontalOptions = LayoutOptions.Start;

        var chip = new Border
        {
            WidthRequest = 40, HeightRequest = 30, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 7 },
            HorizontalOptions = LayoutOptions.Start,
            Background = new LinearGradientBrush([new(Color.FromArgb("#FFE3A1"), 0), new(Color.FromArgb("#C98A12"), 1)], new Point(0, 0), new Point(1, 1)),
        };
        _brand.HorizontalOptions = LayoutOptions.End;
        var front = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnDefinitions = [new(), new(GridLength.Auto)], ColumnSpacing = 12 };
        front.Add(chip);
        front.Add(_brand, 1);
        front.Add(_number, 0, 1);
        Grid.SetColumnSpan(_number, 2);
        front.Add(new VerticalStackLayout { Spacing = 2, Children = { Caption("Nome"), _holder } }, 0, 2);
        front.Add(new VerticalStackLayout { Spacing = 2, Children = { Caption("Validade"), _expiry } }, 1, 2);

        // Atrás: a tarja e a faixa branca com o código.
        var back = new Grid { RowDefinitions = [new(40), new(GridLength.Star)], RowSpacing = 14 };
        back.Add(new BoxView { Color = Color.FromArgb("#0A0B0E"), Margin = new Thickness(-20, 0) });
        back.Add(new VerticalStackLayout
        {
            Spacing = 6,
            Children =
            {
                Caption("Código de segurança"),
                new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 6 }, BackgroundColor = Color.FromArgb("#F3EEE4"), HeightRequest = 38, Padding = new Thickness(12, 0), Content = _code },
            },
        }, 0, 1);

        _flip.Front = _front = Face(front);
        _flip.Back = _back = Face(back);
        _flip.GestureRecognizers.Clear(); // quem vira é o foco do campo, e não o toque
        Content = _flip;
        AutomationProperties.SetExcludedWithChildren(_flip, true); // é um desenho do que está nos campos: um resumo basta
        Accessible.SetRole(this, TouchRole.Image);
        // Proporção de um cartão de verdade: 85,6 x 54 mm.
        SizeChanged += (_, _) => { if (Width > 0) HeightRequest = Math.Round(Width / 1.586); };
        BindingContextChanged += (_, _) => Connect();
        Render();
    }

    /// <summary>Mostra o verso. Mudanças no meio do giro valem quando ele termina.</summary>
    public async void ShowBack(bool back)
    {
        _wantsBack = back;
        for (var tries = 0; _flip.IsFlipped != _wantsBack && tries < 4; tries++)
        {
            await _flip.FlipAsync();
            if (_flip.IsFlipped != _wantsBack) await Task.Delay(120);
        }
    }

    private void Connect()
    {
        if (_form is not null) _form.PropertyChanged -= OnFormChanged;
        _form = BindingContext as CardForm;
        if (_form is not null) _form.PropertyChanged += OnFormChanged;
        Render();
    }

    private void OnFormChanged(object? sender, PropertyChangedEventArgs e) => Render();

    private void Render()
    {
        var brand = _form?.Brand ?? CardBrand.Unknown;
        _number.Text = Fill(_form?.Number, brand == CardBrand.Amex ? "•••• •••••• •••••" : "•••• •••• •••• ••••");
        _holder.Text = string.IsNullOrWhiteSpace(_form?.Holder) ? "Como está no cartão" : _form.Holder.ToUpperInvariant();
        _expiry.Text = Fill(_form?.Expiry, "MM/AA");
        _code.Text = Fill(_form?.Code, new string('•', CardRules.CodeLength(brand)));
        var name = brand == CardBrand.Unknown ? "Cartão" : $"Cartão {Looks[brand].Name}";
        SemanticProperties.SetDescription(this, _form?.Number is { Length: > 14 } number ? $"{name}, final {number[^4..]}" : $"{name}, por preencher");

        if (brand == _shown) return;
        _shown = brand;
        _brand.Text = Looks[brand].Name;
        // Um pincel para cada face: no MAUI, um pincel só pode ter um dono.
        (_front.Background, _back.Background) = (Paint(brand), Paint(brand));
        if (Handler is null || ReducedMotion.IsOn) return;
        _brand.Opacity = 0;
        _ = _brand.FadeToAsync(1, 240);
    }

    // O que falta digitar continua desenhado: a pessoa vê quantos números ainda vêm.
    private static string Fill(string? typed, string empty) =>
        string.IsNullOrEmpty(typed) ? empty : typed.Length >= empty.Length ? typed : typed + empty[typed.Length..];

    private static LinearGradientBrush Paint(CardBrand brand) =>
        new([new(Color.FromArgb(Looks[brand].From), 0), new(Color.FromArgb(Looks[brand].To), 1)], new Point(0, 0), new Point(1, 1));

    private static Border Face(View content) => new()
    {
        StrokeThickness = 1,
        Stroke = new SolidColorBrush(Colors.White.WithAlpha(0.14f)),
        StrokeShape = new RoundRectangle { CornerRadius = 18 },
        Padding = 20,
        Content = content,
    };

    private static Label Text(string font, double size) =>
        new() { FontFamily = font, FontSize = size, TextColor = Colors.White, FontAutoScalingEnabled = false, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap };

    private static Label Caption(string text) =>
        new() { Text = text, FontFamily = "JakartaRegular", FontSize = 12, FontAutoScalingEnabled = false, TextColor = Colors.White.WithAlpha(0.72f) };
}
// /snippet:control.livecard
