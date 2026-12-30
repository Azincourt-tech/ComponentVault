namespace ComponentVault.Lib.Theming;

/// <summary>
/// O que abre por cima do resto: um diálogo, um menu, uma folha. Quem vê a tela entende que o fundo escurecido espera; o
/// leitor de tela continuava a passear por ele. Com <see cref="IsLayerProperty"/>, enquanto a camada está à vista ele só acha o
/// que há nela, entra nela ao abrir e, ao fechar, volta para o botão de onde a pessoa saiu. O Tab do Windows faz o mesmo.
/// </summary>
public static partial class Accessible
{
    private const int SettleMilliseconds = 320; // a camada chega animada: antes disso, o foco pousaria em algo que ainda se move

    /// <summary>Esta view cobre as irmãs. Basta mostrar e esconder, ou pôr e tirar do pai.</summary>
    public static readonly BindableProperty IsLayerProperty = BindableProperty.CreateAttached(
        "IsLayer", typeof(bool), typeof(Accessible), false, propertyChanged: OnIsLayerChanged);

    /// <summary>O escuro em volta da camada, que fecha com um toque: continua ao alcance do leitor, com o nome que tiver.</summary>
    public static readonly BindableProperty IsWayOutProperty = BindableProperty.CreateAttached(
        "IsWayOut", typeof(bool), typeof(Accessible), false);

    private static readonly BindableProperty CloseProperty = BindableProperty.CreateAttached("Close", typeof(Action), typeof(Accessible), null);

    // Quem a camada escondeu enquanto está aberta.
    private static readonly BindableProperty BehindProperty = BindableProperty.CreateAttached("Behind", typeof(IReadOnlyList<VisualElement>), typeof(Accessible), null);

    // Onde a pessoa estava antes de a camada abrir, ou de sair da página.
    private static readonly BindableProperty OriginProperty = BindableProperty.CreateAttached("Origin", typeof(object), typeof(Accessible), null);

    public static bool GetIsLayer(BindableObject view) => (bool)view.GetValue(IsLayerProperty);

    public static void SetIsLayer(BindableObject view, bool value) => view.SetValue(IsLayerProperty, value);

    public static bool GetIsWayOut(BindableObject view) => (bool)view.GetValue(IsWayOutProperty);

    public static void SetIsWayOut(BindableObject view, bool value) => view.SetValue(IsWayOutProperty, value);

    /// <summary>O que a tecla Esc faz com a camada aberta.</summary>
    public static void SetClose(BindableObject layer, Action? value) => layer.SetValue(CloseProperty, value);

    private static void OnIsLayerChanged(BindableObject view, object? oldValue, object? newValue)
    {
        if (view is not VisualElement layer || newValue is not true) return;
        layer.Loaded += (_, _) => Follow(layer);
        layer.Unloaded += (_, _) => Follow(layer);
        layer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsVisible)) Follow(layer);
        };
        if (layer.IsLoaded) Follow(layer);
    }

    private static void Follow(VisualElement layer)
    {
        var opens = layer.IsLoaded && layer.IsVisible;
        var behind = (IReadOnlyList<VisualElement>?)layer.GetValue(BehindProperty);
        if (opens == behind is not null) return;

        if (!opens)
        {
            layer.ClearValue(BehindProperty);
            foreach (var view in behind!) AutomationProperties.SetExcludedWithChildren(view, false);
            StepOut(layer);
            return;
        }

        StepInto(layer);
        behind = (layer.Parent as Layout)?.Children.OfType<VisualElement>()
            .Where(view => view != layer && !GetIsWayOut(view) && AutomationProperties.GetExcludedWithChildren(view) != true).ToList() ?? [];
        layer.SetValue(BehindProperty, behind);
        foreach (var view in behind) AutomationProperties.SetExcludedWithChildren(view, true);
    }

    /// <summary>
    /// Leva o foco para dentro do que acabou de abrir e guarda de onde a pessoa veio. O que se abre sozinho, com a página, não
    /// a puxa: só entra quem estava em volta. Chame antes de esconder o resto.
    /// </summary>
    public static void StepInto(VisualElement layer)
    {
        if ((layer.Parent as VisualElement) is not { } around || FocusIn(around) is not { } from) return;
        layer.SetValue(OriginProperty, from);
        layer.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(SettleMilliseconds), () =>
        {
            if (layer.GetValue(OriginProperty) is not null) Enter(layer);
        });
    }

    /// <summary>Devolve o foco a quem abriu. Um instante depois: o que estava escondido só volta a aceitá-lo quando o sistema o vê de novo.</summary>
    public static void StepOut(VisualElement layer)
    {
        if (layer.GetValue(OriginProperty) is not { } origin) return;
        layer.ClearValue(OriginProperty);
        layer.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), () => Return(origin));
    }

    /// <summary>A pessoa está saindo desta página: guarda em que elemento ela estava, para a volta.</summary>
    public static void Leave(Page page)
    {
        if (IsReaderOn) page.SetValue(OriginProperty, FocusIn(page));
    }

    /// <summary>
    /// A página apareceu. Todas moram na mesma janela, e o leitor de tela não percebe a troca: ficava sem foco, calado. Ele vai
    /// para o título ou, na volta, para onde a pessoa estava.
    /// </summary>
    public static void Arrive(Page page)
    {
        if (!IsReaderOn) return;
        page.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(600), () =>
        {
            if (!page.IsLoaded) return;
            var origin = page.GetValue(OriginProperty);
            page.ClearValue(OriginProperty);
            if (origin is not null && Return(origin)) return;
            var title = page.GetVisualTreeDescendants().OfType<VisualElement>()
                .FirstOrDefault(view => SemanticProperties.GetHeadingLevel(view) == SemanticHeadingLevel.Level1 && view is { IsVisible: true, Opacity: > 0, Width: > 0 } && Focus(view));
            if (title is null) Enter(page);
        });
    }

    /// <summary>Um leitor de tela está lendo por toque? O que some sozinho, como os botões de um vídeo, precisa esperar por ele.</summary>
    public static bool IsReaderOn => IsReaderOnCore();

    private static partial bool IsReaderOnCore();

    /// <summary>O elemento em foco, se ele está dentro desta parte da tela.</summary>
    private static partial object? FocusIn(VisualElement area);

    /// <summary>Leva o foco à primeira coisa legível da camada.</summary>
    private static partial void Enter(VisualElement layer);

    /// <summary>Devolve o foco. Falso quando o elemento já não está na tela.</summary>
    private static partial bool Return(object origin);

    private static partial bool Focus(VisualElement view);

#if !ANDROID && !WINDOWS
    private static partial bool IsReaderOnCore() => false;

    private static partial object? FocusIn(VisualElement area) => null;

    private static partial void Enter(VisualElement layer) { }

    private static partial bool Return(object origin) => false;

    private static partial bool Focus(VisualElement view) => false;
#endif
}
