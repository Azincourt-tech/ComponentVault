using ComponentVault.Lib.Showcase.SideMenus;

namespace ComponentVault.Tests.Services;

/// <summary>Menu lateral: o gesto, a forma em cada largura e a árvore com busca, tudo sem tela.</summary>
public class SideMenuTests
{
    // ---- O dedo ----

    [Theory]
    [InlineData(0, 140, 0.5)]   // metade da largura
    [InlineData(0, -40, 0)]     // fechado não abre para o outro lado
    [InlineData(1, -70, 0.75)]  // aberto, voltando
    [InlineData(1, -400, 0)]
    public void Panel_follows_the_finger(double from, double moved, double expected) =>
        Assert.Equal(expected, DrawerMath.Follow(from, moved, 280), 3);

    [Fact]
    public void Past_the_end_it_gives_a_little_and_stops()
    {
        var a = DrawerMath.Follow(1, 40, 280);
        var b = DrawerMath.Follow(1, 200, 280);
        var c = DrawerMath.Follow(1, 5000, 280);
        Assert.True(a > 1 && b > a && c > b && c <= 1.06);
        Assert.Equal(0.3, DrawerMath.Follow(0.3, 50, 0)); // ainda sem tamanho: fica onde está
    }

    [Theory]
    [InlineData(0.6, 0, true)]
    [InlineData(0.4, 0, false)]
    [InlineData(0.2, 900, true)]    // gesto rápido para abrir, mesmo no começo
    [InlineData(0.9, -900, false)]  // e para fechar, mesmo quase aberto
    [InlineData(0.9, -200, true)]   // devagar não conta como gesto rápido
    public void Release_settles_by_speed_then_position(double open, double velocity, bool opens) =>
        Assert.Equal(opens, DrawerMath.Settles(open, velocity));

    [Fact]
    public void The_shorter_the_way_the_shorter_the_time()
    {
        var whole = DrawerMath.Remaining(0, true, 0, 280);
        var rest = DrawerMath.Remaining(0.8, true, 0, 280);
        var fast = DrawerMath.Remaining(0.2, true, 2000, 280);
        Assert.Equal(320u, whole);
        Assert.True(rest < whole);
        Assert.InRange(fast, 110u, whole);
        Assert.Equal(140u, DrawerMath.Remaining(0, true, 0, 0));
    }

    [Fact]
    public void Items_arrive_in_order_and_all_end_together()
    {
        for (var i = 1; i < 12; i++) Assert.True(DrawerMath.Arrival(0.5, i) <= DrawerMath.Arrival(0.5, i - 1));
        Assert.All(Enumerable.Range(0, 30), i => Assert.Equal(1, DrawerMath.Arrival(1, i)));
        Assert.All(Enumerable.Range(0, 30), i => Assert.Equal(0, DrawerMath.Arrival(0, i)));
        Assert.True(DrawerMath.Arrival(0.7, 29) > 0); // lista longa também aparece
    }

    [Theory]
    [InlineData(false, 10, 20, 5, true)]    // da borda, para o lado que abre
    [InlineData(false, 90, 20, 5, false)]   // longe da borda: o gesto é do conteúdo
    [InlineData(false, 10, 20, 30, false)]  // mais para baixo que para o lado: a página rola
    [InlineData(false, 10, -20, 0, false)]
    [InlineData(true, 300, -20, 5, true)]   // aberto, fecha de qualquer lugar
    [InlineData(true, 10, 20, 5, false)]
    public void Only_the_right_gesture_moves_the_menu(bool isOpen, double start, double moved, double across, bool takes) =>
        Assert.Equal(takes, DrawerMath.Takes(isOpen, start, 32, moved, across));

    [Fact]
    public void Velocity_reads_only_the_last_moments()
    {
        var meter = new VelocityMeter();
        Assert.Equal(0, meter.Read(0));
        meter.Add(0, 0);
        meter.Add(10, 500);  // devagar no começo
        meter.Add(40, 530);
        meter.Add(70, 560);
        Assert.Equal(1000, meter.Read(565), 0);
        Assert.Equal(0, meter.Read(900)); // parou o dedo antes de soltar
        meter.Reset();
        Assert.Equal(0, meter.Read(900));
    }

    [Fact]
    public void Liquid_edge_is_straight_at_both_ends_and_stays_inside()
    {
        Assert.Equal(0, LiquidEdge.Bulge(0, 280), 6);
        Assert.Equal(0, LiquidEdge.Bulge(1, 280), 6);
        Assert.Equal(72, LiquidEdge.Bulge(0.5, 280), 6);
        foreach (var finger in new[] { -50d, 0, 200, 399, 900 })
        {
            var points = LiquidEdge.Points(140, 72, finger, 400);
            Assert.Equal(7, points.Length);
            Assert.All(points, point => Assert.InRange(point.Y, 0, 400));
            Assert.Equal(212, points[3].X);
            Assert.True(points[0].Y < points[3].Y && points[3].Y < points[6].Y); // começo, ponta e fim
        }
    }

