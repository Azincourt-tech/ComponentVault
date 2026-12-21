namespace ComponentVault.Lib.Theming;

/// <summary>
/// Onde um elemento está dentro de um contêiner que o contém, somando as posições dos pais. Serve para
/// ancorar balões, menus e destaques numa camada por cima (um Grid com o conteúdo e a camada na mesma
/// célula), sem depender das coordenadas da janela.
/// </summary>
public static class Anchor
{
    public static Rect BoundsIn(VisualElement view, VisualElement container)
    {
        double x = 0, y = 0;
        for (Element? current = view; current is VisualElement element && !ReferenceEquals(element, container); current = current.Parent)
        {
            x += element.X + element.TranslationX;
            y += element.Y + element.TranslationY;
            if (element.Parent is ScrollView scroll) { x -= scroll.ScrollX; y -= scroll.ScrollY; }
        }
        return new Rect(x, y, view.Width, view.Height);
    }
}
