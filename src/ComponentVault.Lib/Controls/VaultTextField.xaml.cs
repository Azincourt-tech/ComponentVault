using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;
using MauiLabel = Microsoft.Maui.Controls.Label;

namespace ComponentVault.Lib.Controls;

public enum FieldState
{
    Normal,
    Success,
    Error,
}

/// <summary>Campo de texto do design system: rótulo acima, ícone, botão de limpar, dica e estados de validação.</summary>
public partial class VaultTextField : ContentView, IFormField
{
    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label), typeof(string), typeof(VaultTextField), null,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateVisuals());

    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(VaultTextField), null, BindingMode.TwoWay,
        propertyChanged: (b, o, n) => ((VaultTextField)b).OnTextChanged((string?)o, (string?)n));

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder), typeof(string), typeof(VaultTextField), null,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateVisuals());

    public static readonly BindableProperty HintProperty = BindableProperty.Create(
        nameof(Hint), typeof(string), typeof(VaultTextField), null,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateVisuals());

    public static readonly BindableProperty ErrorProperty = BindableProperty.Create(
        nameof(Error), typeof(string), typeof(VaultTextField), null,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateVisuals());

    public static readonly BindableProperty IsApprovedProperty = BindableProperty.Create(
        nameof(IsApproved), typeof(bool), typeof(VaultTextField), false,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateApproved());

    public static readonly BindableProperty MaskProperty = BindableProperty.Create(
        nameof(Mask), typeof(TextMask), typeof(VaultTextField), null,
        propertyChanged: (b, _, n) => Masked.SetMask(((VaultTextField)b).Input, (TextMask?)n));

    public static readonly BindableProperty MaxLengthProperty = BindableProperty.Create(
        nameof(MaxLength), typeof(int), typeof(VaultTextField), int.MaxValue);

    public static readonly BindableProperty AutofillHintProperty = BindableProperty.Create(
        nameof(AutofillHint), typeof(string), typeof(VaultTextField), null,
        propertyChanged: (b, _, n) => Autofill.SetHint(((VaultTextField)b).Input, (string?)n));

    public static readonly BindableProperty NextProperty = BindableProperty.Create(
        nameof(Next), typeof(VisualElement), typeof(VaultTextField), null,
        propertyChanged: (b, _, n) => { if (n is not null && b is VaultTextField { ReturnType: ReturnType.Default } field) field.ReturnType = ReturnType.Next; });

    public static readonly BindableProperty IconDataProperty = BindableProperty.Create(
        nameof(IconData), typeof(Geometry), typeof(VaultTextField));

    public static readonly BindableProperty TrailingProperty = BindableProperty.Create(
        nameof(Trailing), typeof(View), typeof(VaultTextField));

    public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(
        nameof(Keyboard), typeof(Keyboard), typeof(VaultTextField), Keyboard.Default);

    public static readonly BindableProperty IsPasswordProperty = BindableProperty.Create(
        nameof(IsPassword), typeof(bool), typeof(VaultTextField), false,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdatePassword());

    // Olho aberto e olho cortado (16x16), desenhados com Path como os demais ícones do campo.
    private const string EyeData = "M1 8C2.5 5 5 3.5 8 3.5S13.5 5 15 8C13.5 11 11 12.5 8 12.5S2.5 11 1 8ZM8 6A2 2 0 1 0 8 10A2 2 0 1 0 8 6";
    private const string EyeOffData = EyeData + "M2.5 2.5L13.5 13.5";
    private static readonly PathGeometryConverter GeometryConverter = new();
    private bool _revealed;

    public static readonly BindableProperty ReturnTypeProperty = BindableProperty.Create(
        nameof(ReturnType), typeof(ReturnType), typeof(VaultTextField), ReturnType.Default);

    public static readonly BindableProperty ShowClearButtonProperty = BindableProperty.Create(
        nameof(ShowClearButton), typeof(bool), typeof(VaultTextField), true,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateClearButton());

    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(FieldState), typeof(VaultTextField), FieldState.Normal,
        propertyChanged: (b, _, _) => ((VaultTextField)b).UpdateVisuals());

    public static readonly BindableProperty RefusesInitialFocusProperty = BindableProperty.Create(
        nameof(RefusesInitialFocus), typeof(bool), typeof(VaultTextField), false);

    // Janela em que um foco recebido é tratado como automático (dado pela plataforma), não pela pessoa.
    private static readonly TimeSpan InitialFocusWindow = TimeSpan.FromSeconds(1);
    private DateTime _loadedAt = DateTime.MinValue;

    public VaultTextField()
    {
        InitializeComponent();
        UpdatePassword();
        UpdateVisuals();
        Loaded += (_, _) => _loadedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Recusa o foco que a plataforma dá sozinha ao abrir a página (o Windows foca o primeiro
    /// campo; no celular isso abriria o teclado sem pedir). O toque da pessoa continua focando.
    /// </summary>
    public bool RefusesInitialFocus
    {
        get => (bool)GetValue(RefusesInitialFocusProperty);
        set => SetValue(RefusesInitialFocusProperty, value);
    }

    public event EventHandler<TextChangedEventArgs>? TextChanged;

    /// <summary>A pessoa confirmou pelo teclado (Enter, Ir, Concluir).</summary>
    public event EventHandler? Completed;

    /// <summary>O foco entrou ou saiu da caixa de texto (o Focused do ContentView não dispara).</summary>
    public event EventHandler<FocusEventArgs>? InputFocusChanged;

    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public string? Placeholder { get => (string?)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

    public string? Hint { get => (string?)GetValue(HintProperty); set => SetValue(HintProperty, value); }

    /// <summary>Ícone à esquerda como geometria de Path (ex.: "M7 1a6 6 0 1 0 0 12...").</summary>
    [System.ComponentModel.TypeConverter(typeof(PathGeometryConverter))]
    public Geometry? IconData { get => (Geometry?)GetValue(IconDataProperty); set => SetValue(IconDataProperty, value); }

    /// <summary>Mensagem de erro: toma o lugar da dica e pinta a moldura, sem mexer no <see cref="State"/>.</summary>
    public string? Error { get => (string?)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }

    /// <summary>Marca de campo certo, no lugar do botão de limpar.</summary>
    public bool IsApproved { get => (bool)GetValue(IsApprovedProperty); set => SetValue(IsApprovedProperty, value); }

    /// <summary>Máscara: um nome pronto ("Cpf", "Phone") ou um desenho ("AAA-0*00").</summary>
    [System.ComponentModel.TypeConverter(typeof(TextMaskConverter))]
    public TextMask? Mask { get => (TextMask?)GetValue(MaskProperty); set => SetValue(MaskProperty, value); }

    public int MaxLength { get => (int)GetValue(MaxLengthProperty); set => SetValue(MaxLengthProperty, value); }

    /// <summary>O que o preenchimento automático do Android deve oferecer (ex.: "emailAddress").</summary>
    public string? AutofillHint { get => (string?)GetValue(AutofillHintProperty); set => SetValue(AutofillHintProperty, value); }

    /// <summary>Campo que recebe o foco pela tecla do teclado. Com ele, a tecla vira "Próximo".</summary>
    public VisualElement? Next { get => (VisualElement?)GetValue(NextProperty); set => SetValue(NextProperty, value); }

    public bool IsInputFocused => Input.IsFocused;

    /// <summary>Um botão da tela dentro do campo, depois do de limpar.</summary>
    public View? Trailing { get => (View?)GetValue(TrailingProperty); set => SetValue(TrailingProperty, value); }

    public Keyboard Keyboard { get => (Keyboard)GetValue(KeyboardProperty); set => SetValue(KeyboardProperty, value); }

    public bool IsPassword { get => (bool)GetValue(IsPasswordProperty); set => SetValue(IsPasswordProperty, value); }

    public ReturnType ReturnType { get => (ReturnType)GetValue(ReturnTypeProperty); set => SetValue(ReturnTypeProperty, value); }

    public bool ShowClearButton { get => (bool)GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }

    public FieldState State { get => (FieldState)GetValue(StateProperty); set => SetValue(StateProperty, value); }

    public new void Focus() => FocusInput();

    public void FocusInput()
    {
        _loadedAt = DateTime.MinValue; // foco pedido pelo app: não é o que a plataforma dá sozinha ao abrir a página
        // Quem chega pela tecla Próximo continua do fim do texto.
        if (!Input.IsFocused) Input.CursorPosition = Input.Text?.Length ?? 0;
        Input.Focus();
    }

    private void OnTextChanged(string? oldValue, string? newValue)
    {
        UpdateClearButton();
        // Texto que chegou pelo código: sem isto, um texto comprido mostra o fim, e não o começo.
        if (!Input.IsFocused && !string.IsNullOrEmpty(newValue)) Dispatcher.Dispatch(ShowStart);
        TextChanged?.Invoke(this, new TextChangedEventArgs(oldValue, newValue));
    }

    private void ShowStart()
    {
        if (!Input.IsFocused) Input.CursorPosition = 0;
    }

    private void OnInputCompleted(object? sender, EventArgs e)
    {
        Completed?.Invoke(this, EventArgs.Empty);
        if (Next is IFormField field) field.FocusInput();
        else Next?.Focus();
    }

    private void OnRevealTapped(object? sender, TappedEventArgs e)
    {
        _revealed = !_revealed;
        UpdatePassword();
    }

    private void UpdatePassword()
    {
        Input.IsPassword = IsPassword && !_revealed;
        RevealButton.IsVisible = IsPassword;
        RevealIcon.Data = (Geometry?)GeometryConverter.ConvertFromInvariantString(_revealed ? EyeOffData : EyeData);
        SemanticProperties.SetDescription(RevealButton, _revealed ? "Ocultar senha" : "Mostrar senha");
        UpdateClearButton();
    }

    private void OnClearTapped(object? sender, TappedEventArgs e)
    {
        Text = string.Empty;
        Input.Focus();
    }

    private void OnInputFocusChanged(object? sender, FocusEventArgs e)
    {
        if (e.IsFocused && RefusesInitialFocus && DateTime.UtcNow - _loadedAt < InitialFocusWindow)
        {
            Dispatcher.Dispatch(() => Input.Unfocus());
            return;
        }

        // Endereço comprido: ao sair do campo, volta a mostrar o começo (o site), não o fim.
        if (!e.IsFocused && Keyboard == Keyboard.Url) Input.CursorPosition = 0;

        UpdateVisuals();
        InputFocusChanged?.Invoke(this, e);
    }

    private void UpdateClearButton() =>
        ClearButton.IsVisible = ShowClearButton && !IsPassword && !IsApproved && !string.IsNullOrEmpty(Text);

    private void UpdateApproved()
    {
        UpdateClearButton();
        ApprovedMark.CancelAnimations();
        ApprovedMark.IsVisible = IsApproved;
        (ApprovedMark.Scale, ApprovedMark.Opacity) = (1, 1);
        if (!IsApproved || Handler is null || ReducedMotion.IsOn) return;
        (ApprovedMark.Scale, ApprovedMark.Opacity) = (0.5, 0);
        _ = ApprovedMark.FadeToAsync(1, 120);
        _ = ApprovedMark.ScaleToAsync(1, 180, Easing.CubicOut);
    }

    private void UpdateVisuals()
    {
        // Erro e sucesso vencem o foco, para o feedback de validação não sumir ao digitar.
        var message = string.IsNullOrEmpty(Error) ? Hint : Error;
        HintLabel.Text = message;
        HintLabel.IsVisible = !string.IsNullOrEmpty(message);
        Accessible.NameField(Input, Label ?? Placeholder, message);

        var (stateKey, hintKey) = (string.IsNullOrEmpty(Error) ? State : FieldState.Error) switch
        {
            FieldState.Error => ("Danger", "DangerText"),
            FieldState.Success => ("Success", "SuccessText"),
            _ => ((string?)null, "InkTertiary"),
        };

        // Foco: o campo clareia e ganha o anel de 2px na cor de destaque, sem animação.
        FieldFrames.Apply(FieldBorder, Input.IsFocused, stateKey);
        HintLabel.SetThemeColor(MauiLabel.TextColorProperty, hintKey);
        IconPath.SetThemeBrush(Microsoft.Maui.Controls.Shapes.Shape.StrokeProperty, Input.IsFocused ? "AccentText" : "InkTertiary");
    }
}
