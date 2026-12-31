using ComponentVault.Lib.Theming;
using Microsoft.Maui.Layouts;

namespace ComponentVault.App.Controls;

/// <summary>
/// Uma coluna no meio do espaço, com largura máxima. No Windows, uma <c>CollectionView</c> com <c>MaximumWidthRequest</c>
/// corta itens; com a margem calculada no <c>SizeChanged</c>, a lista se media duas vezes a cada mudança de largura, e a
/// abertura do painel lateral engasgava. Aqui a largura sai de uma conta só: enquanto a coluna couber inteira, a lista nem
/// percebe que a página mudou.
/// </summary>
public sealed class CenteredColumn : Layout, ILayoutManager
{
    public double MaxWidth { get; set; } = double.PositiveInfinity;

    private static double Side => Adaptive.Current.IsCompact ? 12 : 32;

    protected override ILayoutManager CreateLayoutManager() => this;

    Size ILayoutManager.Measure(double widthConstraint, double heightConstraint)
    {
        var size = Size.Zero;
        foreach (var child in this) size = child.Measure(ColumnFor(widthConstraint), heightConstraint);
        return new Size(double.IsInfinity(widthConstraint) ? size.Width : widthConstraint, double.IsInfinity(heightConstraint) ? size.Height : heightConstraint);
    }

    Size ILayoutManager.ArrangeChildren(Rect bounds)
    {
        var width = ColumnFor(bounds.Width);
        foreach (var child in this) child.Arrange(new Rect(bounds.X + (bounds.Width - width) / 2, bounds.Y, width, bounds.Height));
        return bounds.Size;
    }

    private double ColumnFor(double width) => Math.Max(0, Math.Min(MaxWidth, width - 2 * Side));
}
