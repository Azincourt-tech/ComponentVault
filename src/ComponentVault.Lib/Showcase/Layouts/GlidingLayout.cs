using ComponentVault.Lib.Theming;
using Microsoft.Maui.Layouts;

namespace ComponentVault.Lib.Showcase.Layouts;

// snippet:control.glidinglayout
/// <summary>
/// Base dos layouts próprios: a classe que herda só diz onde cada item fica (<see cref="Plan"/>). Aqui ficam
/// medir, posicionar e o movimento: item que muda de lugar desliza até o novo, e item que entra aparece.
/// <para>
/// O layout põe cada item no lugar final na hora, e o deslize é só um <c>TranslationX/Y</c> que volta a zero.
/// Assim, a animação não refaz a conta a cada quadro.
/// </para>
/// </summary>
public abstract class GlidingLayout : Layout, ILayoutManager
{
    private const uint Length = 340;
    private readonly Dictionary<IView, Rect> _places = [];
    private readonly HashSet<IView> _left = []; // os que o plano deixou de fora
    private (double Width, LayoutPlan Plan)? _measured;
    private bool _glide;

    protected override ILayoutManager CreateLayoutManager() => this;

    /// <summary>Onde cada item visível fica, para esta largura (sem o Padding).</summary>
    protected abstract LayoutPlan Plan(IReadOnlyList<IView> items, double width);

    /// <summary>A próxima passada desliza os itens até o lugar novo. Entrar, sair e trocar de ordem já pedem isso.</summary>
    public void Glide()
    {
        _glide = !ReducedMotion.IsOn;
        InvalidateMeasure();
    }

    protected static void OnPlanChanged(BindableObject layout, object oldValue, object newValue) => ((GlidingLayout)layout).Glide();

    protected override void OnInsert(int index, IView view)
    {
        base.OnInsert(index, view);
        _glide = IsLoaded && !ReducedMotion.IsOn;
    }

    protected override void OnRemove(int index, IView view)
    {
        base.OnRemove(index, view);
        _glide = IsLoaded && !ReducedMotion.IsOn;
    }

    private List<IView> Shown() => [.. Children.Where(child => child.Visibility != Visibility.Collapsed)];

    Size ILayoutManager.Measure(double widthConstraint, double heightConstraint)
    {
        var width = widthConstraint - Padding.HorizontalThickness;
        var plan = Plan(Shown(), width);
        _measured = (width, plan);
        return new Size(plan.Width + Padding.HorizontalThickness, plan.Height + Padding.VerticalThickness);
    }

    Size ILayoutManager.ArrangeChildren(Rect bounds)
    {
        var items = Shown();
        var width = bounds.Width - Padding.HorizontalThickness;
        var plan = _measured is { } last && Math.Abs(last.Width - width) < 0.5 && last.Plan.Slots.Count == items.Count ? last.Plan : Plan(items, width);
        for (var i = 0; i < items.Count; i++)
        {
            var slot = plan.Slots[i];
            var place = new Rect(bounds.X + Padding.Left + slot.X, bounds.Y + Padding.Top + slot.Y, slot.Width, slot.Height);
            items[i].Arrange(place);
            ShowOrLeaveOut(items[i], slot.Width > 0);
            if (_glide && items[i] is VisualElement view) Move(view, _places.TryGetValue(items[i], out var before) ? before : null, place);
            _places[items[i]] = place;
        }
        foreach (var gone in _places.Keys.Except(Children).ToList())
        {
            _places.Remove(gone);
            _left.Remove(gone);
        }
        _glide = false;
        return bounds.Size;
    }

    // Sem lugar no plano, o item some: com tamanho zero, o Android ainda desenharia o contorno como um ponto.
    private void ShowOrLeaveOut(IView item, bool hasPlace)
    {
        if (item is not VisualElement view || (hasPlace ? !_left.Remove(item) : !_left.Add(item))) return;
        view.CancelAnimations();
        view.Opacity = hasPlace ? 1 : 0;
    }

    private static void Move(VisualElement view, Rect? before, Rect place)
    {
        if (before is not { } from || from.Width == 0)
        {
            if (place.Width == 0) return;
            (view.Opacity, view.Scale) = (0, 0.92);
            _ = view.FadeToAsync(1, Length, Easing.CubicOut);
            _ = view.ScaleToAsync(1, Length, Easing.CubicOut);
            return;
        }
        // Se ainda estava deslizando, continua de onde aparecia, e não de onde ia parar.
        var (dx, dy) = (from.X + view.TranslationX - place.X, from.Y + view.TranslationY - place.Y);
        if (Math.Abs(dx) < 0.5 && Math.Abs(dy) < 0.5) return;
        if (place.Width == 0) return;
        view.CancelAnimations();
        (view.TranslationX, view.TranslationY, view.Opacity, view.Scale) = (dx, dy, 1, 1);
        _ = view.TranslateToAsync(0, 0, Length, Easing.CubicOut);
    }
}
// /snippet:control.glidinglayout
