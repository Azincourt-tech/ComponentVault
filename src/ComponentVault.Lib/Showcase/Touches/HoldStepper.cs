using System.Globalization;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.holdstepper
/// <summary>
/// Número com − e +: um toque anda um, e segurar repete cada vez mais rápido e, depois, de 5 em 5 e de 10 em 10.
/// Quem dita o ritmo é o <see cref="HoldPace"/>.
/// </summary>
public class HoldStepper : ContentView
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(int), typeof(HoldStepper), 0, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((HoldStepper)b).Show());

    private readonly Label _value = new() { FontFamily = "JakartaBold", FontSize = 34, HorizontalTextAlignment = TextAlignment.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Label _pace = new() { HorizontalTextAlignment = TextAlignment.Center };
    private readonly Button _minus;
    private readonly Button _plus;
    private readonly IDispatcherTimer _timer;
    private bool _pressed;
    private int _direction;
    private int _repeat;

    public HoldStepper()
    {
        _timer = Dispatcher.CreateTimer();
        _timer.Tick += (_, _) => Repeat();

        _minus = Side("−", "Diminuir", -1);
        _plus = Side("+", "Aumentar", 1);
        _value.SetThemeColor(Label.TextColorProperty, "Ink");
        _pace.SetDynamicResource(StyleProperty, "BodySmall");
        var middle = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { _value, _pace } };
        Grid.SetColumn(middle, 1);
        Grid.SetColumn(_plus, 2);
        Content = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12, Children = { _minus, middle, _plus } };
        Unloaded += (_, _) => Stop();
        Show();
    }

    public int Minimum { get; set; }
    public int Maximum { get; set; } = 999;
    public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, Math.Clamp(value, Minimum, Maximum)); }

    private Button Side(string text, string description, int direction)
    {
        var button = new Button { Text = text, WidthRequest = 56, HeightRequest = 56, Padding = 0, FontSize = 26 };
        button.SetDynamicResource(StyleProperty, "SecondaryButton");
        SemanticProperties.SetDescription(button, description);
        // O Released também chega quando a rolagem toma o gesto: o número nunca fica andando sozinho.
        button.Pressed += (_, _) => { _pressed = true; Start(direction); };
        button.Released += (_, _) => Stop();
        // O leitor de tela e o teclado clicam sem apertar: sem isto, o botão não fazia nada para eles.
        button.Clicked += (_, _) =>
        {
            if (!_pressed) { _direction = direction; Move(1); Stop(); }
            _pressed = false;
        };
        return button;
    }

    private void Start(int direction)
    {
        (_direction, _repeat) = (direction, 0);
        Move(1);
        // Um relógio que se repete, com a espera trocada a cada volta: no Android, chamar Start dentro do Tick não faz nada.
        _timer.Stop();
        _timer.Interval = TimeSpan.FromMilliseconds(HoldPace.Wait(0));
        _timer.Start();
    }

    private void Stop()
    {
        _timer.Stop();
        _direction = 0;
        Show();
    }

    private void Repeat()
    {
        if (_direction == 0) return;
        _repeat++;
        Move(HoldPace.Step(_repeat, Value));
        if (Value == Minimum || Value == Maximum) Stop();
        else _timer.Interval = TimeSpan.FromMilliseconds(HoldPace.Wait(_repeat));
    }

    private void Move(int step)
    {
        var before = Value;
        Value += _direction * step;
        if (Value != before && Value % 10 == 0) Haptics.Tick();
        Show();
    }

    private void Show()
    {
        _value.Text = Value.ToString(CultureInfo.CurrentCulture);
        var step = HoldPace.Step(_repeat, Value);
        _pace.Text = _direction == 0 || _repeat == 0 ? OperatingSystem.IsWindows() ? "clique ou segure" : "toque ou segure" : step == 1 ? "de um em um" : $"de {step} em {step}";
        _minus.IsEnabled = Value > Minimum;
        _plus.IsEnabled = Value < Maximum;
    }
}
// /snippet:control.holdstepper
