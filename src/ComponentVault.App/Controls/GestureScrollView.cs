using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

/// <summary>
/// Rolagem vertical que divide o toque com os controles de dentro. No Android, um handler próprio
/// (<c>Platforms/Android/GestureScrollViewHandler.cs</c>) faz duas coisas:
/// <list type="bullet">
///   <item>Não rola quando o dedo começa num controle que arrasta para cima e para baixo (a roda, a
///   alça da folha inferior, a faixa de dias). Sem isso, a página tomava o gesto e o controle não
///   recebia o arrasto. A direção de cada controle vem de <see cref="Drag"/>.</item>
///   <item>Com <see cref="Swiped"/> assinado, toma o deslizar para os lados e avisa a direção (o modo
///   Apresentar troca o nível assim), a menos que o dedo esteja num controle que arrasta para os lados.</item>
/// </list>
/// Nas outras plataformas é uma <see cref="ScrollView"/> comum.
/// </summary>
public class GestureScrollView : ScrollView
{
    private EventHandler<SwipeDirection>? _swiped;

#if WINDOWS
    // Pelo Tab, a rolagem recebe o foco para as setas a moverem, e o Windows cercava a moldura inteira com um contorno.
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler?.PlatformView is Microsoft.UI.Xaml.Controls.Control native) native.UseSystemFocusVisuals = false;
    }
#endif

    /// <summary>O dedo deslizou para a esquerda ou para a direita sobre a rolagem.</summary>
    public event EventHandler<SwipeDirection>? Swiped
    {
        add => _swiped += value;
        remove => _swiped -= value;
    }

    internal bool DetectsSwipes => _swiped is not null;

    internal void RaiseSwiped(SwipeDirection direction) => _swiped?.Invoke(this, direction);

    /// <summary>
    /// Em que direções arrasta o que está sob o dedo (o elemento e os que estão por baixo dele, dentro
    /// desta rolagem). Ponto em coordenadas da tela, em unidades independentes de densidade.
    /// </summary>
    internal DragAxis DragAxisAt(Point screenPoint)
    {
        var axis = DragAxis.None;
        foreach (var element in this.GetVisualTreeElements(screenPoint))
        {
            if (element is View view && !ReferenceEquals(view, this)) axis |= AxisOf(view);
            if (axis == DragAxis.Both) break;
        }
        return axis;
    }

    private static DragAxis AxisOf(View view)
    {
        var declared = Drag.Resolve(view);
        if (declared != DragAxis.None) return declared;

        switch (view)
        {
            // O Slider nativo já pede o gesto sozinho; aqui só para o deslizar do Apresentar não o tomar.
            case Slider or SwipeView or CarouselView:
            case ScrollView { Orientation: not ScrollOrientation.Vertical }:
            case StructuredItemsView { ItemsLayout: LinearItemsLayout { Orientation: ItemsLayoutOrientation.Horizontal } }:
                return DragAxis.Horizontal;
        }

        foreach (var gesture in view.GestureRecognizers)
        {
            if (gesture is SwipeGestureRecognizer) return DragAxis.Horizontal;
        }

        // Bibliotecas que desenham o próprio arrasto (painel da folha inferior, sliders, carrosséis e abas do
        // Syncfusion e do Sharpnado). Só tipos de fora: os previews do app também têm esses nomes.
        var type = view.GetType();
        if (type.Namespace?.StartsWith("ComponentVault", StringComparison.Ordinal) != false) return DragAxis.None;
        var name = type.Name;
        if (name.Contains("BottomSheetBorder", StringComparison.Ordinal)) return DragAxis.Vertical;
        return name.Contains("Slider", StringComparison.Ordinal)
            || name.Contains("Carousel", StringComparison.Ordinal)
            || name.Contains("TabView", StringComparison.Ordinal)
            ? DragAxis.Horizontal
            : DragAxis.None;
    }
}
