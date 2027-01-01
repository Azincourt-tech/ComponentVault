using System.Globalization;
using ComponentVault.Core.Models;
using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Showcase;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.App.Controls;

/// <summary>Instancia a View de preview registrada para a variante (atributo [ShowcasePreview]).</summary>
public sealed class PreviewHost : ContentView
{
    public static readonly BindableProperty VariantIdProperty = BindableProperty.Create(
        nameof(VariantId), typeof(string), typeof(PreviewHost), null,
        propertyChanged: (b, _, n) => ((PreviewHost)b).Load((string?)n));

    public string? VariantId
    {
        get => (string?)GetValue(VariantIdProperty);
        set => SetValue(VariantIdProperty, value);
    }

    /// <summary>
    /// A explicação que o preview traz no fim (estilo <c>PreviewNote</c>). Ela sai do preview, e quem o mostra decide
    /// onde pôr: o Detalhe a escreve embaixo da moldura; no Apresentar e no Lado a lado ela não aparece.
    /// </summary>
    public string? Note { get; private set; }

    public event EventHandler? NoteChanged;

    private int _loadVersion;

    public PreviewHost()
    {
        // O Loaded pode chegar mais de uma vez: tira antes de pôr, para não assinar em dobro.
        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            ThemeColors.PaletteChanged += OnPaletteChanged;
        };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    // Componentes de biblioteca (Syncfusion, UraniumUI, Sharpnado...) leem as cores do tema ao serem
    // montados e não acompanham a troca: no Escuro, o calendário e os campos ficavam com texto escuro
    // sobre fundo escuro. Esses previews são montados de novo quando a paleta muda. Os níveis Base,
    // Estilizado e Custom acompanham sozinhos e mantêm o que a pessoa já tinha feito neles.
    private static readonly string[] OwnTiers = [".base", ".styled", ".custom"];

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        if (VariantId is { } id && !OwnTiers.Any(t => id.EndsWith(t, StringComparison.Ordinal))) Load(id);
    }

    private async void Load(string? variantId)
    {
        var version = ++_loadVersion;

        // Transição de troca de nível: sai em 120ms, entra subindo 10px em 260ms.
        if (Content is not null && Handler is not null)
        {
            await Content.FadeToAsync(0, 120, Easing.CubicIn);
            if (version != _loadVersion) return; // outra troca chegou no meio
        }

        var next = Build(variantId);
        Note = next is null ? null : TakeNote(next);
        if (next is not null) MarkTitles(next);
        NoteChanged?.Invoke(this, EventArgs.Empty);
        if (next is null)
        {
            Content = null;
            return;
        }

#if ANDROID
        if (Content is not null) MemoryCare.Tidy(); // o exemplo que sai
#endif
        next.Opacity = 0;
        next.TranslationY = 10;
        Content = next;
        await Task.WhenAll(
            next.FadeToAsync(1, 260, Easing.CubicOut),
            next.TranslateToAsync(0, 0, 260, Easing.CubicOut));
    }

    private static View? Build(string? variantId)
    {
        if (variantId is null) return null;

        try
        {
            var preview = PreviewRegistry.Create(variantId) ?? Message($"Nenhuma View registrada para '{variantId}'.");
            return variantId.EndsWith(".base", StringComparison.Ordinal) ? new NativeLook { Content = preview } : preview;
        }
        catch (Exception ex)
        {
            // Um preview quebrado não pode derrubar a vitrine inteira: mostra o erro no lugar dele.
            var error = ex.InnerException ?? ex;
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Preview '{variantId}' falhou: {error}");
            return Message($"Falha ao montar o preview '{variantId}': {error.Message}");
        }
    }

    private static string? TakeNote(View preview)
    {
        var style = (Style)Application.Current!.Resources["PreviewNote"];
        var note = preview.GetVisualTreeDescendants().OfType<Label>().FirstOrDefault(l => ReferenceEquals(l.Style, style));
        (note?.Parent as Layout)?.Remove(note);
        return note?.Text;
    }

    // O nome de cada exemplo vira título, para o leitor de tela pular de um para outro. É o primeiro texto do grupo; o
    // rótulo de um campo usa o mesmo estilo, mas fica mais para dentro.
    private static void MarkTitles(View preview)
    {
        var style = (Style)Application.Current!.Resources["FieldLabel"];
        foreach (var title in preview.GetVisualTreeDescendants().OfType<Label>())
        {
            if (ReferenceEquals(title.Style, style) && title.Parent is VerticalStackLayout { Children: [var first, _, ..] } group
                && ReferenceEquals(first, title) && group.Parent is VerticalStackLayout or ContentView)
                SemanticProperties.SetHeadingLevel(title, SemanticHeadingLevel.Level3);
        }
    }

    private static Label Message(string text) => new()
    {
        Text = text,
        Style = (Style)Application.Current!.Resources["Caption"],
    };
}

