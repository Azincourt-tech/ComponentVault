using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:control.moneyfield
/// <summary>
/// Valor em reais, grande, com os números entrando pela direita. O cursor fica sempre no fim: corrigir
/// é apagar, como na maquininha. O texto encolhe conforme cresce, em vez de cortar.
/// </summary>
public class MoneyField : ContentView
{
    public static readonly BindableProperty CentsProperty = BindableProperty.Create(
        nameof(Cents), typeof(long), typeof(MoneyField), 0L, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((MoneyField)b).Render());

    private readonly BorderlessEntry _input = new()
    {
        Keyboard = Keyboard.Numeric, ReturnType = ReturnType.Done, FontFamily = "JakartaBold", FontSize = 44, FontAutoScalingEnabled = false,
        BackgroundColor = Colors.Transparent, VerticalOptions = LayoutOptions.Center, IsTextPredictionEnabled = false,
    };
    private readonly Label _symbol = new() { Text = "R$", FontFamily = "JakartaSemiBold", FontSize = 22, FontAutoScalingEnabled = false, VerticalOptions = LayoutOptions.Center };
    private readonly BoxView _line = new() { HeightRequest = 2 };

    public MoneyField()
    {
        _symbol.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        SemanticProperties.SetHint(_input, "Valor em reais");
        _input.TextChanged += OnTextChanged;
        _input.Focused += (_, _) => { Paint(); ToEnd(); };
        _input.Unfocused += (_, _) => Paint();
        var row = new Grid { ColumnSpacing = 10, HeightRequest = 68, ColumnDefinitions = [new(GridLength.Auto), new()] };
        row.Add(_symbol);
        row.Add(_input, 1);
        Content = new VerticalStackLayout { Children = { row, _line } };
        Render();
        Paint();
    }

    /// <summary>Em centavos: dinheiro em <c>double</c> perde precisão.</summary>
    public long Cents { get => (long)GetValue(CentsProperty); set => SetValue(CentsProperty, value); }

    public void Hide() => _input.Unfocus();

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        var cents = MoneyInput.Cents(e.NewTextValue);
        if (MoneyInput.Format(cents) == e.NewTextValue) { Cents = cents; return; }
        Dispatcher.Dispatch(() =>
        {
            if (_input.Text != e.NewTextValue) return;
            Cents = cents;
            Render(); // o mesmo valor também precisa voltar à forma certa (apagar a vírgula, por exemplo)
        });
    }

    private void Render()
    {
        var text = MoneyInput.Format(Cents);
        if (_input.Text != text) _input.Text = text;
        _input.FontSize = text.Length switch { <= 8 => 44, <= 10 => 36, _ => 30 };
        _input.SetThemeColor(Entry.TextColorProperty, Cents == 0 ? "InkTertiary" : "Ink");
        ToEnd();
    }

    private void ToEnd()
    {
        if (_input.IsFocused) _input.CursorPosition = _input.Text?.Length ?? 0;
    }

    private void Paint() => _line.SetThemeColor(BoxView.ColorProperty, _input.IsFocused ? "Accent" : "HairlineStrong");
}
// /snippet:control.moneyfield
