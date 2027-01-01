using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Layouts;
using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace ComponentVault.Lib.Showcase.Layouts;

[ShowcasePreview("layout.base")]
public partial class LayoutBasePreview : ContentView
{
    // snippet:layout.base.flex.code
    private Label? _picked;

    public LayoutBasePreview()
    {
        InitializeComponent();
        Fill(DirectionPicker, FlexDirection.Row);
        Fill(WrapPicker, FlexWrap.Wrap);
        Fill(JustifyPicker, FlexJustify.Start);
        Fill(ItemsPicker, FlexAlignItems.Start);
        Fill(ContentPicker, FlexAlignContent.Start);
        Fill(SelfPicker, FlexAlignSelf.Auto);
        Pick((Label)Flex.Children[1]);
    }

    private static void Fill<T>(Picker picker, T selected) where T : struct, Enum
    {
        picker.ItemsSource = Enum.GetValues<T>();
        picker.SelectedItem = selected;
    }

    private void OnFlexChanged(object? sender, EventArgs e)
    {
        if (DirectionPicker.SelectedItem is FlexDirection direction) Flex.Direction = direction;
        if (WrapPicker.SelectedItem is FlexWrap wrap) Flex.Wrap = wrap;
        if (JustifyPicker.SelectedItem is FlexJustify justify) Flex.JustifyContent = justify;
        if (ItemsPicker.SelectedItem is FlexAlignItems items) Flex.AlignItems = items;
        // Em fila que quebra, o item esticado só ganha tamanho se as linhas também esticarem: com outro AlignContent, o
        // MAUI dá zero a ele, e os blocos somem.
        var stretches = Flex.AlignItems == FlexAlignItems.Stretch && Flex.Wrap != FlexWrap.NoWrap;
        ContentPicker.IsEnabled = !stretches;
        ContentNote.IsVisible = stretches;
        if (stretches) ContentPicker.SelectedItem = FlexAlignContent.Stretch;
        if (ContentPicker.SelectedItem is FlexAlignContent content) Flex.AlignContent = content;
    }

    private void OnBlockTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Label block) Pick(block);
    }

    // Os controles passam a mostrar os valores do bloco tocado. Só depois ele vira o escolhido: antes disso,
    // cada controle que muda gravaria o valor no bloco anterior.
    private void Pick(Label block)
    {
        if (_picked is { } before) before.FontAttributes = FontAttributes.None;
        _picked = null;
        GrowStepper.Value = FlexLayout.GetGrow(block);
        ShrinkStepper.Value = FlexLayout.GetShrink(block);
        OrderStepper.Value = FlexLayout.GetOrder(block);
        SelfPicker.SelectedItem = FlexLayout.GetAlignSelf(block);
        block.FontAttributes = FontAttributes.Bold;
        ItemTitle.Text = TapWord.Say($"Só no bloco {block.Text[0]} (toque em outro para trocar)");
        _picked = block;
    }

    private void OnItemChanged(object? sender, EventArgs e)
    {
        if (_picked is not { } block) return;

        FlexLayout.SetGrow(block, (float)GrowStepper.Value);
        FlexLayout.SetShrink(block, (float)ShrinkStepper.Value);
        FlexLayout.SetOrder(block, (int)OrderStepper.Value);
        if (SelfPicker.SelectedItem is FlexAlignSelf self) FlexLayout.SetAlignSelf(block, self);
        ((IView)Flex).InvalidateMeasure(); // as propriedades de um item não refazem o layout sozinhas
    }
    // /snippet:layout.base.flex.code
}

[ShowcasePreview("layout.styled")]
public partial class LayoutStyledPreview : ContentView
{
    public LayoutStyledPreview() => InitializeComponent();

    // snippet:layout.styled.code
    // O controle deslizante só estreita o painel; quantas colunas usar é decisão dele (AutoColumns).
    private void OnPanelWidthChanged(object? sender, ValueChangedEventArgs e) => ResizePanel();

    private void OnPanelAreaSizeChanged(object? sender, EventArgs e) => ResizePanel();

    private void ResizePanel()
    {
        if (PanelArea.Width > 0) Panel.WidthRequest = PanelArea.Width * PanelWidth.Value;
    }

    private void OnPanelSizeChanged(object? sender, EventArgs e)
    {
        var columns = Panel.ColumnDefinitions.Count;
        PanelTitle.Text = columns <= 1 ? "Colunas que cabem na largura: 1" : $"Colunas que cabem na largura: {columns}";
    }
    // /snippet:layout.styled.code
}

