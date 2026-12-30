using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Theming;

/// <summary>O valor de um controle que se ajusta, e como mudá-lo sem arrastar.</summary>
/// <param name="Text">O valor como se fala: "35%", "8 e 30".</param>
/// <param name="Step">Um passo para mais (+1) ou para menos (-1).</param>
public sealed record AccessibleRange(double Min, double Max, double Value, string Text, Action<int> Step)
{
    /// <summary>O valor muda sozinho (uma faixa tocando): é dito quando a pessoa chega ao controle, e não a cada mudança.</summary>
    public bool IsQuiet { get; init; }
}

/// <summary>Uma ação que, no toque, é um gesto: deslizar a linha, segurar, arrastar.</summary>
public sealed record AccessibleAction(string Name, Action Run);

/// <summary>
/// Diz ao leitor de tela o que o MAUI não sabe dizer de um elemento desenhado ou tocável: o papel, o estado, o valor e as
/// ações que são gestos. O nome continua no <c>SemanticProperties.Description</c>, ou no texto que há dentro dele. O que tem um
/// toque e nenhum papel é um botão: só precisa dizer quem é outra coisa.
/// No Windows, o elemento entra também no Tab, e o Enter e o espaço fazem o que o toque faz.
/// </summary>
public static partial class Accessible
{
    public static readonly BindableProperty RoleProperty = BindableProperty.CreateAttached(
        "Role", typeof(TouchRole), typeof(Accessible), TouchRole.None, propertyChanged: OnChanged);

    /// <summary>Escolhido, marcado ou ligado, conforme o papel. Nulo numa caixa de marcar é "marcado em parte".</summary>
    public static readonly BindableProperty IsOnProperty = BindableProperty.CreateAttached(
        "IsOn", typeof(bool?), typeof(Accessible), null, propertyChanged: OnChanged);

    /// <summary>Para o que abre e fecha uma parte da tela. Nulo quando não é o caso.</summary>
    public static readonly BindableProperty IsOpenProperty = BindableProperty.CreateAttached(
        "IsOpen", typeof(bool?), typeof(Accessible), null, propertyChanged: OnChanged);

    /// <summary>Estado em palavras, quando ligado e desligado não bastam: "3 de 5 estrelas".</summary>
    public static readonly BindableProperty StateProperty = BindableProperty.CreateAttached(
        "State", typeof(string), typeof(Accessible), null, propertyChanged: OnChanged);

    private static readonly BindableProperty RangeProperty = BindableProperty.CreateAttached(
        "Range", typeof(AccessibleRange), typeof(Accessible), null, propertyChanged: OnChanged);

    private static readonly BindableProperty ActivateProperty = BindableProperty.CreateAttached(
        "Activate", typeof(Action), typeof(Accessible), null, propertyChanged: OnChanged);

    private static readonly BindableProperty ActionsProperty = BindableProperty.CreateAttached(
        "Actions", typeof(IReadOnlyList<AccessibleAction>), typeof(Accessible), null, propertyChanged: OnChanged);

    /// <summary>
    /// O leitor segue a ordem em que as partes estão na tela, e se perde quando uma sai de trás da outra, como o leque de um
    /// botão flutuante. Aqui se diz de quem este elemento vem depois. Só entre elementos que se leem de uma vez: com uma
    /// rolagem inteira, o TalkBack a põe no meio do que vem antes. Para ela, 1 de margem em cima resolve.
    /// </summary>
    public static readonly BindableProperty ReadAfterProperty = BindableProperty.CreateAttached(
        "ReadAfter", typeof(VisualElement), typeof(Accessible), null, propertyChanged: OnChanged);

    /// <summary>
    /// Um conjunto de opções (abas, dias, cores): no teclado do Windows, o Tab para nele uma vez só, e as setas andam por
    /// dentro. No leitor de tela não muda nada.
    /// </summary>
    public static readonly BindableProperty IsGroupProperty = BindableProperty.CreateAttached(
        "IsGroup", typeof(bool), typeof(Accessible), false, propertyChanged: OnChanged);

    /// <summary>
    /// Um cabeçalho que flutua sobre a rolagem. O <c>ZIndex</c> do MAUI troca a ordem dos filhos, e o Tab do Windows passava pelo
    /// conteúdo antes das abas. Com isto, ele é declarado antes da rolagem, sem <c>ZIndex</c> no Windows, e fica por cima pela
    /// camada nativa. No Android, quem decide é a posição na tela (veja o <c>CollapsingHeader</c>).
    /// </summary>
    public static readonly BindableProperty IsFirstProperty = BindableProperty.CreateAttached(
        "IsFirst", typeof(bool), typeof(Accessible), false, propertyChanged: OnChanged);

