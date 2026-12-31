#if WINDOWS
using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Composition;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WinControls = Microsoft.UI.Xaml.Controls;

namespace ComponentVault.Lib.Theming;

public static partial class PointerCue
{
    private static readonly TimeSpan s_in = TimeSpan.FromMilliseconds(140);
    private static readonly TimeSpan s_out = TimeSpan.FromMilliseconds(220);
    private static readonly DependencyProperty s_owner = DependencyProperty.RegisterAttached("PointerCueOwner", typeof(object), typeof(PointerCue), null);
    private static InputCursor? s_hand;

    static partial void RegisterPlatform()
    {
        ButtonHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, button) => Native(handler.PlatformView, button));
        ImageButtonHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, button) => Native(handler.PlatformView, button));
        CheckBoxHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, box) => Native(handler.PlatformView, box));
        RadioButtonHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, radio) => Native(handler.PlatformView, radio));
        SwitchHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, toggle) => Native(handler.PlatformView, toggle));
        PickerHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, picker) => Native(handler.PlatformView, picker));
        DatePickerHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, picker) => Native(handler.PlatformView, picker));
        TimePickerHandler.Mapper.AppendToMapping(nameof(PointerCue), (handler, picker) => Native(handler.PlatformView, picker));
        ViewHandler.ViewMapper.AppendToMapping(nameof(PointerCue), (handler, view) =>
        {
            if (IsClickable(view.GetType())) Native(handler.PlatformView, view);
            else if (view is VisualElement element && GetIsClickable(element) && handler.PlatformView is FrameworkElement native) Attach(native, element, glows: true);
        });
    }

    // Já tem o próprio destaque: só a mãozinha e, onde a cor muda de uma vez, uma transição.
    private static void Native(object? platform, IView view)
    {
        if (platform is FrameworkElement native && view is VisualElement element) Attach(native, element, glows: false);
    }

    /// <param name="glows">O elemento não tem um destaque próprio e ganha o da casa.</param>
    internal static void Attach(FrameworkElement view, VisualElement element, bool glows)
    {
        if (view.GetValue(s_owner) is not null) return;
        view.SetValue(s_owner, new object());
        // Só na tela dá para saber se está dentro de um exemplo cru, e o molde dos botões já existe.
        if (view.IsLoaded) Settle(view, element, glows);
        else view.Loaded += OnLoaded;

        void OnLoaded(object sender, RoutedEventArgs e)
        {
            view.Loaded -= OnLoaded;
            Settle(view, element, glows);
        }
    }

    private static void Settle(FrameworkElement view, VisualElement element, bool glows)
    {
        if (IsInRaw(element)) return;
        ShowHand(view, element);
        element.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(VisualElement.IsEnabled)) ShowHand(view, element);
        };
        if (ReducedMotion.IsOn && !glows) return;
        if (Reacts(element)) Soften(view);
        // Um desenho próprio (um interruptor, uma estrela) não é um retângulo, e um texto solto ficaria apertado nele.
        else if (glows && element is not GraphicsView && (element is not Label || Accessible.GetRole(element) == TouchRole.Tab)) _ = new Glow(view, element);
    }

    private static void ShowHand(UIElement view, VisualElement element) =>
        SetCursor(view, element.IsEnabled ? s_hand ??= InputSystemCursor.Create(InputSystemCursorShape.Hand) : null);

    // É protegida no WinUI, para quem deriva do elemento; daqui não há outro caminho.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_ProtectedCursor")]
    private static extern void SetCursor(UIElement view, InputCursor? cursor);

    /// <summary>O estilo dele já diz como fica com o mouse em cima.</summary>
    private static bool Reacts(VisualElement element) =>
        element is Microsoft.Maui.Controls.Button || Microsoft.Maui.Controls.VisualStateManager.HasVisualStateGroups(element)
            && Microsoft.Maui.Controls.VisualStateManager.GetVisualStateGroups(element).Any(g => g.States.Any(s => s.Name == "PointerOver"));

    // O fundo passa de uma cor à outra em vez de trocar de uma vez.
    private static void Soften(FrameworkElement view)
    {
        if (ReducedMotion.IsOn) return;
        var fade = new BrushTransition { Duration = s_in };
        if (view is WinControls.Button button && VisualTreeHelper.GetChildrenCount(button) > 0 && VisualTreeHelper.GetChild(button, 0) is WinControls.ContentPresenter face) face.BackgroundTransition = fade;
        else if (view is WinControls.Panel panel) panel.BackgroundTransition = fade;
    }

    /// <summary>
    /// Um véu da cor da tinta por cima do elemento, com o contorno dele: clareia nos temas escuros e escurece no Claro. É uma
    /// camada só de desenho, fora do layout, e quem a anima é a placa de vídeo.
    /// </summary>
    private sealed class Glow
    {
        private readonly FrameworkElement _view;
        private readonly VisualElement _element;
        private ShapeVisual? _veil;
        private CompositionRoundedRectangleGeometry? _shape;
        private CompositionColorBrush? _ink;

        public Glow(FrameworkElement view, VisualElement element)
        {
            (_view, _element) = (view, element);
            // Só com o mouse: no toque, o dedo cobre o elemento, e o destaque ficaria depois que ele sai.
            view.PointerEntered += (_, e) => { if (IsMouse(e)) Show(0.6f, s_in); };
            view.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, e) => { if (IsMouse(e)) Show(1, TimeSpan.FromMilliseconds(80)); }), handledEventsToo: true);
            view.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, e) => { if (IsMouse(e)) Show(0.6f, s_in); }), handledEventsToo: true);
            view.PointerExited += (_, _) => Hide();
            view.PointerCanceled += (_, _) => Hide();
            view.Unloaded += (_, _) => Hide(now: true);
        }

        private static bool IsMouse(PointerRoutedEventArgs e) => e.Pointer.PointerDeviceType is PointerDeviceType.Mouse or PointerDeviceType.Touchpad;

        private void Show(float strength, TimeSpan time)
        {
            if (!_element.IsEnabled || SurfaceOf(_view, _element) is not { } surface) return;
            var (face, radius) = surface;
            if (_veil is null)
            {
                var compositor = ElementCompositionPreview.GetElementVisual(face).Compositor;
                (_veil, _shape, _ink) = (compositor.CreateShapeVisual(), compositor.CreateRoundedRectangleGeometry(), compositor.CreateColorBrush());
                var sprite = compositor.CreateSpriteShape(_shape);
                sprite.FillBrush = _ink;
                _veil.Shapes.Add(sprite);
                _veil.Opacity = 0;
                ElementCompositionPreview.SetElementChildVisual(face, _veil);
            }
            // O tamanho e o tema podem ter mudado desde a última vez.
            _veil.Size = _shape!.Size = face.ActualSize;
            _shape.CornerRadius = new Vector2(Math.Min(radius, Math.Min(face.ActualSize.X, face.ActualSize.Y) / 2));
            _ink!.Color = Microsoft.Maui.Platform.ColorExtensions.ToWindowsColor(ThemeColors.Resolve("Ink", Colors.Gray).WithAlpha(0.12f));
            Fade(strength, time);
        }

        private void Hide(bool now = false)
        {
            if (_veil is not null) Fade(0, now ? TimeSpan.Zero : s_out);
        }

        private void Fade(float to, TimeSpan time)
        {
            if (ReducedMotion.IsOn || time == TimeSpan.Zero)
            {
                _veil!.StopAnimation(nameof(Visual.Opacity));
                _veil.Opacity = to;
                return;
            }
            var ease = _veil!.Compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0), new Vector2(0, 1));
            var move = _veil.Compositor.CreateScalarKeyFrameAnimation();
            move.InsertKeyFrame(1, to, ease);
            move.Duration = time;
            _veil.StartAnimation(nameof(Visual.Opacity), move);

            if (!GetLifts(_element)) return;
            // O deslocamento do MAUI é outro: os dois se somam, e um não apaga o outro.
            ElementCompositionPreview.SetIsTranslationEnabled(_view, true);
            var rise = _veil.Compositor.CreateScalarKeyFrameAnimation();
            rise.InsertKeyFrame(1, to > 0 ? -2 : 0, ease);
            rise.Duration = time;
            ElementCompositionPreview.GetElementVisual(_view).StartAnimation("Translation.Y", rise);
        }
    }

    // O desenho que a pessoa vê nem sempre é o elemento que recebe o clique: um filtro de 44 de altura tem uma pílula de 36
    // dentro. E uma foto ou um fundo que ocupa quase a janela toda não é um botão.
    private static (FrameworkElement Face, float Radius)? SurfaceOf(FrameworkElement view, VisualElement element)
    {
        if (view.ActualWidth <= 0 || view.ActualHeight <= 0) return null;
        if (view.XamlRoot is { } root && view.ActualWidth * view.ActualHeight > root.Size.Width * root.Size.Height * 0.4) return null;
        if (GetRadius(element) is >= 0 and var chosen) return (view, (float)chosen);
        if (RadiusOf(element) is { } own) return (view, own);

        var area = element.Width * element.Height;
        foreach (var border in element.GetVisualTreeDescendants().OfType<Border>())
        {
            if (border.IsVisible && border.Width * border.Height >= area * 0.55 && border.Handler?.PlatformView is FrameworkElement face && RadiusOf(border) is { } radius) return (face, radius);
        }
        return (view, 10);
    }

    private static float? RadiusOf(VisualElement element) => element is not Border border ? null : border.StrokeShape switch
    {
        RoundRectangle round => (float)round.CornerRadius.TopLeft,
        Ellipse => float.MaxValue,
        _ => 0,
    };
}
#endif
