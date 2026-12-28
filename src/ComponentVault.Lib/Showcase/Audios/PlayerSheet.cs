using ComponentVault.Lib.Showcase.SideMenus;

namespace ComponentVault.Lib.Showcase.Audios;

/// <summary>O que fazer quando o dedo solta o player.</summary>
public enum SheetAction { None, Open, Close, Next, Previous, Dismiss }

// snippet:control.playersheet
/// <summary>Lugar e tamanho de uma peça, contados do canto de cima, à esquerda.</summary>
public readonly record struct Spot(double X, double Y, double Scale)
{
    public Spot Toward(Spot end, double t) => new(X + ((end.X - X) * t), Y + ((end.Y - Y) * t), Scale + ((end.Scale - Scale) * t));
}

/// <summary>
/// Onde fica cada peça do player, pequeno e aberto. A peça é uma só: entre um e outro ela anda e muda de escala, e
/// por isso a capa que se toca é a mesma que cresce.
/// </summary>
/// <param name="textScale">A letra do sistema. Quem cede altura é a capa.</param>
public sealed class PlayerSheet(double width, double height, double textScale = 1)
{
    public const double Bar = 64;          // altura do player pequeno
    public const double Margin = 8;        // em volta dele
    public const double MiniCover = 44;
    public const double PlaySize = 64;
    public const double SideSize = 48;     // anterior e próxima
    public const double WaveHeight = 44;
    public const double TitleSize = 24;
    public const double ArtistSize = 16;
    private const double Header = 56;
    private const double Column = 420;     // numa janela larga, o conteúdo não se espalha
    private const double MiniTitle = 15, MiniArtist = 13;

    private double TitleLine => TitleSize * 1.35 * textScale;
    private double ArtistLine => ArtistSize * 1.35 * textScale;
    private double TimesLine => 18 * textScale;
    private double Below => 18 + TitleLine + ArtistLine + 10 + WaveHeight + TimesLine + 8 + PlaySize + 20;

    public double Width { get; } = width;
    public double Height { get; } = height;
    public double ColumnWidth => Math.Max(0, Math.Min(Width - 48, Column));
    public double Left => (Width - ColumnWidth) / 2;

    /// <summary>Lado da capa com o player aberto.</summary>
    public double Cover => Math.Clamp(Math.Min(ColumnWidth - 24, Height - Header - Below), 72, 340);

    /// <summary>Quanto o player sobe, do pequeno ao aberto.</summary>
    public double Travel => Math.Max(1, Height - Bar - Margin);

    // A sobra de altura vai metade para cima e metade para baixo da capa.
    private double CoverTop => Header + (Math.Max(0, Height - Header - Below - Cover) / 2);
    private double TitleTop => Height - Below + 18;
    private double WaveSpot => TitleTop + TitleLine + ArtistLine + 10;
    private double PlayTop => Height - 20 - PlaySize;
    private double MiniTop => (Bar - ((MiniTitle + MiniArtist) * 1.35 * textScale)) / 2;

    public Spot CoverAt(double open) => new Spot(Margin + 10, (Bar - MiniCover) / 2, MiniCover / Cover).Toward(new((Width - Cover) / 2, CoverTop, 1), open);
    public Spot TitleAt(double open) => new Spot(Margin + 10 + MiniCover + 12, MiniTop, MiniTitle / TitleSize).Toward(new(Left, TitleTop, 1), open);
    public Spot ArtistAt(double open) => new Spot(Margin + 10 + MiniCover + 12, MiniTop + (MiniTitle * 1.35 * textScale), MiniArtist / ArtistSize).Toward(new(Left, TitleTop + TitleLine, 1), open);
    public Spot PlayAt(double open) => new Spot(Width - Margin - 96, (Bar - 44) / 2, 44 / PlaySize).Toward(new((Width - PlaySize) / 2, PlayTop, 1), open);
    public Spot NextAt(double open) => new Spot(Width - Margin - 50, (Bar - 44) / 2, 44 / SideSize).Toward(new((Width / 2) + (PlaySize / 2) + 24, PlayTop + ((PlaySize - SideSize) / 2), 1), open);
    public Spot PreviousAt => new((Width / 2) - (PlaySize / 2) - 24 - SideSize, PlayTop + ((PlaySize - SideSize) / 2), 1);
    public Spot WaveAt => new(Left, WaveSpot, 1);
    public Spot TimesAt => new(Left, WaveSpot + WaveHeight, 1);

    /// <summary>Largura que o texto pode ter no player pequeno, até os botões, na escala da letra grande.</summary>
    public double MiniTextWidth => Math.Max(0, PlayAt(0).X - TitleAt(0).X - 6) / TitleAt(0).Scale;

    /// <summary>Uma peça que só existe de um lado aparece ou some num trecho do caminho.</summary>
    public static double Fade(double open, double from, double to) => Math.Clamp((open - from) / (to - from), 0, 1);

    /// <summary>Os lados trocam de faixa; para cima abre; para baixo recolhe e, se já está pequeno, fecha.</summary>
    /// <param name="moved">Quanto o dedo andou; positivo para a direita ou para baixo.</param>
    /// <param name="velocity">Na mesma direção, em pontos por segundo.</param>
    public SheetAction Release(bool sideways, bool isOpen, double open, double moved, double velocity)
    {
        var fast = Math.Abs(velocity) >= DrawerMath.Fling;
        if (sideways)
        {
            // Um gesto rápido para o lado contrário do arrasto é desistência.
            if (fast ? velocity * moved <= 0 : Math.Abs(moved) < Width * 0.3) return SheetAction.None;
            return moved < 0 ? SheetAction.Next : SheetAction.Previous;
        }
        if (!isOpen && moved > 0) return moved > Bar * 0.45 || (fast && velocity > 0) ? SheetAction.Dismiss : SheetAction.None;
        var opens = DrawerMath.Settles(open, -velocity);
        return opens == isOpen ? SheetAction.None : opens ? SheetAction.Open : SheetAction.Close;
    }
}
// /snippet:control.playersheet
