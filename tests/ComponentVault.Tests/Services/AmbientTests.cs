using ComponentVault.Core.Models;
using ComponentVault.Lib.Controls;

namespace ComponentVault.Tests.Services;

/// <summary>O fundo que reage: quanto a luz pende para o toque e que cor cada seção tem, sem tela.</summary>
public class AmbientTests
{
    private static void Run(AmbientPull pull, double seconds, (double, double)? touch, int fps = 60, double limit = 90)
    {
        for (var i = 0; i < seconds * fps; i++) pull.Step(1d / fps, touch, 200, 400, limit);
    }

    [Fact]
    public void Light_leans_towards_the_touch_and_goes_back()
    {
        var pull = new AmbientPull(0.35);
        Run(pull, 2, (350, 400));
        Assert.True(pull.X > 20);
        Assert.Equal(0, pull.Y, 6);

        Run(pull, 6, null);
        Assert.Equal(0, pull.X, 0);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(60)]
    [InlineData(900)]
    [InlineData(1e6)]
    public void It_never_passes_the_touch_nor_the_limit(double distance)
    {
        var pull = new AmbientPull(1);
        Run(pull, 5, (200 + distance, 400));
        Assert.InRange(pull.X, 0, Math.Min(distance, 90) + 0.001);
    }

    [Fact]
    public void A_quick_tap_is_only_a_nudge()
    {
        var tap = new AmbientPull(0.35);
        var hold = new AmbientPull(0.35);
        Run(tap, 0.08, (380, 700));
        Run(hold, 2, (380, 700));
        Assert.InRange(tap.X, 0.01, hold.X * 0.3);
    }

    [Fact]
    public void Half_the_frames_give_the_same_movement()
    {
        var slow = new AmbientPull(0.35);
        var fast = new AmbientPull(0.35);
        Run(slow, 0.5, (380, 700), fps: 30);
        Run(fast, 0.5, (380, 700), fps: 60);
        Assert.Equal(fast.X, slow.X, 6);
        Assert.Equal(fast.Y, slow.Y, 6);
    }

    [Fact]
    public void Nothing_breaks_at_the_edges()
    {
        var pull = new AmbientPull(0.35);
        pull.Step(0, (300, 300), 0, 0, 90);        // dois quadros no mesmo instante
        pull.Step(-1, (300, 300), 0, 0, 90);       // relógio que voltou
        Assert.Equal((0, 0), (pull.X, pull.Y));
        pull.Step(0.1, (200, 400), 200, 400, 90);  // toque bem no meio dela
        pull.Step(0.1, (300, 300), 0, 0, 0);       // página ainda sem tamanho
        Assert.Equal((0, 0), (pull.X, pull.Y));

        pull.Step(1, (300, 300), 0, 0, 90);
        pull.Reset();
        Assert.Equal((0, 0), (pull.X, pull.Y));
    }

    // ---- As cores ----

    private static string Tone(int tone) => string.Join(' ', Enumerable.Range(0, 4).Select(blob => AmbientTones.BrushKey(tone, blob)));

    [Fact]
    public void Each_category_has_its_own_light()
    {
        var categories = Enum.GetValues<ComponentCategory>().Select(c => (int)c).ToList();
        Assert.True(categories.Max() < AmbientTones.Count);
        Assert.Equal(categories.Count, categories.Select(Tone).Distinct().Count());
        Assert.DoesNotContain(Tone(-1), categories.Select(Tone));
        Assert.Equal(categories.Count, categories.Select(AmbientTones.Start).Distinct().Count());
        Assert.All(categories, c => Assert.InRange(AmbientTones.Start(c), 0, 1));
    }

    [Fact]
    public void Every_light_uses_the_three_colors_of_the_palette()
    {
        foreach (var tone in Enumerable.Range(-1, AmbientTones.Count + 1))
            Assert.Equal(3, Enumerable.Range(0, 4).Select(blob => AmbientTones.BrushKey(tone, blob)).Distinct().Count());
    }
}
