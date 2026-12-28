namespace ComponentVault.Lib.Showcase.SideMenus;

/// <summary>Como o menu convive com o conteúdo.</summary>
public enum MenuShape
{
    /// <summary>Escondido; abre por cima do conteúdo.</summary>
    Drawer,

    /// <summary>Uma faixa só de ícones, sempre à vista; aberta, passa por cima do conteúdo.</summary>
    Rail,

    /// <summary>Aberto e fixo ao lado do conteúdo.</summary>
    Fixed,
}

// snippet:control.menuplans
/// <summary>
/// Que forma o menu tem em cada largura. Quem manda é o espaço que sobra para o conteúdo, e não o aparelho: uma
/// janela estreita no desktop recebe o menu do celular.
/// </summary>
/// <param name="Panel">Largura do menu aberto.</param>
/// <param name="Inset">Quanto o conteúdo cede ao menu quando ele está fechado (ou sempre, se for fixo).</param>
public readonly record struct MenuPlan(MenuShape Shape, double Panel, double Inset)
{
    public const double RailWidth = 72;
    public const double PanelWidth = 280;
    public const double RailFrom = 600;
    public const double FixedFrom = 1000;

    /// <summary>Faixa do conteúdo que continua à vista: mostra que há algo atrás e dá onde tocar para fechar.</summary>
    public const double Peek = 56;

    /// <param name="pinned">A escolha da pessoa: fixar, soltar ou, sem escolha, o que a largura pede.</param>
    public static MenuPlan For(double width, bool? pinned = null) => For(width, width switch
    {
        < RailFrom => MenuShape.Drawer, // aqui não cabe menu fixo, mesmo que a pessoa o tenha fixado antes
        < FixedFrom => pinned == true ? MenuShape.Fixed : MenuShape.Rail,
        _ => pinned == false ? MenuShape.Rail : MenuShape.Fixed,
    });

    public static MenuPlan For(double width, MenuShape shape, double panelWidth = PanelWidth)
    {
        var panel = Math.Min(panelWidth, Math.Max(0, width - Peek));
        return new MenuPlan(shape, panel, shape switch
        {
            MenuShape.Rail => Math.Min(RailWidth, panel),
            MenuShape.Fixed => panel,
            _ => 0,
        });
    }

    /// <summary>Largura do menu à vista em cada momento da abertura.</summary>
    public double Visible(double open) => Shape switch
    {
        MenuShape.Fixed => Panel,
        MenuShape.Rail => Inset + ((Panel - Inset) * Math.Max(0, open)),
        _ => Panel * Math.Max(0, open),
    };
}
// /snippet:control.menuplans
