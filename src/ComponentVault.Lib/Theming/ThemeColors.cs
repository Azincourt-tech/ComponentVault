namespace ComponentVault.Lib.Theming;

/// <summary>
/// Acesso em C# aos tokens de cor do design system. As cores que variam por tema vivem na paleta
/// ativa (VaultThemeManager); em código usamos SetDynamicResource, que acompanha a troca ao vivo.
/// </summary>
public static class ThemeColors
{
    /// <summary>
    /// Disparado depois de trocar a paleta. Desenhos em GraphicsView/SkiaSharp (que leem cores
    /// na hora de pintar) assinam isto para se redesenhar.
    /// </summary>
    public static event EventHandler<AppThemeChangedEventArgs>? PaletteChanged;

    internal static void RaisePaletteChanged(AppTheme theme) =>
        PaletteChanged?.Invoke(null, new AppThemeChangedEventArgs(theme));

    /// <summary>Cor do token na paleta ativa.</summary>
    public static Color Resolve(string key, Color fallback)
    {
        if (Application.Current?.Resources.TryGetValue(key, out var value) != true) return fallback;

        return value switch
        {
            Color color => color,
            SolidColorBrush brush => brush.Color,
            _ => fallback,
        };
    }

    /// <summary>
    /// Cor do token vista de um elemento: a da página ou do painel que troca a paleta só para si (os papéis
    /// do leitor de documentos) e, sem isso, a da paleta ativa.
    /// </summary>
    public static Color ResolveFrom(Element element, string key, Color fallback)
    {
        for (Element? e = element; e is not null; e = e.Parent)
        {
            if (e is VisualElement { Resources: { Count: > 0 } local } && local.TryGetValue(key, out var value) && value is Color color) return color;
        }
        return Resolve(key, fallback);
    }

    /// <summary>Liga a propriedade ao token: a cor troca sozinha quando o tema muda.</summary>
    public static void SetThemeColor(this Element target, BindableProperty property, string key) =>
        target.SetDynamicResource(property, key);

    /// <summary>Igual a SetThemeColor, para propriedades do tipo Brush (Stroke, Fill).</summary>
    public static void SetThemeBrush(this Element target, BindableProperty property, string key) =>
        target.SetDynamicResource(property, key);
}
