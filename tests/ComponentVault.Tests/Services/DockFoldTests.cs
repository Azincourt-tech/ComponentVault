using ComponentVault.App.Controls;

namespace ComponentVault.Tests.Services;

/// <summary>A barra do celular que se recolhe ao rolar: quando sai e quando volta, sem tela.</summary>
public class DockFoldTests
{
    private const double PageLength = 2000; // quanto dá para rolar

    private readonly DockFold _fold = new();
    private double _y;

    // Rola aos poucos, como o dedo: a tela avisa a cada quadro, e não uma vez no fim.
    private void Scroll(double distance, double step = 5, double length = PageLength)
    {
        var target = Math.Clamp(_y + distance, 0, length);
        while (Math.Abs(target - _y) > 0.001)
        {
            var delta = Math.Clamp(target - _y, -step, step);
            _y += delta;
            _fold.Scroll(delta, _y, length - _y);
        }
    }

    [Fact]
    public void Going_down_folds_and_going_up_brings_it_back()
    {
        Scroll(400);
        Assert.True(_fold.IsFolded);
        Scroll(-40);
        Assert.False(_fold.IsFolded);
    }

    [Fact]
    public void A_nudge_changes_nothing()
    {
        Scroll(400);
        Scroll(-DockFold.UnfoldAfter + 2);
        Assert.True(_fold.IsFolded);

        Scroll(-60);
        Scroll(DockFold.FoldAfter - 4);
        Assert.False(_fold.IsFolded);
    }

    [Fact]
    public void Trembling_in_place_never_adds_up()
    {
        Scroll(300);
        Scroll(-60);
        for (var i = 0; i < 50; i++)
        {
            Scroll(8);
            Scroll(-8);
        }
        Assert.False(_fold.IsFolded);
    }

    [Fact]
    public void It_is_open_at_the_top_and_at_the_end()
    {
        Scroll(PageLength / 2);
        Assert.True(_fold.IsFolded);
        Scroll(PageLength);
        Assert.False(_fold.IsFolded);

        Scroll(-PageLength / 2);
        Scroll(200);
        Assert.True(_fold.IsFolded);
        Scroll(-PageLength, step: 900); // um salto só, até o começo
        Assert.False(_fold.IsFolded);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(80)]
    [InlineData(140)]
    public void A_page_that_barely_scrolls_leaves_it_alone(double length)
    {
        var changes = 0;
        for (var i = 0; i < 4; i++)
        {
            for (var y = 5d; y <= length; y += 5) if (_fold.Scroll(5, y, length - y)) changes++;
            for (var y = length - 5; y >= 0; y -= 5) if (_fold.Scroll(-5, y, length - y)) changes++;
        }
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Reaching_the_end_does_not_blink()
    {
        var changes = 0;
        for (var y = 5d; y <= PageLength; y += 5) if (_fold.Scroll(5, y, PageLength - y)) changes++;
        Assert.Equal(2, changes); // recolhe uma vez no caminho e abre uma vez no fim
    }

    [Fact]
    public void Opened_by_a_touch_it_takes_a_new_scroll_to_fold()
    {
        Scroll(400);
        Assert.True(_fold.Open());
        Assert.False(_fold.Open()); // já estava aberta
        Scroll(DockFold.FoldAfter - 4);
        Assert.False(_fold.IsFolded);
        Scroll(10);
        Assert.True(_fold.IsFolded);
    }

    [Fact]
    public void A_list_that_does_not_know_its_length_still_works()
    {
        _fold.Scroll(60, 60, double.PositiveInfinity);
        Assert.True(_fold.IsFolded);
        _fold.Scroll(30, 90, 0); // agora chegou ao fim
        Assert.False(_fold.IsFolded);
    }
}
