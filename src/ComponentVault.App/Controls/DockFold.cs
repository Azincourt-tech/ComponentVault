namespace ComponentVault.App.Controls;

/// <summary>
/// Quando a barra do celular se recolhe: ao rolar para baixo. E quando volta: ao rolar para cima, no começo e
/// no fim da página. Só a conta, sem MAUI; quem mexe na barra é a <c>NavDock</c>.
/// </summary>
public sealed class DockFold
{
    /// <summary>Descer isto recolhe. Menos que isto é o dedo se ajeitando na tela.</summary>
    public const double FoldAfter = 24;

    /// <summary>Subir isto abre: quem volta um pouco costuma estar atrás da barra.</summary>
    public const double UnfoldAfter = 12;

    /// <summary>A esta distância do começo ou do fim, a barra fica aberta: ali ela não cobre nada.</summary>
    public const double Edge = 24;

    /// <summary>
    /// Com menos que isto pela frente, não vale recolher: a barra voltaria logo em seguida, no fim da página.
    /// </summary>
    public const double Room = 120;

    private double _travel; // quanto se rolou sem mudar de sentido

    public bool IsFolded { get; private set; }

    /// <summary>A página rolou. Devolve se a barra mudou de estado.</summary>
    /// <param name="delta">Quanto andou desde o último aviso; positivo é para baixo.</param>
    /// <param name="above">Quanto há de página para cima.</param>
    /// <param name="below">Quanto há de página para baixo.</param>
    public bool Scroll(double delta, double above, double below)
    {
        if (above <= Edge || below <= Edge) return Set(false);

        _travel = Math.Sign(delta) == Math.Sign(_travel) ? _travel + delta : delta;
        if (_travel <= -UnfoldAfter) return Set(false);
        return _travel >= FoldAfter && below > Room && Set(true);
    }

    /// <summary>Abre por outro motivo: um toque nela, outra aba, outra página. Devolve se estava recolhida.</summary>
    public bool Open() => Set(false);

    private bool Set(bool folded)
    {
        if (!folded) _travel = 0; // depois de abrir, é preciso descer tudo de novo
        if (folded == IsFolded) return false;
        IsFolded = folded;
        return true;
    }
}
