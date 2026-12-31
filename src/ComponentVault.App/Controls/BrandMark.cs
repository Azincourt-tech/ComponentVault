using ComponentVault.Lib.Theming;
using Microsoft.Maui.Graphics;

namespace ComponentVault.App.Controls;

/// <summary>
/// As quatro camadas do ícone do app, sem o fundo: na barra de título, elas ficam direto sobre o painel. O traço que
/// separa uma da outra é da cor do que está atrás.
/// </summary>
public sealed class BrandMark : GraphicsView, IDrawable
{
    // O mesmo desenho de Resources/AppIcon/appiconfg.svg, de baixo para cima; de uma camada para a outra, só a altura muda.
    private const string Layer = "M228 108 L326 160 Q334 164 326 168 L236 216 Q228 220 220 216 L130 168 Q122 164 130 160 Z";
    private const float Step = 44;
    private static readonly string[] s_tiers = ["TierStyled", "TierLibrary", "TierCustom", "TierBase"];
    private static readonly RectF s_bounds = new(117, 100, 222, 256);

    /// <summary>A altura na barra de título.</summary>
    public const double Small = 26;

    private string _behind = "PanelFill";
    private double _markSize = Small;

    public BrandMark()
    {
        Drawable = this;
        InputTransparent = true;
        SemanticProperties.SetDescription(this, "Component Gallery");
        ThemeColors.PaletteChanged += (_, _) => Invalidate(); // fica na janela o app inteiro
    }

    /// <summary>Chave da cor que está atrás do desenho.</summary>
    public string Behind
    {
        get => _behind;
        set
        {
            if (_behind == value) return;
            _behind = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Altura do desenho, no meio da área. Ele é refeito a cada tamanho, e não ampliado: assim fica nítido enquanto cresce.
    /// </summary>
    public double MarkSize
    {
        get => _markSize;
        set
        {
            if (_markSize == value) return;
            _markSize = value;
            Invalidate();
        }
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        var scale = (float)MarkSize / s_bounds.Height;
        canvas.Translate(area.Center.X - s_bounds.Center.X * scale, area.Center.Y - s_bounds.Center.Y * scale);
        canvas.Scale(scale, scale);
        canvas.StrokeColor = ThemeColors.Resolve(Behind, Colors.White);
        canvas.StrokeSize = 14;
        canvas.StrokeLineJoin = LineJoin.Round;
        for (var i = s_tiers.Length - 1; i >= 0; i--)
        {
            var path = new PathBuilder().BuildPath(Layer);
            path.Move(0, Step * i);
            canvas.FillColor = ThemeColors.Resolve(s_tiers[i], Colors.Gray);
            canvas.FillPath(path);
            canvas.DrawPath(path);
        }
    }
}
