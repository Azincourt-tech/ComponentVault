using ComponentVault.Lib.Controls;

namespace ComponentVault.Lib.Theming;

// snippet:theming.reveal
/// <summary>
/// Mantém o campo com foco inteiro à vista: rótulo, caixa e a mensagem embaixo. O sistema rola só até
/// a caixa de texto aparecer, e o erro fica escondido atrás do teclado.
/// <code>&lt;VerticalStackLayout theming:Reveal.OnFocus="True"&gt;</code>
/// </summary>
public static class Reveal
{
    private const double Room = 20;
    private const int KeyboardTime = 380; // o teclado leva uns 300 ms para subir e encolher a página: antes disso, a conta sai errada

    public static readonly BindableProperty OnFocusProperty = BindableProperty.CreateAttached(
        "OnFocus", typeof(bool), typeof(Reveal), false, propertyChanged: (view, _, on) =>
        {
            if (view is not VisualElement form) return;
            form.Loaded -= Watch;
            if (on is true) form.Loaded += Watch;
        });

    /// <summary>
    /// Quanto da rolagem fica sempre por baixo de outra coisa, como um cabeçalho recolhido. Sem isto,
    /// vale o <c>Padding</c> do alto da rolagem.
    /// </summary>
    public static readonly BindableProperty CoverProperty = BindableProperty.CreateAttached(
        "Cover", typeof(double), typeof(Reveal), -1d);

    /// <summary>O que precisa aparecer junto com o campo, embaixo dele: a força da senha, por exemplo.</summary>
    public static readonly BindableProperty UntilProperty = BindableProperty.CreateAttached(
        "Until", typeof(VisualElement), typeof(Reveal), null);

    // O campo em foco nesta rolagem é cuidado aqui: quem mais mexe nela com o teclado não precisa agir.
    private static readonly BindableProperty FollowingProperty = BindableProperty.CreateAttached(
        "Following", typeof(bool), typeof(Reveal), false);

    // Campos já ligados: a página pode carregar de novo (uma modal que fecha, por exemplo).
    private static readonly BindableProperty WatchedProperty = BindableProperty.CreateAttached(
        "Watched", typeof(bool), typeof(Reveal), false);

    public static bool GetOnFocus(BindableObject view) => (bool)view.GetValue(OnFocusProperty);

    public static void SetOnFocus(BindableObject view, bool value) => view.SetValue(OnFocusProperty, value);

    public static bool IsFollowing(BindableObject scroll) => (bool)scroll.GetValue(FollowingProperty);

    public static VisualElement? GetUntil(BindableObject view) => (VisualElement?)view.GetValue(UntilProperty);

    public static void SetUntil(BindableObject view, VisualElement? value) => view.SetValue(UntilProperty, value);

    public static double GetCover(BindableObject scroll) => (double)scroll.GetValue(CoverProperty);

    public static void SetCover(BindableObject scroll, double value) => scroll.SetValue(CoverProperty, value);

    private static void Watch(object? sender, EventArgs e)
    {
        foreach (var field in ((VisualElement)sender!).GetVisualTreeDescendants().OfType<IFormField>())
        {
            if (field is not VisualElement view || (bool)view.GetValue(WatchedProperty)) continue;
            view.SetValue(WatchedProperty, true);
            Follow(field, view);
        }
    }

    // O teclado pode demorar mais que a espera, ou mudar de altura entre um campo e outro (letras, números).
    // Por isso a conta é refeita quando a rolagem muda de tamanho com o campo em foco.
    private static void Follow(IFormField field, VisualElement view)
    {
        ScrollView? scroll = null;
        field.InputFocusChanged += (_, focus) =>
        {
            if (scroll is not null)
            {
                scroll.SizeChanged -= OnResized;
                scroll.SetValue(FollowingProperty, false);
            }
            scroll = focus.IsFocused ? ScrollOf(view) : null;
            if (scroll is null) return;
            scroll.SizeChanged += OnResized;
            scroll.SetValue(FollowingProperty, true);
            _ = ShowLaterAsync(field, view, DeviceInfo.Platform == DevicePlatform.Android ? KeyboardTime : 30);
        };

        void OnResized(object? sender, EventArgs e) => _ = ShowLaterAsync(field, view, 60);
    }

    private static ScrollView? ScrollOf(Element view)
    {
        for (var at = view.Parent; at is not null; at = at.Parent)
            if (at is ScrollView { Orientation: not ScrollOrientation.Horizontal } scroll) return scroll;
        return null;
    }

    private static async Task ShowLaterAsync(IFormField field, VisualElement view, int wait)
    {
        await Task.Delay(wait);
        if (field.IsInputFocused) await ShowAsync(view);
    }

    /// <summary>Rola o mínimo para o elemento aparecer inteiro. Já à vista, não mexe em nada.</summary>
    public static async Task ShowAsync(VisualElement view)
    {
        if (ScrollOf(view) is not { } scroll) return;

        var top = TopIn(view, scroll);
        var bottom = GetUntil(view) is { IsVisible: true } last ? TopIn(last, scroll) + last.Height : top + view.Height;
        var cover = GetCover(scroll) is >= 0 and var known ? known : scroll.Padding.Top;
        var start = scroll.ScrollY + cover + Room;
        var end = scroll.ScrollY + scroll.Height - Room;
        // Sem lugar para tudo, o começo do campo ganha.
        var target = top < start || bottom - top > end - start ? top - cover - Room
            : bottom > end ? bottom + Room - scroll.Height
            : scroll.ScrollY;
        if (Math.Abs(target - scroll.ScrollY) > 1) await scroll.ScrollToAsync(0, Math.Max(0, target), !ReducedMotion.IsOn);
    }

    private static double TopIn(VisualElement view, ScrollView scroll)
    {
        double top = 0;
        for (Element? at = view; at is VisualElement element && at != scroll; at = at.Parent) top += element.Y;
        return top;
    }
}
// /snippet:theming.reveal