    // ---- A forma em cada largura ----

    [Theory]
    [InlineData(390, MenuShape.Drawer, 0)]
    [InlineData(599, MenuShape.Drawer, 0)]
    [InlineData(600, MenuShape.Rail, 72)]
    [InlineData(999, MenuShape.Rail, 72)]
    [InlineData(1000, MenuShape.Fixed, 280)]
    public void Shape_follows_the_width(double width, MenuShape shape, double inset)
    {
        var plan = MenuPlan.For(width);
        Assert.Equal((shape, inset), (plan.Shape, plan.Inset));
    }

    [Theory]
    [InlineData(390, true, MenuShape.Drawer)]  // não cabe: a escolha espera a janela crescer
    [InlineData(800, true, MenuShape.Fixed)]
    [InlineData(1200, false, MenuShape.Rail)]
    public void Pinning_wins_while_it_fits(double width, bool pinned, MenuShape shape) =>
        Assert.Equal(shape, MenuPlan.For(width, pinned).Shape);

    [Fact]
    public void Panel_never_covers_everything()
    {
        Assert.Equal(280, MenuPlan.For(390).Panel);
        Assert.Equal(200 - MenuPlan.Peek, MenuPlan.For(200).Panel);
        Assert.Equal(0, MenuPlan.For(20).Panel);
        Assert.Equal(0, MenuPlan.For(20, MenuShape.Rail).Inset);
    }

    [Fact]
    public void Visible_width_goes_from_closed_to_open()
    {
        var rail = MenuPlan.For(800);
        Assert.Equal((72d, 176d, 280d), (rail.Visible(0), rail.Visible(0.5), rail.Visible(1)));
        Assert.Equal((0d, 280d), (MenuPlan.For(390).Visible(0), MenuPlan.For(390).Visible(1)));
        Assert.Equal(280, MenuPlan.For(1200).Visible(0)); // fixo não fecha
    }

    // ---- A árvore ----

    private static MenuTree Tree() => new(
    [
        new("inicio", "Início"),
        new("projetos", "Projetos", Children: [new("app", "Aplicativo", Count: 3), new("site", "Site novo", Count: 2)]),
        new("config", "Configurações", Children: [new("conta", "Conta"), new("avisos", "Avisos")]),
    ]);

    private static string[] Titles(MenuTree tree) => [.. tree.Rows().Select(row => row.Node.Title)];

    [Fact]
    public void Groups_open_and_close()
    {
        var tree = Tree();
        Assert.Equal(["Início", "Projetos", "Configurações"], Titles(tree));
        tree.Toggle("projetos");
        Assert.Equal(["Início", "Projetos", "Aplicativo", "Site novo", "Configurações"], Titles(tree));
        Assert.Equal([0, 0, 1, 1, 0], tree.Rows().Select(row => row.Depth));
        tree.Toggle("projetos");
        Assert.Equal(3, tree.Rows().Count);
    }

    [Fact]
    public void Selecting_opens_the_way_and_a_closed_group_tells_where_you_are()
    {
        var tree = Tree();
        tree.Select("site");
        Assert.Contains("Site novo", Titles(tree));
        Assert.Equal(["Projetos", "Site novo"], tree.PathTo("site").Select(node => node.Title));

        var group = tree.Rows()[1].Node;
        Assert.False(tree.HoldsSelected(group));
        tree.Toggle("projetos");
        Assert.True(tree.HoldsSelected(group));
        Assert.Equal(5, group.Total);

        tree.Select("não existe");
        Assert.Equal("site", tree.Selected);
    }

    [Fact]
    public void Search_ignores_accents_and_opens_the_groups()
    {
        var tree = Tree();
        tree.Query = " inicio ";
        var row = Assert.Single(tree.Rows());
        Assert.Equal(("Início", 0, 6), (row.Node.Title, row.MatchStart, row.MatchLength));

        tree.Query = "avi";
        Assert.Equal(["Configurações", "Avisos"], Titles(tree));

        tree.Query = "PROJ"; // achou o grupo: mostra o que há nele
        Assert.Equal(["Projetos", "Aplicativo", "Site novo"], Titles(tree));

        tree.Query = "xyz";
        Assert.Empty(tree.Rows());

        tree.Query = "";
        Assert.Equal(3, tree.Rows().Count); // volta como estava
    }

    [Fact]
    public void Fold_keeps_the_length()
    {
        Assert.Equal("configuracoes", MenuTree.Fold("Configurações"));
        const string emoji = "Ação 🚀";
        Assert.Equal(emoji.Length, MenuTree.Fold(emoji).Length);
    }
}
