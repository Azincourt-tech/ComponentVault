using ComponentVault.Lib.Showcase.Layouts;

namespace ComponentVault.Tests.Services;

/// <summary>Layouts: quantas colunas cabem e onde cada item fica, só com números.</summary>
public class LayoutPlanTests
{
    [Theory]
    [InlineData(320, 150, 12, 2)] // 150 + 12 + 150 = 312
    [InlineData(312, 150, 12, 2)] // justo
    [InlineData(310, 150, 12, 1)]
    [InlineData(1000, 150, 12, 6)]
    [InlineData(80, 150, 12, 1)] // nunca menos que uma
    public void ColunasQueCabem(double width, double min, double gap, int expected) => Assert.Equal(expected, LayoutPlans.Columns(width, min, gap));

    [Fact]
    public void ColunasRespeitamOLimite()
    {
        Assert.Equal(3, LayoutPlans.Columns(1000, 150, 12, 3));
        Assert.Equal(1, LayoutPlans.Columns(double.PositiveInfinity, 150, 12));
        Assert.Equal(1, LayoutPlans.Columns(500, 0, 12));
    }

    [Fact]
    public void MuralPoeCadaItemNaColunaMaisCurta()
    {
        double[] heights = [100, 40, 40, 30];
        var plan = LayoutPlans.Masonry(4, 210, 2, 10, (i, _) => heights[i]);
        Assert.Equal([new Slot(0, 0, 100, 100), new Slot(110, 0, 100, 40), new Slot(110, 50, 100, 40), new Slot(110, 100, 100, 30)], plan.Slots);
        Assert.Equal((210, 130), (plan.Width, plan.Height));
    }

    [Fact]
    public void MuralEmpatadoComecaPelaEsquerda() =>
        Assert.Equal([0, 70, 140, 0], LayoutPlans.Masonry(4, 200, 3, 10, (_, _) => 50).Slots.Select(s => s.X));

    [Fact]
    public void MuralNaoSobrepoeNada()
    {
        var random = new Random(7);
        var heights = Enumerable.Range(0, 60).Select(_ => 20 + random.NextDouble() * 180).ToArray();
        for (var columns = 1; columns <= 5; columns++)
        {
            var slots = LayoutPlans.Masonry(60, 700, columns, 8, (i, _) => heights[i]).Slots;
            for (var a = 0; a < slots.Count; a++)
                for (var b = a + 1; b < slots.Count; b++)
                    Assert.False(slots[a].X < slots[b].Right && slots[b].X < slots[a].Right && slots[a].Y < slots[b].Bottom && slots[b].Y < slots[a].Bottom);
        }
    }

    [Fact]
    public void FilaQuebraComVaoIgualNasDuasDirecoes()
    {
        var plan = LayoutPlans.Flow([(60, 30), (60, 30), (60, 30)], 130, 10, 0, int.MaxValue, out var hidden);
        Assert.Equal([new Slot(0, 0, 60, 30), new Slot(70, 0, 60, 30), new Slot(0, 40, 60, 30)], plan.Slots);
        Assert.Equal((70, 0), (plan.Height, hidden));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 20)]
    [InlineData(1, 40)]
    public void FilaAlinhaALinha(double align, double x) =>
        Assert.Equal(x, LayoutPlans.Flow([(60, 30)], 100, 10, align, int.MaxValue, out _).Slots[0].X);

    [Fact]
    public void FilaEncolheOItemMaiorQueALargura()
    {
        var plan = LayoutPlans.Flow([(40, 20), (300, 20), (40, 20)], 100, 10, 0, int.MaxValue, out _);
        Assert.Equal(new Slot(0, 30, 100, 20), plan.Slots[1]);
        Assert.Equal(60, plan.Slots[2].Y);
    }

    [Fact]
    public void FilaComLimiteDizQuantosSumiram()
    {
        var plan = LayoutPlans.Flow([.. Enumerable.Repeat((50.0, 20.0), 7)], 110, 10, 0, 2, out var hidden);
        Assert.Equal((3, 50), (hidden, plan.Height));
        Assert.Equal(default, plan.Slots[4]);
    }

    [Fact]
    public void FilaCentralizaNaAlturaDaLinha() =>
        Assert.Equal(10, LayoutPlans.Flow([(40, 40), (40, 20)], 200, 10, 0, 1, out _).Slots[1].Y);

    [Fact]
    public void RodaComecaNoAltoEGiraNoSentidoDoRelogio()
    {
        var slots = LayoutPlans.Radial([.. Enumerable.Repeat((20.0, 20.0), 4)], 200, 0).Slots;
        double[] x = [90, 180, 90, 0], y = [0, 90, 180, 90];
        for (var i = 0; i < 4; i++) Assert.Equal((x[i], y[i]), (Math.Round(slots[i].X, 6), Math.Round(slots[i].Y, 6)));

        var turned = LayoutPlans.Radial([.. Enumerable.Repeat((20.0, 20.0), 4)], 200, 90).Slots;
        Assert.Equal((180, 90), (Math.Round(turned[0].X, 6), Math.Round(turned[0].Y, 6)));
    }

    [Fact]
    public void RodaCabeNoQuadrado() =>
        Assert.All(LayoutPlans.Radial([(60, 30), (20, 50), (40, 40)], 180, 33).Slots, s => Assert.True(s.X >= -0.01 && s.Y >= -0.01 && s.Right <= 180.01 && s.Bottom <= 180.01));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-60, 1)] // seis itens: 60 graus cada
    [InlineData(-89, 1)]
    [InlineData(-91, 2)]
    [InlineData(60, 5)]
    [InlineData(725, 0)] // duas voltas
    public void GiroDizQuemEstaNoAlto(double turn, int index) => Assert.Equal(index, LayoutPlans.TopIndex(turn, 6));

    [Theory]
    [InlineData(5, 0, 60)] // pelo lado mais curto, e não 300 para trás
    [InlineData(1, 0, -60)]
    [InlineData(0, 700, 720)]
    public void GiroVaiPeloLadoMaisCurto(int index, double from, double to)
    {
        Assert.Equal(to, LayoutPlans.TurnTo(index, 6, from), 6);
        Assert.Equal(index, LayoutPlans.TopIndex(LayoutPlans.TurnTo(index, 6, from), 6));
    }

    [Theory]
    [InlineData(50, 0, 100, 50, 90)] // do alto para a direita
    [InlineData(100, 50, 50, 0, -90)]
    [InlineData(0, 49, 0, 51, -2.29)] // cruza a esquerda sem dar a volta
    public void DedoEmVoltaDoCentroGiraARoda(double x1, double y1, double x2, double y2, double turn) =>
        Assert.Equal(turn, LayoutPlans.TurnBetween(x1, y1, x2, y2, 100), 2);

    [Fact]
    public void SemItensNaoOcupaNada()
    {
        Assert.Same(LayoutPlan.Empty, LayoutPlans.Masonry(0, 100, 2, 8, (_, _) => 1));
        Assert.Same(LayoutPlan.Empty, LayoutPlans.Flow([], 100, 8, 0, 1, out _));
        Assert.Same(LayoutPlan.Empty, LayoutPlans.Radial([], 100, 0));
    }
}
