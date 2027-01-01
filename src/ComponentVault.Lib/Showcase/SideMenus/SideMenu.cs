using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.SideMenus;

/// <summary>Como o menu entra em cena.</summary>
public enum MenuLook
{
    /// <summary>Um painel desliza por cima do conteúdo, que escurece.</summary>
    Over,

    /// <summary>Igual, com a borda que estica na altura do dedo.</summary>
    Liquid,

    /// <summary>O menu fica atrás, e o conteúdo encolhe e sai para o lado.</summary>
    Shrink,
}

public enum MenuSide { Left, Right }

// snippet:control.sidemenu
/// <summary>
/// Menu lateral que segue o dedo. Arrastar para o lado abre e fecha de onde o dedo estiver, tocar no conteúdo
/// escurecido fecha, e <see cref="IsOpen"/> faz o mesmo pelo código. Sem <see cref="Shape"/>, a largura decide se ele
/// é gaveta, faixa de ícones ou painel fixo.
/// </summary>
[ContentProperty(nameof(Body))]
public class SideMenu : DragSurface, IDrawable
{
    public static readonly BindableProperty BodyProperty = BindableProperty.Create(
        nameof(Body), typeof(View), typeof(SideMenu), propertyChanged: (b, _, view) => ((SideMenu)b)._body.Content = (View?)view);

    public static readonly BindableProperty MenuProperty = BindableProperty.Create(
        nameof(Menu), typeof(View), typeof(SideMenu), propertyChanged: (b, _, view) => ((SideMenu)b)._menu.Content = (View?)view);

    public static readonly BindableProperty IsOpenProperty = BindableProperty.Create(
        nameof(IsOpen), typeof(bool), typeof(SideMenu), false, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((SideMenu)b).OnIsOpenChanged());

    public static readonly BindableProperty LookProperty = BindableProperty.Create(
        nameof(Look), typeof(MenuLook), typeof(SideMenu), MenuLook.Over, propertyChanged: (b, _, _) => ((SideMenu)b).Dress());

    public static readonly BindableProperty SideProperty = BindableProperty.Create(
        nameof(Side), typeof(MenuSide), typeof(SideMenu), MenuSide.Left, propertyChanged: (b, _, _) => ((SideMenu)b).Dress());

    public static readonly BindableProperty ShapeProperty = BindableProperty.Create(
        nameof(Shape), typeof(MenuShape?), typeof(SideMenu), MenuShape.Drawer, propertyChanged: (b, _, _) => ((SideMenu)b).Replan());

    public static readonly BindableProperty IsPinnedProperty = BindableProperty.Create(
        nameof(IsPinned), typeof(bool?), typeof(SideMenu), null, propertyChanged: (b, _, _) => ((SideMenu)b).Replan());

    public static readonly BindableProperty PanelWidthProperty = BindableProperty.Create(
        nameof(PanelWidth), typeof(double), typeof(SideMenu), MenuPlan.PanelWidth, propertyChanged: (b, _, _) => ((SideMenu)b).Replan());

    /// <summary>De quão longe da borda o dedo pode começar. No Android, os primeiros 24 a 40 são do gesto de voltar.</summary>
    public static readonly BindableProperty EdgeProperty = BindableProperty.Create(nameof(Edge), typeof(double), typeof(SideMenu), 72d);

    private const string MoveAnimation = "SideMenuMove";
    private const string WobbleAnimation = "SideMenuWobble";
    private const double Spare = 0.06;   // o que o painel tem além da largura, para ceder sem abrir uma fresta
    private const double LiquidRoom = 80; // espaço para a gota passar da borda
    private const float Corner = 20;

    private readonly ContentView _body = new();
    private readonly ContentView _menu = new();
    private readonly BoxView _scrim = new() { Color = Colors.Black, Opacity = 0, InputTransparent = true };
    private readonly Border _frame; // o conteúdo e o escuro por cima dele, que andam juntos
    private readonly Border _ghost; // no Shrink, o segundo cartão atrás do conteúdo
    private readonly Border _panel;
    private readonly GraphicsView _liquid = new() { InputTransparent = true, BackgroundColor = Colors.Transparent, IsVisible = false };
    private MenuPlan _plan;
    private double _open;
    private double _from;
    private double _startY;
    private double _fingerY = double.NaN;
    private double _wobble;
    private bool _settling;
    private bool _covers; // aberto por cima do conteúdo