[ShowcasePreview("layout.custom")]
public partial class LayoutCustomPreview : ContentView
{
    private static readonly string[] Notes =
    [
        "Levar água para o dia todo.", "O portão do parque fecha às 18h. Quem chegar depois entra pela guarita.", "Protetor solar",
        "Marina leva a corda; Rui, o fogareiro.", "Ponto de encontro: a padaria da praça, às 6h30, com o café já tomado.", "Lanterna com pilha nova.",
        "Se chover, a caminhada passa para domingo.",
    ];

    private static readonly string[] Topics =
        ["Cachoeira", "Mirante", "Fácil", "Com sombra", "Aceita cachorro", "Até 5 km", "Gruta", "Camping", "Bicicleta", "Pôr do sol", "Banheiro", "Estacionamento", "Criança pequena", "Travessia"];

    private readonly Random _random = new();
    private int _next;

    public LayoutCustomPreview()
    {
        InitializeComponent();
        for (var i = 0; i < 6; i++) Wall.Children.Add(Note());
        foreach (var topic in Topics) Flow.Children.Add(Chip(topic));
        Dial.Items =
        [
            new("Lápis", FluentIcons.Edit24), new("Texto", FluentIcons.TextFont24), new("Cor", FluentIcons.Color24), new("Recorte", FluentIcons.Crop24),
            new("Foto", FluentIcons.Image24), new("Desfazer", FluentIcons.ArrowUndo24), new("Camadas", FluentIcons.Layer24), new("Apagar", FluentIcons.Delete24),
        ];
    }

    // snippet:layout.custom.code
    // Tirar e pôr de volta na outra ordem basta: o layout lembra onde cada um estava e o faz deslizar até o lugar novo.
    private void OnShuffleClicked(object? sender, EventArgs e)
    {
        var notes = Wall.Children.ToArray();
        _random.Shuffle(notes);
        Wall.Children.Clear();
        foreach (var note in notes) Wall.Children.Add(note);
    }

    private void OnAddNoteClicked(object? sender, EventArgs e) => Wall.Children.Insert(0, Note());

    private void OnRemoveNoteClicked(object? sender, EventArgs e)
    {
        if (Wall.Children.Count > 1) Wall.Children.RemoveAt(0);
    }

    private void OnFlowAlignChanged(object? sender, int index) => Flow.Align = index / 2.0;

    private void OnHiddenChanged(object? sender, EventArgs e) => ShowFlowMore();

    private void OnFlowMoreClicked(object? sender, EventArgs e)
    {
        Flow.MaxLines = Flow.Hidden > 0 ? int.MaxValue : 2;
        ShowFlowMore();
    }

    // Numa janela larga tudo cabe em duas linhas, e o botão não tem o que fazer.
    private void ShowFlowMore()
    {
        FlowMore.IsVisible = Flow.Hidden > 0 || Flow.MaxLines > 2;
        FlowMore.Text = Flow.Hidden > 0 ? $"Mais {Flow.Hidden}" : "Mostrar menos";
    }

    private void OnDialBackClicked(object? sender, EventArgs e) => Dial.Step(-1);

    private void OnDialNextClicked(object? sender, EventArgs e) => Dial.Step(1);
    // /snippet:layout.custom.code

    private Border Note()
    {
        var label = new Label { Text = Notes[_next++ % Notes.Length], LineHeight = 1.35 };
        label.SetDynamicResource(StyleProperty, "BodySmall");
        label.SetThemeColor(Label.TextColorProperty, "Ink");
        var note = new Border { Padding = 14, Content = label };
        note.SetDynamicResource(StyleProperty, "Card");
        return note;
    }

    private static Border Chip(string text)
    {
        var label = new Label { Text = text, LineHeight = 1, VerticalOptions = LayoutOptions.Center };
        label.SetDynamicResource(StyleProperty, "BodySmall");
        var chip = new Border { Padding = new Thickness(14, 9), StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 10 }, Content = label };
        chip.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        chip.SetThemeBrush(Border.StrokeProperty, "Hairline");
        return chip;
    }
}

[ShowcasePreview("layout.toolkit")]
public partial class LayoutToolkitPreview : ContentView
{
    private static readonly DockPosition[] Sides = [DockPosition.Top, DockPosition.Bottom, DockPosition.Left, DockPosition.Right];
    private static readonly int[] Limits = [2, 3, 4, int.MaxValue];
    private string _typed = "";

