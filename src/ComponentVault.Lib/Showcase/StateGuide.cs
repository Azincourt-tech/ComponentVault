using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase;

/// <summary>Uma linha do <see cref="StateGuide"/>.</summary>
public sealed class GuideState
{
    public string Title { get; set; } = "";

    /// <summary>Uma frase, ou nada, quando o título já diz tudo.</summary>
    public string Text { get; set; } = "";
}

/// <summary>
/// Um exemplo do tamanho de um celular e, ao lado, o <see cref="StateGuide"/> dele. O guia só entra quando sobra lugar para os
/// dois: o mesmo exemplo aparece no card estreito da aba Lado a lado, e por isso a conta é com a largura daqui, e não com a da janela.
/// </summary>
public sealed class GuidedExample : Grid
{
    private const double Gap = 32;
    private const double NarrowestGuide = 240;

    public GuidedExample()
    {
        ColumnSpacing = Gap;
        SizeChanged += (_, _) => Arrange();
    }

    /// <summary>A largura do exemplo, a mesma do <c>Fit.MaxWidth</c> dele.</summary>
    public double ExampleWidth { get; set; } = 380;

    private void Arrange()
    {
        if (Width <= 0 || Children.OfType<StateGuide>().FirstOrDefault() is not { } guide) return;
        var fits = Width >= ExampleWidth + Gap + NarrowestGuide;
        if (fits == guide.IsVisible) return;

        ColumnDefinitions = fits ? [new(ExampleWidth), new(GridLength.Star)] : [];
        SetColumn((BindableObject)guide, fits ? 1 : 0);
        guide.IsVisible = fits;
    }
}

/// <summary>
/// Os estados de um exemplo, um por linha. Clicar leva o exemplo até aquele estado, o que no celular se faz com gesto. A linha
/// acesa é a que o exemplo diz (<see cref="Selected"/>), e nunca a clicada: assim, ela acompanha também o arrasto e o toque nele.
/// </summary>
[ContentProperty(nameof(States))]
public sealed class StateGuide : ContentView
{
    private readonly VerticalStackLayout _rows = new() { Spacing = 6 };
    private readonly Label _title = new() { Margin = new Thickness(16, 0, 16, 10) };
    private int _selected = -1;

    public StateGuide()
    {
        IsVisible = false; // quem mostra é o GuidedExample
        VerticalOptions = LayoutOptions.Center;
        _title.SetDynamicResource(StyleProperty, "FieldLabel");
        Accessible.SetIsGroup(_rows, true);
        Content = new VerticalStackLayout { Children = { _title, _rows } };
    }

    public List<GuideState> States { get; } = [];

    public string Title { get => _title.Text; set => _title.Text = value; }

    /// <summary>A legenda embaixo do exemplo que diz o mesmo que o guia: some enquanto ele está à vista.</summary>
    public VisualElement? Replaces { get; set; }

    /// <summary>A pessoa escolheu um estado. Quem usa leva o exemplo até ele, e o exemplo muda o <see cref="Selected"/>.</summary>
    public event EventHandler<int>? Picked;

    /// <summary>O estado em que o exemplo está, ou -1 quando não é nenhum deles.</summary>
    public int Selected
    {
        get => _selected;
        set
        {
            _selected = value;
            Paint();
        }
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName != nameof(IsVisible) || _rows is null) return;
        if (IsVisible && _rows.Count == 0) Build(); // no celular em pé o guia não aparece, e as linhas nem são montadas
        if (Replaces is { } caption) caption.IsVisible = !IsVisible;
    }

    private void Build()
    {
        for (var i = 0; i < States.Count; i++) _rows.Add(Row(States[i], i));
        Paint();
    }

    private Border Row(GuideState state, int index)
    {
        var lines = new VerticalStackLayout { Spacing = 2 };
        lines.Add(Line(state.Title, "CardTitle"));
        if (state.Text.Length > 0) lines.Add(Line(state.Text, "BodySmall"));

        var row = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Padding = new Thickness(16, 12), Content = lines };
        SemanticProperties.SetDescription(row, state.Title);
        SemanticProperties.SetHint(row, state.Text);
        Accessible.SetRole(row, TouchRole.Choice);
        Motion.SetPress(row, true);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Picked?.Invoke(this, index);
        row.GestureRecognizers.Add(tap);
        return row;
    }

    private static Label Line(string text, string style)
    {
        var line = new Label { Text = text };
        line.SetDynamicResource(StyleProperty, style);
        return line;
    }

    private void Paint()
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            var row = (Border)_rows[i];
            Accessible.SetIsOn(row, i == _selected);
            if (i == _selected)
            {
                row.SetThemeColor(BackgroundColorProperty, "AccentTint");
                continue;
            }
            row.RemoveDynamicResource(BackgroundColorProperty);
            row.BackgroundColor = Colors.Transparent;
        }
    }
}
