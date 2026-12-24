using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.showwhen
/// <summary>
/// Mostra um filho por vez, conforme o estado. O layout recebe <c>ShowWhen.State</c>, e cada filho diz
/// quando aparece com <c>ShowWhen.Is</c> (um nome, ou vários separados por vírgula). O que sai esmaece
/// antes de o outro entrar, e mudar de ideia no meio não quebra nada: vale a última mudança.
/// </summary>
public static class ShowWhen
{
    public static readonly BindableProperty StateProperty = BindableProperty.CreateAttached(
        "State", typeof(object), typeof(ShowWhen), null, propertyChanged: (view, before, _) => OnStateChanged((Layout)view, before is null));

    public static readonly BindableProperty IsProperty = BindableProperty.CreateAttached("Is", typeof(string), typeof(ShowWhen), null);

    /// <summary>O que o leitor de tela fala quando este filho aparece. Sem isso, quem não vê a tela não sabe que ela mudou.</summary>
    public static readonly BindableProperty SaysProperty = BindableProperty.CreateAttached("Says", typeof(string), typeof(ShowWhen), null);

    // A mudança mais recente: a que está no meio desiste quando vê outra aqui.
    private static readonly BindableProperty TurnProperty = BindableProperty.CreateAttached("Turn", typeof(object), typeof(ShowWhen), null);

    public static object? GetState(BindableObject view) => view.GetValue(StateProperty);

    public static void SetState(BindableObject view, object? value) => view.SetValue(StateProperty, value);

    public static string? GetIs(BindableObject view) => (string?)view.GetValue(IsProperty);

    public static void SetIs(BindableObject view, string? value) => view.SetValue(IsProperty, value);

    public static string? GetSays(BindableObject view) => (string?)view.GetValue(SaysProperty);

    public static void SetSays(BindableObject view, string? value) => view.SetValue(SaysProperty, value);

    private static void OnStateChanged(Layout layout, bool isFirst)
    {
        if (isFirst) layout.ChildAdded += (_, e) => { if (e.Element is View child) child.IsVisible = Fits(layout, child); };
        if (isFirst || !layout.IsLoaded || ReducedMotion.IsOn)
        {
            foreach (var child in layout.OfType<View>()) (child.IsVisible, child.Opacity) = (Fits(layout, child), 1);
            if (layout.IsLoaded) Announce(layout);
            return;
        }

        _ = SwapAsync(layout);
    }

    private static async Task SwapAsync(Layout layout)
    {
        var turn = new object();
        layout.SetValue(TurnProperty, turn);
        await Task.WhenAll(layout.OfType<View>().Where(child => child.IsVisible && !Fits(layout, child)).Select(child => child.FadeToAsync(0, 110)));
        if (layout.GetValue(TurnProperty) != turn) return;

        foreach (var child in layout.OfType<View>())
        {
            var fits = Fits(layout, child);
            if (fits && !child.IsVisible) child.Opacity = 0;
            child.IsVisible = fits;
            if (fits) _ = child.FadeToAsync(1, 220, Easing.CubicOut);
        }

        Announce(layout);
    }

    private static bool Fits(Layout layout, View child) =>
        GetIs(child) is not { } names || names.Split(',', StringSplitOptions.TrimEntries).Contains(GetState(layout)?.ToString());

    private static void Announce(Layout layout)
    {
        if (layout.OfType<View>().FirstOrDefault(child => child.IsVisible && GetSays(child) is not null) is { } shown)
            SemanticScreenReader.Announce(GetSays(shown)!);
    }
}
// /snippet:control.showwhen
