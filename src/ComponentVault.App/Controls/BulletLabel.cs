namespace ComponentVault.App.Controls;

/// <summary>
/// Item de lista: um ponto e o texto ao lado, sem o texto passar por baixo do ponto quando quebra a linha. É o
/// marcador de todas as listas do app. O ponto usa o estilo do texto, para ficar no meio da linha em qualquer letra.
/// </summary>
public sealed class BulletLabel : Grid
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(BulletLabel), null,
        propertyChanged: (b, _, n) => ((BulletLabel)b)._text.Text = (string?)n);

    public static readonly BindableProperty TextStyleProperty = BindableProperty.Create(
        nameof(TextStyle), typeof(Style), typeof(BulletLabel), null,
        propertyChanged: (b, _, n) => ((BulletLabel)b)._text.Style = ((BulletLabel)b)._dot.Style = (Style?)n);

    private readonly Label _dot = new() { Text = "•" };
    private readonly Label _text = new();

    public BulletLabel()
    {
        ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)];
        ColumnSpacing = 10;
        AutomationProperties.SetIsInAccessibleTree(_dot, false);
        this.Add(_dot);
        this.Add(_text, 1);
    }

    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Style? TextStyle
    {
        get => (Style?)GetValue(TextStyleProperty);
        set => SetValue(TextStyleProperty, value);
    }
}