    public LayoutToolkitPreview()
    {
        InitializeComponent();
        foreach (var key in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "⌫" }) Keys.Children.Add(Key(key));
        for (var i = 0; i < 7; i++) Tiles.Children.Add(Tile());
    }

    // snippet:layout.toolkit.code
    private void OnBarSideChanged(object? sender, int index)
    {
        DockLayout.SetDockPosition(Bar, Sides[index]);
        ((IView)Dock).InvalidateMeasure(); // trocar a borda de um filho não refaz o layout sozinho
    }

    private void OnGapChanged(object? sender, ValueChangedEventArgs e)
    {
        Dock.HorizontalSpacing = Dock.VerticalSpacing = Math.Round(e.NewValue);
        GapText.Text = $"Vão: {Dock.HorizontalSpacing:0}";
    }

    private void OnExpandToggled(object? sender, ToggledEventArgs e) => Dock.ShouldExpandLastChild = e.Value;

    private void OnColumnLimitChanged(object? sender, int index) => Tiles.MaxColumns = Limits[index];

    private void OnAddTileClicked(object? sender, EventArgs e) => Tiles.Children.Add(Tile());

    private void OnRemoveTileClicked(object? sender, EventArgs e)
    {
        if (Tiles.Children.Count > 1) Tiles.Children.RemoveAt(Tiles.Children.Count - 1);
    }

    // O UniformItemsLayout não tem vão entre as células: cada uma traz a própria folga.
    private Grid Key(string text)
    {
        var button = new Button { Text = text, FontSize = 19, MinimumHeightRequest = 52 };
        button.SetDynamicResource(StyleProperty, "SecondaryButton");
        SemanticProperties.SetDescription(button, text switch { "C" => "Limpar", "⌫" => "Apagar", _ => text });
        button.Clicked += (_, _) =>
        {
            _typed = text switch { "C" => "", "⌫" => _typed.Length > 0 ? _typed[..^1] : "", _ when _typed.Length < 10 => _typed + text, _ => _typed };
            Typed.Text = _typed.Length == 0 ? "0" : _typed;
        };
        return new Grid { Padding = 4, Children = { button } };
    }
    // /snippet:layout.toolkit.code

    private Grid Tile()
    {
        var label = new Label { Text = $"{Tiles.Children.Count + 1}", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        label.SetDynamicResource(StyleProperty, "CardTitle");
        var tile = new Border { HeightRequest = 56, MinimumWidthRequest = 72, Content = label };
        tile.SetDynamicResource(StyleProperty, "Card");
        return new Grid { Padding = 4, Children = { tile } };
    }
}

[ShowcasePreview("layout.uranium")]
public partial class LayoutUraniumPreview : ContentView
{
    private static readonly string[] Colors = ["#FFBA08", "#F48C06", "#E85D04", "#DC2F02", "#9D0208", "#370617"];
    private static readonly int[] Counts = [2, 3, 6];
    private readonly HashSet<string> _chosen = [];

    public LayoutUraniumPreview()
    {
        InitializeComponent();
        // snippet:layout.uranium.code
        for (var i = 0; i < 24; i++) Seats.Children.Add(Seat($"{(char)('A' + i / 6)}{i % 6 + 1}"));
        foreach (var color in Colors)
            Swatches.Children.Add(new Border { BackgroundColor = Color.FromArgb(color), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 } });
        // /snippet:layout.uranium.code
    }

    private Border Seat(string name)
    {
        var label = new Label { Text = name, FontSize = 13, FontFamily = "JakartaSemiBold", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
        var seat = new Border { StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 10 }, Content = label };
        void Show()
        {
            var on = _chosen.Contains(name);
            seat.SetThemeColor(BackgroundColorProperty, on ? "Accent" : "SurfaceAlt");
            seat.SetThemeBrush(Border.StrokeProperty, on ? "Accent" : "Hairline");
            label.SetThemeColor(Label.TextColorProperty, on ? "OnAccent" : "InkSecondary");
            SemanticProperties.SetDescription(seat, on ? $"Lugar {name}, escolhido" : $"Lugar {name}, livre");
        }
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (!_chosen.Remove(name)) _chosen.Add(name);
            Show();
            SeatTitle.Text = _chosen.Count == 0 ? "Escolher lugares (GridLayout)" : string.Join(", ", _chosen.Order());
        };
        seat.GestureRecognizers.Add(tap);
        Show();
        return seat;
    }

    // snippet:layout.uranium.columns
    // O GridLayout só refaz as linhas e as colunas: quem já está nele fica onde entrou, e a posição nova é por sua conta.
    private void OnColumnsChanged(object? sender, int index)
    {
        var columns = Counts[index];
        Swatches.ColumnCount = columns;
        Swatches.RowCount = Colors.Length / columns;
        for (var i = 0; i < Swatches.Children.Count; i++)
        {
            Swatches.SetRow(Swatches.Children[i], i / columns);
            Swatches.SetColumn(Swatches.Children[i], i % columns);
        }
    }
    // /snippet:layout.uranium.columns
}