    public static bool GetIsFirst(BindableObject view) => (bool)view.GetValue(IsFirstProperty);

    public static void SetIsFirst(BindableObject view, bool value) => view.SetValue(IsFirstProperty, value);

    public static bool GetIsGroup(BindableObject view) => (bool)view.GetValue(IsGroupProperty);

    public static void SetIsGroup(BindableObject view, bool value) => view.SetValue(IsGroupProperty, value);

    public static void SetReadAfter(BindableObject view, VisualElement? value) => view.SetValue(ReadAfterProperty, value);

    public static TouchRole GetRole(BindableObject view) => (TouchRole)view.GetValue(RoleProperty);

    public static void SetRole(BindableObject view, TouchRole value) => view.SetValue(RoleProperty, value);

    public static bool? GetIsOn(BindableObject view) => (bool?)view.GetValue(IsOnProperty);

    public static void SetIsOn(BindableObject view, bool? value) => view.SetValue(IsOnProperty, value);

    public static bool? GetIsOpen(BindableObject view) => (bool?)view.GetValue(IsOpenProperty);

    public static void SetIsOpen(BindableObject view, bool? value) => view.SetValue(IsOpenProperty, value);

    public static string? GetState(BindableObject view) => (string?)view.GetValue(StateProperty);

    public static void SetState(BindableObject view, string? value) => view.SetValue(StateProperty, value);

    /// <summary>Valor atual de um controle que se ajusta. Chame de novo a cada mudança.</summary>
    public static void SetRange(BindableObject view, AccessibleRange? value) => view.SetValue(RangeProperty, value);

    /// <summary>O que o toque faz num controle que trata o toque por conta própria, sem um TapGestureRecognizer.</summary>
    public static void SetActivate(BindableObject view, Action? value) => view.SetValue(ActivateProperty, value);

    /// <summary>Os gestos, em palavras: entram no menu de ações do leitor de tela.</summary>
    public static void SetActions(BindableObject view, params AccessibleAction[] value) => view.SetValue(ActionsProperty, value);

    private static AccessibleRange? RangeOf(BindableObject view) => (AccessibleRange?)view.GetValue(RangeProperty);

    private static Action? ActivateOf(BindableObject view) => (Action?)view.GetValue(ActivateProperty);

    private static IReadOnlyList<AccessibleAction> ActionsOf(BindableObject view) => (IReadOnlyList<AccessibleAction>?)view.GetValue(ActionsProperty) ?? [];

    /// <summary>
    /// O nome de um campo de texto: o rótulo e, quando há, o erro ou a dica. No Android ele entra como dica, porque um nome
    /// ali apaga o "toque duplo para editar"; no Windows, como nome, porque a dica só é lida depois.
    /// </summary>
    public static void NameField(BindableObject input, params string?[] parts)
    {
        var name = string.Join(". ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
        if (DeviceInfo.Platform == DevicePlatform.Android) SemanticProperties.SetHint(input, name);
        else SemanticProperties.SetDescription(input, name);
    }

    private static readonly BindableProperty TurnProperty = BindableProperty.CreateAttached("Turn", typeof(int), typeof(Accessible), 0);

    /// <summary>
    /// Conta o que mudou na tela quando a pessoa para de digitar: "12 resultados". A cada letra, um aviso cortaria o outro.
    /// </summary>
    public static void AnnounceWhenStill(VisualElement owner, Func<string?> text)
    {
        var turn = (int)owner.GetValue(TurnProperty) + 1;
        owner.SetValue(TurnProperty, turn);
        owner.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(900), () =>
        {
            if ((int)owner.GetValue(TurnProperty) == turn && owner.IsLoaded && text() is { Length: > 0 } news) SemanticScreenReader.Announce(news);
        });
    }

    /// <summary>Um elemento que só enfeita: o leitor de tela passa direto por ele e pelo que há dentro.</summary>
    public static void Hide(VisualElement view)
    {
        AutomationProperties.SetIsInAccessibleTree(view, false);
        AutomationProperties.SetExcludedWithChildren(view, true);
    }

    /// <summary>Há algo a dizer deste elemento, além do que o MAUI já diz?</summary>
    private static bool Speaks(VisualElement view) =>
        RoleOf(view) != TouchRole.None || GetIsOpen(view) is not null || GetState(view) is not null || RangeOf(view) is not null || ActionsOf(view).Count > 0;

