using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.menuglyph
/// <summary>
/// As três linhas do menu, que viram um X conforme ele abre. Como <see cref="Progress"/> vem do dedo, o ícone para no
/// meio do caminho se o dedo parar.
/// </summary>
public class MenuGlyph : GraphicsView, IDrawable
{
    private double _progress;

    public MenuGlyph()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        (WidthRequest, HeightRequest) = (44, 44);
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Tapped?.Invoke(this, EventArgs.Empty);
        GestureRecognizers.Add(tap);
        SemanticProperties.SetDescription(this, "Abrir o menu");
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public event EventHandler? Tapped;

    /// <summary>De 0 (três linhas) a 1 (X).</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            value = Math.Clamp(value, 0, 1);
            if (Math.Abs(value - _progress) < 0.001) return;
            if (value >= 0.5 != _progress >= 0.5) SemanticProperties.SetDescription(this, value >= 0.5 ? "Fechar o menu" : "Abrir o menu");
            _progress = value;
            Invalidate();
        }
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        const float half = 9, gap = 6;
        var t = (float)_progress;
        canvas.Translate(area.Center.X, area.Center.Y);
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeSize = 2;
        canvas.StrokeColor = ThemeColors.Resolve("Ink", Colors.Black);

        canvas.SaveState();
        canvas.Translate(0, -gap * (1 - t));
        canvas.Rotate(45 * t);
        canvas.DrawLine(-half, 0, half, 0);
        canvas.RestoreState();

        // A de baixo é mais curta enquanto é linha, e cresce para fechar o X.
        canvas.SaveState();
        canvas.Translate(0, gap * (1 - t));
        canvas.Rotate(-45 * t);
        canvas.DrawLine(-half, 0, half - (6 * (1 - t)), 0);
        canvas.RestoreState();

        canvas.Alpha = Math.Max(0, 1 - (t * 2));
        canvas.DrawLine(-half, 0, half * (1 - t), 0);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.menuglyph
