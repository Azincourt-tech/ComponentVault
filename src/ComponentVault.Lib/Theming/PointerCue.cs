using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Theming;

/// <summary>
/// Diz com o mouse o que é clicável, no Windows: o cursor vira a mãozinha, e o elemento muda de tom aos poucos enquanto o
/// mouse está nele. Tudo o que tem um toque ganha os dois sozinho, pelo <see cref="Accessible"/>; os botões e os outros
/// controles do sistema, pelos handlers. No Android não faz nada.
/// </summary>
public static partial class PointerCue
{
    /// <summary>
    /// O que está aqui dentro fica como o sistema ou a biblioteca entrega: o nível Base, que mostra o controle cru.
    /// </summary>
    public static readonly BindableProperty IsRawProperty = BindableProperty.CreateAttached("IsRaw", typeof(bool), typeof(PointerCue), false);

    public static bool GetIsRaw(BindableObject view) => (bool)view.GetValue(IsRawProperty);

    public static void SetIsRaw(BindableObject view, bool value) => view.SetValue(IsRawProperty, value);

    /// <summary>
    /// Responde ao clique sem ter um toque próprio: a linha que a lista escolhe, o card de um exemplo.
    /// </summary>
    public static readonly BindableProperty IsClickableProperty = BindableProperty.CreateAttached("IsClickable", typeof(bool), typeof(PointerCue), false);

    /// <summary>Além de mudar de tom, sobe 2 px: para um card solto, que parece sair do lugar.</summary>
    public static readonly BindableProperty LiftsProperty = BindableProperty.CreateAttached("Lifts", typeof(bool), typeof(PointerCue), false);

    /// <summary>
    /// O raio do destaque. Sem ele, vale o do contorno do elemento ou, se ele não tem contorno, 10. É para o que tem o
    /// desenho fora dele, como o nível, que fica por cima da pílula que desliza.
    /// </summary>
    public static readonly BindableProperty RadiusProperty = BindableProperty.CreateAttached("Radius", typeof(double), typeof(PointerCue), -1d);

    public static bool GetIsClickable(BindableObject view) => (bool)view.GetValue(IsClickableProperty);

    public static void SetIsClickable(BindableObject view, bool value) => view.SetValue(IsClickableProperty, value);

    public static bool GetLifts(BindableObject view) => (bool)view.GetValue(LiftsProperty);

    public static void SetLifts(BindableObject view, bool value) => view.SetValue(LiftsProperty, value);

    public static double GetRadius(BindableObject view) => (double)view.GetValue(RadiusProperty);

    public static void SetRadius(BindableObject view, double value) => view.SetValue(RadiusProperty, value);

    // Peças de biblioteca que tratam o clique por conta própria, sem um TapGestureRecognizer. Já têm o destaque delas.
    private static readonly HashSet<string> s_clickable =
    [
        "SfButton", "SfChip", "ExpanderHeader", "SegmentItemView", "SfTabItem", "StatefulContentView", "UnderlinedTabItem", "SegmentedTabItem", "BottomTabItem",
    ];

    private static bool IsClickable(Type? type)
    {
        for (; type is not null && type != typeof(View); type = type.BaseType)
        {
            if (s_clickable.Contains(type.Name)) return true;
        }
        return false;
    }

    private static bool IsInRaw(Element? element)
    {
        for (; element is not null; element = element.Parent)
        {
            if (GetIsRaw(element)) return true;
        }
        return false;
    }

    internal static void Register() => RegisterPlatform();

    static partial void RegisterPlatform();
}