    private static bool IsUsed(VisualElement view) => Speaks(view) || view.GetValue(ReadAfterProperty) is not null || GetIsGroup(view) || GetIsLayer(view) || GetIsFirst(view);

    private static TouchRole RoleOf(VisualElement view) => GetRole(view) switch
    {
        TouchRole.None when AutomationProperties.GetIsInAccessibleTree(view) == false => TouchRole.None,
        TouchRole.None when IsTapped(view) => TouchRole.Button,
        var role => role,
    };

    private static IEnumerable<TapGestureRecognizer> TapsOf(VisualElement view) =>
        (view as View)?.GestureRecognizers.OfType<TapGestureRecognizer>().Where(t => t.NumberOfTapsRequired == 1 && t.Buttons.HasFlag(ButtonsMask.Primary)) ?? [];

    private static bool IsTapped(VisualElement view) => ActivateOf(view) is not null || TapsOf(view).Any();

    /// <summary>
    /// Faz o que o toque faria. Todos os reconhecedores, e não só o primeiro: a linha do catálogo tem um que guarda de onde a
    /// animação sai e outro que abre a página.
    /// </summary>
    private static bool Tap(VisualElement element)
    {
        if (!element.IsEnabled || !IsTapped(element)) return false;
        if (ActivateOf(element) is { } activate) activate();
        else foreach (var tap in TapsOf(element).ToList()) SendTapped(tap, (View)element, null);
        return true;
    }

    private static string? StateText(VisualElement view) =>
        AccessibleText.State(RoleOf(view), GetIsOn(view), GetIsOpen(view), GetState(view), RangeOf(view)?.Text);

    // Antes de haver uma view nativa não há o que fazer: ela nasce passando pelo mapeamento abaixo.
    private static void OnChanged(BindableObject view, object? oldValue, object? newValue)
    {
        if (view is VisualElement { Handler: ViewHandler handler } element) Attach(handler, element);
    }

    // O MAUI faz isto por dentro quando chega o Enter do teclado, no Android; não há um caminho público para disparar o toque.
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "SendTapped")]
    private static extern void SendTapped(TapGestureRecognizer tap, View sender, Func<IElement?, Point?>? getPosition);

    /// <summary>Entra depois do MAUI em cada elemento, porque ele refaz esta parte sempre que o nome muda.</summary>
    internal static void Register()
    {
        RegisterPlatform();
        ViewHandler.ViewMapper.AppendToMapping(nameof(IView.Semantics), Refresh);
        // Sombra, recorte e InputTransparent fazem o MAUI pôr outra view por fora, e isso pode acontecer depois.
        ViewHandler.ViewMapper.AppendToMapping(nameof(IViewHandler.ContainerView), Refresh);
        // No Android, o MAUI esconde quem é excluído e não o devolve quando deixa de ser: um menu que abria e fechava deixava a
        // tela de baixo muda para sempre.
        ViewHandler.ViewMapper.AppendToMapping(AutomationProperties.ExcludedWithChildrenProperty.PropertyName, (handler, view) =>
        {
            if (view is VisualElement element && element.IsSet(AutomationProperties.ExcludedWithChildrenProperty)) Reappear(handler, element);
            Refresh(handler, view);
        });
        // Ícone de fonte é um caractere sem nome: o leitor parava nele e dizia "sem rótulo", ou nada.
        LabelHandler.Mapper.AppendToMapping("SilentGlyph", (handler, label) =>
        {
            if (AccessibleText.IsGlyph(label.Text) && string.IsNullOrEmpty(label.Semantics?.Description)) Silence(handler);
        });
    }

    private static void Refresh(IViewHandler handler, IView view)
    {
        if (handler is not ViewHandler native || view is not VisualElement element) return;
        if (IsUsed(element)) Attach(native, element);
        else if (native.ContainerView is not null) TidyContainer(native, element);
    }

    private static partial void Attach(ViewHandler handler, VisualElement element);

    private static partial void TidyContainer(ViewHandler handler, VisualElement element);

    private static partial void RegisterPlatform();

    private static partial void Reappear(IViewHandler handler, VisualElement element);

    private static partial void Silence(ILabelHandler handler);

#if !ANDROID && !WINDOWS
    private static partial void Attach(ViewHandler handler, VisualElement element) { }

    private static partial void TidyContainer(ViewHandler handler, VisualElement element) { }

    private static partial void RegisterPlatform() { }

    private static partial void Reappear(IViewHandler handler, VisualElement element) { }

    private static partial void Silence(ILabelHandler handler) { }
#endif
}