    public SideMenu()
    {
        IsClippedToBounds = true;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None); // o menu vai até o fim da tela; o conteúdo dele é que desvia das barras
        _liquid.Drawable = this;
        _frame = new Border { StrokeThickness = 0, Padding = 0, Content = new Grid { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), Children = { _body, _scrim } } };
        _ghost = new Border { StrokeThickness = 0, IsVisible = false, InputTransparent = true, BackgroundColor = Colors.White, StrokeShape = new RoundRectangle { CornerRadius = Corner } };
        _panel = new Border { Padding = 0, Content = _menu, IsVisible = false };
        Children.Add(_ghost);
        Children.Add(_frame);
        Children.Add(_liquid);
        Children.Add(_panel);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => IsOpen = false;
        _scrim.GestureRecognizers.Add(tap);
        SemanticProperties.SetDescription(_scrim, "Fechar o menu");

        Dress();
        SizeChanged += (_, _) => Replan();
        Loaded += (_, _) => { ThemeColors.PaletteChanged += OnPaletteChanged; _liquid.Invalidate(); };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    /// <summary>O quanto está aberto, de 0 a 1, a cada passo do dedo ou da animação.</summary>
    public event EventHandler<double>? Moved;

    /// <summary>A largura, ou a pessoa, trocou a forma do menu.</summary>
    public event EventHandler<MenuShape>? ShapeChanged;

    public View? Body { get => (View?)GetValue(BodyProperty); set => SetValue(BodyProperty, value); }
    public View? Menu { get => (View?)GetValue(MenuProperty); set => SetValue(MenuProperty, value); }
    public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public MenuLook Look { get => (MenuLook)GetValue(LookProperty); set => SetValue(LookProperty, value); }
    public MenuSide Side { get => (MenuSide)GetValue(SideProperty); set => SetValue(SideProperty, value); }
    public double PanelWidth { get => (double)GetValue(PanelWidthProperty); set => SetValue(PanelWidthProperty, value); }
    public double Edge { get => (double)GetValue(EdgeProperty); set => SetValue(EdgeProperty, value); }

    /// <summary>A forma do menu. Nulo: a largura decide.</summary>
    public MenuShape? Shape { get => (MenuShape?)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    /// <summary>Se a pessoa fixou ou soltou o menu. Só vale quando a largura decide, e enquanto couber.</summary>
    public bool? IsPinned { get => (bool?)GetValue(IsPinnedProperty); set => SetValue(IsPinnedProperty, value); }

    public MenuShape CurrentShape => _plan.Shape;

    /// <summary>O quanto está aberto agora, de 0 a 1.</summary>
    public double Openness => _open;

    private int Direction => Side == MenuSide.Left ? 1 : -1;

    // ----- Forma -----

    private void Replan()
    {
        if (Width <= 0) return;
        var before = _plan;
        _plan = Shape is { } shape ? MenuPlan.For(Width, shape, PanelWidth) : MenuPlan.For(Width, MenuPlan.For(Width, IsPinned).Shape, PanelWidth);
        this.AbortAnimation(MoveAnimation);
        var changed = before.Panel > 0 && before.Shape != _plan.Shape;
        if (changed) SetOpenQuietly(false); // a gaveta aberta não vira um painel fixo aberto por cima
        Dress();
        if (before.Panel <= 0 || changed) ShapeChanged?.Invoke(this, _plan.Shape);
    }

    // O que muda com a forma, o lado e a aparência, e não com a abertura.
    private void Dress()
    {
        var edge = Side == MenuSide.Left ? LayoutOptions.Start : LayoutOptions.End;
        var behind = Look == MenuLook.Shrink;
        var liquid = Look == MenuLook.Liquid && _plan.Shape == MenuShape.Drawer;
        var floating = _plan.Shape == MenuShape.Drawer && !behind && !liquid;

        _ghost.ZIndex = 0;
        _panel.ZIndex = behind ? 0 : 3;
        _frame.ZIndex = 1;
        _liquid.ZIndex = 2;

        _panel.HorizontalOptions = _liquid.HorizontalOptions = _menu.HorizontalOptions = edge;
        _panel.StrokeThickness = behind || liquid ? 0 : 1;
        _panel.StrokeShape = new RoundRectangle { CornerRadius = !floating ? 0 : Side == MenuSide.Left ? new CornerRadius(0, Corner, 0, Corner) : new CornerRadius(Corner, 0, Corner, 0) };
        _panel.SetThemeBrush(Border.StrokeProperty, "Hairline");
        if (behind || liquid) { _panel.RemoveDynamicResource(BackgroundColorProperty); _panel.BackgroundColor = Colors.Transparent; }
        else _panel.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        Round(behind && IsOpen);

        var spare = floating ? _plan.Panel * Spare : 0;
        _panel.WidthRequest = _plan.Panel + spare;
        _menu.WidthRequest = _plan.Panel;
        _menu.Margin = Side == MenuSide.Left ? new Thickness(spare, 0, 0, 0) : new Thickness(0, 0, spare, 0);
        _liquid.WidthRequest = _plan.Panel + LiquidRoom;
        _frame.Margin = Side == MenuSide.Left ? new Thickness(_plan.Inset, 0, 0, 0) : new Thickness(0, 0, _plan.Inset, 0);
        if (Width > 0) Place(IsOpen ? 1 : 0);
    }

    // ----- Abertura -----

    private void OnIsOpenChanged()
    {
        if (!_settling) GoTo(IsOpen, 0);
    }

    private void SetOpenQuietly(bool value)
    {
        _settling = true;
        IsOpen = value;
        _settling = false;
        _open = value ? 1 : 0;
    }

    private void GoTo(bool opens, double velocity)
    {
        this.AbortAnimation(MoveAnimation);
        this.AbortAnimation(WobbleAnimation);
        _wobble = 0;
        if (Width <= 0 || _plan.Shape == MenuShape.Fixed) return; // ainda sem tamanho: o Replan põe no lugar

        var target = opens ? 1d : 0;
        if (ReducedMotion.IsOn) { Place(target); Arrive(opens); return; }
        this.Animate(MoveAnimation, Place, _open, target, length: DrawerMath.Remaining(_open, opens, velocity, _plan.Panel), easing: Easing.CubicOut,
            finished: (_, canceled) => { if (!canceled) Arrive(opens); });
    }

    private void Arrive(bool opened)
    {
        SemanticScreenReader.Announce(opened ? "Menu aberto" : "Menu fechado");
        if (!opened) _fingerY = double.NaN;
        if (Look != MenuLook.Liquid || !opened || ReducedMotion.IsOn) return;
        new Animation(t => { _wobble = LiquidEdge.Wobble(t); _liquid.Invalidate(); }).Commit(this, WobbleAnimation, length: 480);
    }

    // Tudo o que se mexe sai daqui, do mesmo número: por isso o arrasto e a animação não se desencontram.
    private void Place(double open)
    {
        _open = open;
        var shut = open <= 0 && _plan.Shape == MenuShape.Drawer;
        var inside = Math.Clamp(open, 0, 1);
        if (_panel.IsVisible == shut) _panel.IsVisible = !shut;
        var isLiquid = Look == MenuLook.Liquid && _plan.Shape == MenuShape.Drawer;
        if (_liquid.IsVisible != (isLiquid && !shut)) _liquid.IsVisible = isLiquid && !shut;

        switch (_plan.Shape)
        {
            case MenuShape.Fixed:
                _panel.TranslationX = 0;
                inside = 0;
                break;
            case MenuShape.Rail:
                _panel.TranslationX = 0;
                _panel.WidthRequest = _plan.Visible(open);
                break;
            case MenuShape.Drawer when Look == MenuLook.Shrink:
                PlaceBehind(open);
                break;
            default:
                _panel.TranslationX = Direction * ((_plan.Panel * open) - _panel.WidthRequest);
                if (isLiquid) { Cascade(inside); _liquid.Invalidate(); }
                break;
        }

        KeepClicks();
        // Nesta ordem: no Android, mudar InputTransparent troca a view por baixo, e a opacidade posta antes se perderia.
        _scrim.InputTransparent = inside < 0.5;
        _scrim.Opacity = (Look == MenuLook.Shrink ? 0 : 0.45) * inside;
        // O escuro invisível de um menu fechado segurava o dedo de quem explora a tela pelo toque.
        if (Accessible.IsReaderOn) _scrim.IsVisible = inside > 0;
        var covers = inside >= 0.5;
        if (covers && !_covers) Accessible.StepInto(_panel);
        AutomationProperties.SetExcludedWithChildren(_body, covers);
        if (!covers && _covers) Accessible.StepOut(_panel);
        _covers = covers;
        AutomationProperties.SetIsInAccessibleTree(_scrim, inside >= 0.5); // fechado, não há o que fechar
        Moved?.Invoke(this, _plan.Shape == MenuShape.Fixed ? 1 : open);
    }

    // No Windows, a moldura só esconde o que passa dela, e o clique ainda chega lá: na faixa de ícones, o resto do menu,
    // invisível, ficava com o clique dos botões do conteúdo. O recorte nativo vale também para o mouse.
    private void KeepClicks()
    {
#if WINDOWS
        if (_panel.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement native) return;
        if (_plan.Shape != MenuShape.Rail) { native.Clip = null; return; }
        native.Clip ??= new Microsoft.UI.Xaml.Media.RectangleGeometry();
        native.Clip.Rect = new Windows.Foundation.Rect(0, 0, _panel.WidthRequest, Math.Max(0, Height));
#endif
    }

    // Fechado, o conteúdo ocupa tudo e não tem canto: se tivesse, o fundo apareceria nas quatro pontas.
    private void Round(bool on)
    {
        if (_frame.StrokeShape is RoundRectangle { CornerRadius.TopLeft: var now } && now > 0 == on) return;
        _frame.StrokeShape = new RoundRectangle { CornerRadius = on ? Corner : 0 };
    }

    private void PlaceBehind(double open)
    {
        Round(open > 0);
        _panel.TranslationX = 0;
        Follow(_frame, open, 0.16, 1);
        Follow(_ghost, open, 0.26, 0.93);
        _ghost.IsVisible = open > 0;
        _ghost.Opacity = 0.28 * Math.Clamp(open, 0, 1);
        Cascade(Math.Clamp(open, 0, 1));

        // Encolhe em volta do meio e anda até a borda de dentro encostar no fim do menu.
        void Follow(View card, double amount, double shrink, double reach)
        {
            card.Scale = 1 - (shrink * amount);
            card.TranslationX = Direction * ((_plan.Panel * reach * amount) - (Width * (1 - card.Scale) / 2));
        }
    }

    private void Cascade(double open)
    {
        if (Menu is not Layout rows) return;
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i] is not View row) continue;
            var arrived = ReducedMotion.IsOn ? 1 : DrawerMath.Arrival(open, i);
            row.Opacity = arrived;
            row.TranslationX = -Direction * 36 * (1 - arrived);
        }
    }

    // ----- Dedo -----

    protected override bool Takes(Point start, double dx, double dy)
    {
        if (_plan.Shape == MenuShape.Fixed) return false;
        var fromEdge = Side == MenuSide.Left ? start.X : Width - start.X;
        return DrawerMath.Takes(IsOpen, fromEdge, _plan.Inset + Edge, Direction * dx, dy);
    }

    protected override void OnDragStarted(Point start)
    {
        this.AbortAnimation(MoveAnimation);
        this.AbortAnimation(WobbleAnimation);
        (_from, _startY, _fingerY, _wobble) = (Math.Clamp(_open, 0, 1), start.Y, start.Y, 0);
    }

    protected override void OnDragged(double dx, double dy)
    {
        _fingerY = _startY + dy;
        Place(DrawerMath.Follow(_from, Direction * dx, _plan.Panel - _plan.Inset));
    }

    protected override void OnDragEnded(Point moved, Point velocity)
    {
        var toOpen = Direction * velocity.X;
        var opens = DrawerMath.Settles(_open, toOpen);
        if (opens != IsOpen) Haptics.Tick();
        _settling = true;
        IsOpen = opens;
        _settling = false;
        GoTo(opens, toOpen);
    }

    // ----- Borda líquida -----

    void IDrawable.Draw(ICanvas canvas, RectF area)
    {
        var edge = _plan.Panel * _open;
        var bulge = LiquidEdge.Bulge(_open, _plan.Panel) + _wobble;
        var p = LiquidEdge.Points(edge, bulge, double.IsNaN(_fingerY) ? area.Height / 2 : _fingerY, area.Height);
        PointF At(int i) => new(Side == MenuSide.Left ? (float)p[i].X : area.Width - (float)p[i].X, (float)p[i].Y);
        var wall = Side == MenuSide.Left ? 0 : area.Width;

        var path = new PathF();
        path.MoveTo(wall, 0);
        path.LineTo(At(0).X, 0);
        path.LineTo(At(0));
        path.CurveTo(At(1), At(2), At(3));
        path.CurveTo(At(4), At(5), At(6));
        path.LineTo(At(6).X, area.Height);
        path.LineTo(wall, area.Height);
        path.Close();
        canvas.FillColor = ThemeColors.Resolve("SurfaceOpaque", Colors.White);
        canvas.FillPath(path);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => _liquid.Invalidate();
}
// /snippet:control.sidemenu