/// <summary>
/// Código com realce de sintaxe: cada token vira um Span com a cor do tema.
/// A cor é fixa no Span, e o texto inteiro é refeito uma vez quando a paleta muda. Com DynamicResource
/// em cada Span, o MAUI remontava o texto todo a cada token: a troca de tema travava o app por
/// dezenas de segundos.
/// </summary>
public sealed class CodeView : Label
{
    public CodeView()
    {
        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            ThemeColors.PaletteChanged += OnPaletteChanged;
            if (_renderedPalette != VaultThemeManager.Current) Render();
        };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    private VaultPalette _renderedPalette;

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Render();

    public static readonly BindableProperty TokensProperty = BindableProperty.Create(
        nameof(Tokens), typeof(IReadOnlyList<SyntaxToken>), typeof(CodeView), null,
        propertyChanged: (b, _, _) => ((CodeView)b).Render());

    public static readonly BindableProperty FallbackTextProperty = BindableProperty.Create(
        nameof(FallbackText), typeof(string), typeof(CodeView), null,
        // Com tokens, este texto não aparece: desenhar de novo dobrava o tempo de abrir a aba.
        propertyChanged: (b, _, _) => { if (((CodeView)b).Tokens is not { Count: > 0 }) ((CodeView)b).Render(); });

    public IReadOnlyList<SyntaxToken>? Tokens
    {
        get => (IReadOnlyList<SyntaxToken>?)GetValue(TokensProperty);
        set => SetValue(TokensProperty, value);
    }

    /// <summary>Texto puro quando não há tokens (ex.: snippet ausente).</summary>
    public string? FallbackText
    {
        get => (string?)GetValue(FallbackTextProperty);
        set => SetValue(FallbackTextProperty, value);
    }

    private void Render()
    {
        if (Tokens is not { Count: > 0 } tokens)
        {
            FormattedText = null;
            Text = FallbackText;
            return;
        }

        _renderedPalette = VaultThemeManager.Current;
        var plain = ThemeColors.Resolve("SyntaxPlain", Colors.Gray);
        var colors = new Dictionary<SyntaxKind, Color>();
        var formatted = new FormattedString();
        foreach (var token in tokens)
        {
            if (!colors.TryGetValue(token.Kind, out var color))
            {
                colors[token.Kind] = color = ThemeColors.Resolve($"Syntax{token.Kind}", plain);
            }

            var span = new Span { Text = token.Text, TextColor = color };
            if (token.Kind == SyntaxKind.Comment) span.FontAttributes = FontAttributes.Italic;
            formatted.Spans.Add(span);
        }

        FormattedText = formatted;
    }
}

/// <summary>
/// Miniatura do catálogo: ícone Fluent em tinta sobre SurfaceAlt. Nome ausente ou inválido cai
/// no ícone padrão, para nenhum componente quebrar o layout.
/// </summary>
public sealed class ComponentThumb : Border
{
    public const FluentIcons PlaceholderIcon = FluentIcons.Cube24;

    public static readonly BindableProperty IconNameProperty = BindableProperty.Create(
        nameof(IconName), typeof(string), typeof(ComponentThumb), null,
        propertyChanged: (b, _, _) => ((ComponentThumb)b).Refresh());

    public static readonly BindableProperty IconSizeProperty = BindableProperty.Create(
        nameof(IconSize), typeof(double), typeof(ComponentThumb), 20d,
        propertyChanged: (b, _, n) => ((ComponentThumb)b)._icon.IconSize = (double)n);

    private readonly MauiIcon _icon = new()
    {
        IconSize = 20,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    public ComponentThumb()
    {
        StrokeThickness = 0;
        StrokeShape = new RoundRectangle { CornerRadius = 10 };
        this.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        _icon.SetThemeColor(MauiIcon.IconColorProperty, "Ink");
        Content = _icon;
        Refresh();
    }

    /// <summary>Nome do enum FluentIcons (ex.: "Cube24").</summary>
    public string? IconName
    {
        get => (string?)GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    private void Refresh() =>
        _icon.Icon = Enum.TryParse<FluentIcons>(IconName, out var icon) ? icon : PlaceholderIcon;
}

/// <summary>Nome do ícone (ex.: "Sparkle24") para o enum FluentIcons do MauiIcons.</summary>
public sealed class FluentIconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Enum.TryParse<FluentIcons>(value as string, out var icon) ? icon : ComponentThumb.PlaceholderIcon;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Cor do nível (Base, Estilizado, Custom, Biblioteca): a mesma em todo o app.</summary>
public sealed class TierToBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var kind = value switch
        {
            VariantTier.Styled => BadgeKind.Styled,
            VariantTier.Custom => BadgeKind.Custom,
            VariantTier.Library => BadgeKind.Library,
            _ => BadgeKind.Base,
        };
        return new SolidColorBrush(ThemeColors.Resolve(OriginBadge.ColorKey(kind), Colors.Gray));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
