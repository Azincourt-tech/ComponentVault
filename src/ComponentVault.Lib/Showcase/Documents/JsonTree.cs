using System.Text.Json;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;

namespace ComponentVault.Lib.Showcase.Documents;

// snippet:control.jsontree
/// <summary>
/// JSON em árvore: tocar numa linha abre ou fecha o que está dentro dela. Os filhos só são criados na primeira
/// vez que o nó abre, então um arquivo grande não pesa.
/// </summary>
public class JsonTree : ContentView
{
    private const int Page = 100; // itens por vez dentro de um nó

    private readonly VerticalStackLayout _rows = new() { Padding = new Thickness(0, 6) };
    private readonly List<Node> _nodes = [];
    private readonly List<TextPiece> _pieces = [];
    private double _size = 14;

    public JsonTree()
    {
        Content = _rows;
        Loaded += (_, _) => { ThemeColors.PaletteChanged -= OnPaletteChanged; ThemeColors.PaletteChanged += OnPaletteChanged; };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public IReadOnlyList<TextPiece> Pieces => _pieces;

    /// <summary>Falha com JsonException quando o texto não é um JSON válido; a mensagem diz a linha.</summary>
    public void Show(string json, int openLevels = 2, double size = 14)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        _size = size;
        _rows.Clear();
        _nodes.Clear();
        _pieces.Clear();
        Add(_rows, null, document.RootElement.Clone(), 0, openLevels);
    }

    /// <summary>Abre ou fecha todos os nós.</summary>
    public void SetAll(bool open)
    {
        // Abrir um nó cria outros: a lista cresce durante o laço.
        for (var i = 0; i < _nodes.Count && i < 2000; i++) _nodes[i].Set(open || i == 0);
    }

    private void Add(VerticalStackLayout target, string? name, JsonElement value, int depth, int openLevels)
    {
        var children = value.ValueKind switch
        {
            JsonValueKind.Object => value.EnumerateObject().Count(),
            JsonValueKind.Array => value.GetArrayLength(),
            _ => -1,
        };
        var parts = new List<(string, Action<Span, Func<string, Color>>)>();
        if (name is not null)
        {
            parts.Add((name, Paint("SyntaxAttribute")));
            parts.Add((": ", Paint("SyntaxPunctuation")));
        }
        parts.Add(value.ValueKind switch
        {
            JsonValueKind.Object => (children == 1 ? "{ 1 campo }" : $"{{ {children} campos }}", Paint("InkTertiary")),
            JsonValueKind.Array => (children == 1 ? "[ 1 item ]" : $"[ {children} itens ]", Paint("InkTertiary")),
            JsonValueKind.String => ($"\"{value.GetString()}\"", Paint("SyntaxString")),
            JsonValueKind.Number => (value.GetRawText(), Paint("SyntaxNumber")),
            _ => (value.GetRawText(), Paint("SyntaxKeyword")),
        });

        var label = new Label { FontFamily = "JetBrainsMono", FontSize = _size, VerticalOptions = LayoutOptions.Center };
        var row = new Grid
        {
            ColumnDefinitions = [new(20), new(GridLength.Star)],
            ColumnSpacing = 4,
            Padding = new Thickness(10 + depth * 18, 5, 12, 5),
            MinimumHeightRequest = children > 0 ? 36 : 28,
            BackgroundColor = Colors.Transparent,
        };
        row.Add(label, 1);
        target.Add(row);
        var piece = new TextPiece(label, this, parts);
        _pieces.Add(piece);
        piece.Paint();
        if (children <= 0) return;

        var chevron = new MauiIcon { Icon = FluentIcons.ChevronRight16, IconSize = 14, HeightRequest = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        chevron.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        row.Add(chevron);
        var inside = new VerticalStackLayout { IsVisible = false };
        target.Add(inside);

        var node = new Node(row, chevron, inside, piece.Text, () =>
        {
            var items = value.ValueKind == JsonValueKind.Object
                ? value.EnumerateObject().Select(p => (Name: p.Name, p.Value)).ToList()
                : [.. value.EnumerateArray().Select((v, i) => (Name: i.ToString(), Value: v))];
            Fill(0);

            void Fill(int from)
            {
                foreach (var (key, item) in items.Skip(from).Take(Page)) Add(inside, key, item, depth + 1, openLevels);
                if (from + Page >= items.Count) return;
                var more = new Label { Text = $"Mostrar mais ({items.Count - from - Page})", FontFamily = "JakartaSemiBold", FontSize = 14, Padding = new Thickness(34 + depth * 18, 10) };
                more.SetThemeColor(Label.TextColorProperty, "AccentText");
                more.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { inside.Remove(more); Fill(from + Page); }) });
                inside.Add(more);
            }
        });
        _nodes.Add(node);
        row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => node.Set(!node.IsOpen)) });
        node.Set(depth < openLevels, animated: false);
    }

    private static Action<Span, Func<string, Color>> Paint(string key) => (span, color) => span.TextColor = color(key);

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        foreach (var piece in _pieces) piece.Paint();
    }

    private sealed class Node(Grid row, MauiIcon chevron, VerticalStackLayout inside, string text, Action fill)
    {
        private bool _filled;

        public bool IsOpen { get; private set; }

        public void Set(bool open, bool animated = true)
        {
            if (open && !_filled) { _filled = true; fill(); }
            IsOpen = inside.IsVisible = open;
            SemanticProperties.SetDescription(row, text);
            Accessible.SetIsOpen(row, open);
            if (animated && !ReducedMotion.IsOn) _ = chevron.RotateToAsync(open ? 90 : 0, 140, Easing.CubicOut);
            else chevron.Rotation = open ? 90 : 0;
        }
    }
}
// /snippet:control.jsontree
