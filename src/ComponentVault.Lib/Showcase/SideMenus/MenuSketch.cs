using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.SideMenus;

/// <summary>Miniatura de uma tela com o menu, para escolher o modo pelo desenho.</summary>
public class MenuSketch : GraphicsView, IDrawable
{
    public static readonly BindableProperty ShapeProperty = BindableProperty.Create(
        nameof(Shape), typeof(MenuShape), typeof(MenuSketch), MenuShape.Drawer, propertyChanged: (b, _, _) => ((MenuSketch)b).Invalidate());

    public MenuSketch()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        HeightRequest = 104;
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    public MenuShape Shape { get => (MenuShape)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    public void Draw(ICanvas canvas, RectF area)
    {
        var line = ThemeColors.Resolve("HairlineStrong", Colors.Gray);
        var width = Shape == MenuShape.Drawer ? Math.Min(area.Width - 2, 62) : Math.Min(area.Width - 2, 150);
        var screen = new RectF(area.Center.X - (width / 2), 1, width, area.Height - 2);
        var menu = Shape switch { MenuShape.Drawer => width * 0.68f, MenuShape.Rail => 20, _ => width * 0.36f };

        canvas.SaveState();
        var outline = new PathF();
        outline.AppendRoundedRectangle(screen, 9);
        canvas.ClipPath(outline);
        canvas.FillColor = ThemeColors.Resolve("Ground", Colors.White);
        canvas.FillRectangle(screen);
        canvas.FillColor = line;
        var from = Shape == MenuShape.Drawer ? screen.X + 8 : screen.X + menu + 10;
        for (var y = screen.Y + 16; y < screen.Bottom - 8; y += 16) canvas.FillRoundedRectangle(from, y, screen.Right - from - 10, 6, 3);
        if (Shape == MenuShape.Drawer) { canvas.FillColor = Colors.Black.WithAlpha(0.45f); canvas.FillRectangle(screen); }

        canvas.FillColor = ThemeColors.Resolve("SurfaceAlt", Colors.LightGray);
        canvas.FillRectangle(screen.X, screen.Y, menu, screen.Height);
        for (var i = 0; i < 4; i++)
        {
            canvas.FillColor = i == 0 ? ThemeColors.Resolve("AccentText", Colors.OrangeRed) : ThemeColors.Resolve("InkTertiary", Colors.Gray);
            var y = screen.Y + 18 + (i * 18);
            if (Shape == MenuShape.Rail) canvas.FillCircle(screen.X + (menu / 2), y + 3, 4);
            else canvas.FillRoundedRectangle(screen.X + 8, y, menu - 16 - (i % 2 * 6), 6, 3);
        }
        canvas.RestoreState();
        canvas.StrokeColor = line;
        canvas.StrokeSize = 1.5f;
        canvas.DrawRoundedRectangle(screen, 9);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
