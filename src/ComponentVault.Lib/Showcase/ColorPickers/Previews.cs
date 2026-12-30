using System.Globalization;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.ColorPickers;

[ShowcasePreview("colorpicker.base")]
public partial class ColorPickerBasePreview : ContentView
{
    public ColorPickerBasePreview() => InitializeComponent();

    // snippet:colorpicker.base.code
    private void OnChannelChanged(object? sender, ValueChangedEventArgs e)
    {
        var color = Color.FromRgb((int)Red.Value, (int)Green.Value, (int)Blue.Value);
        Preview.Color = color;
        HexLabel.Text = color.ToArgbHex(); // #RRGGBB
    }
    // /snippet:colorpicker.base.code
}

[ShowcasePreview("colorpicker.styled")]
public partial class ColorPickerStyledPreview : ContentView
{
    // As cores da marca (Fiery Red Sunset) e alguns neutros.
    private static readonly (string Hex, string Name)[] Palette =
    [
        ("#FFBA08", "Amber Flame"), ("#FAA307", "Orange"), ("#F48C06", "Deep Saffron"), ("#E85D04", "Cayenne"),
        ("#DC2F02", "Red Ochre"), ("#D00000", "Vermelho"), ("#9D0208", "Carmim"), ("#6A040F", "Oxblood"),
        ("#14A394", "Verde-água"), ("#8B93A1", "Aço"), ("#370617", "Vinho"), ("#03071E", "Ink Black"),
    ];

    private readonly List<(Border Swatch, MauiIcon Check, Color Color)> _swatches = [];
    private Color _selected = Color.FromArgb("#E85D04");

    public ColorPickerStyledPreview()
    {
        InitializeComponent();
        BuildSwatches();
        Adaptive.Current.ClassChanged += OnWidthClassChanged;
        Unloaded += (_, _) => Adaptive.Current.ClassChanged -= OnWidthClassChanged;
        Select(_selected);
    }

    private void OnWidthClassChanged(object? sender, EventArgs e) => LayoutSwatches();

    private void BuildSwatches()
    {
        foreach (var (hex, name) in Palette)
        {
            var color = Color.FromArgb(hex);
            var check = new MauiIcon
            {
                Icon = FluentIcons.Checkmark20, IconSize = 18, IconColor = ReadableOn(color),
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, IsVisible = false,
            };
            var swatch = new Border
            {
                HeightRequest = 40, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 0, BackgroundColor = color, Content = check,
            };
            Motion.SetPress(swatch, true);
            SemanticProperties.SetDescription(swatch, name);
            Accessible.SetRole(swatch, TouchRole.Choice);
            swatch.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Select(color)) });
            _swatches.Add((swatch, check, color));
        }
        LayoutSwatches();
    }

    // Seis colunas no celular e doze com mais espaço: as amostras crescem com a largura, sem tamanho fixo.
    private void LayoutSwatches()
    {
        var columns = Adaptive.Current.IsCompact ? 6 : 12;
        SwatchGrid.Clear();
        SwatchGrid.ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        SwatchGrid.RowDefinitions = [.. Enumerable.Range(0, (_swatches.Count + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var i = 0; i < _swatches.Count; i++) SwatchGrid.Add(_swatches[i].Swatch, i % columns, i / columns);
    }

    private void Select(Color color)
    {
        _selected = color;
        foreach (var (swatch, check, swatchColor) in _swatches)
        {
            var chosen = swatchColor.ToArgbHex() == color.ToArgbHex();
            check.IsVisible = chosen;
            Accessible.SetIsOn(swatch, chosen);
            swatch.StrokeThickness = chosen ? 3 : 0;
            if (chosen) swatch.SetThemeBrush(Border.StrokeProperty, "Ink");
        }
        Chosen.BackgroundColor = color;
        HexEntry.Text = Hex(color);
        HexHint.Text = Palette.FirstOrDefault(p => Color.FromArgb(p.Hex).ToArgbHex() == color.ToArgbHex()).Name ?? "Cor personalizada";
        HexHint.SetThemeColor(Label.TextColorProperty, "InkTertiary");
        FieldFrames.Apply(HexFrame, HexEntry.IsFocused);
    }

    private void OnHexFocused(object? sender, FocusEventArgs e) => FieldFrames.Apply(HexFrame, true);

    private void OnHexUnfocused(object? sender, FocusEventArgs e) => ApplyHex();

    private void OnHexCompleted(object? sender, EventArgs e) => ApplyHex();

    // Hexadecimal inválido: a moldura e o aviso ficam na cor de perigo, e a cor escolhida não muda.
    private void ApplyHex()
    {
        var text = (HexEntry.Text ?? "").Trim();
        if (!text.StartsWith('#')) text = "#" + text;
        if (text.Length == 7 && int.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
        {
            Select(Color.FromArgb(text));
            return;
        }
        FieldFrames.Apply(HexFrame, false, "Danger");
        HexHint.Text = "Use seis dígitos, como #E85D04.";
        HexHint.SetThemeColor(Label.TextColorProperty, "DangerText");
    }

    internal static string Hex(Color color) => color.ToArgbHex(); // #RRGGBB, sem a transparência

    internal static Color ReadableOn(Color background) =>
        Contrast(background, Colors.White) >= Contrast(background, Colors.Black) ? Colors.White : Colors.Black;

    // Contraste do WCAG entre duas cores: (L1 + 0,05) / (L2 + 0,05), com a luminância relativa de cada uma.
    internal static double Contrast(Color a, Color b)
    {
        static double Channel(float c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        static double Luminance(Color c) => 0.2126 * Channel(c.Red) + 0.7152 * Channel(c.Green) + 0.0722 * Channel(c.Blue);
        var (l1, l2) = (Luminance(a), Luminance(b));
        return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
    }
}

[ShowcasePreview("colorpicker.custom")]
public partial class ColorPickerCustomPreview : ContentView
{
    public ColorPickerCustomPreview()
    {
        InitializeComponent();
        OnColorChanged(this, Picker.Color);
    }

    // snippet:colorpicker.custom.code
    private void OnColorChanged(object? sender, Color color)
    {
        var text = ColorPickerStyledPreview.ReadableOn(color);
        var ratio = ColorPickerStyledPreview.Contrast(color, text);
        Sample.BackgroundColor = color;
        SampleText.TextColor = text;
        HexLabel.Text = ColorPickerStyledPreview.Hex(color);
        var level = ratio >= 7 ? "AAA" : ratio >= 4.5 ? "AA" : ratio >= 3 ? "só texto grande" : "ilegível";
        ContrastLabel.Text = $"Texto {(text == Colors.White ? "branco" : "preto")} {ratio.ToString("0.0", CultureInfo.GetCultureInfo("pt-BR"))}:1 · {level}";
    }
    // /snippet:colorpicker.custom.code
}
