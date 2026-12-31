using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.MediaCarousels;

// snippet:control.storyview
/// <summary>
/// Stories: um slide por vez, que passa sozinho. Tocar no lado direito avança, no esquerdo volta;
/// segurar pausa e esconde o texto para ver a foto; deslizar para os lados também troca. A foto
/// aproxima devagar enquanto o traço enche, e para junto com ele.
/// </summary>
public class StoryView : ContentView
{
    private const double SwipeDistance = 40;
    private const double TapSlop = 12;
    private static readonly TimeSpan HoldDelay = TimeSpan.FromMilliseconds(220);

    private readonly StoryProgress _progress = new() { Margin = new Thickness(14, 14, 14, 0), VerticalOptions = LayoutOptions.Start };
    private readonly Grid _photos = [];
    private readonly Grid _overlay;
    private readonly VerticalStackLayout _caption;
    private readonly Label _title = new() { TextColor = Colors.White, FontFamily = "JakartaSemiBold", FontSize = 19 };
    private readonly Label _text = new() { TextColor = Colors.White, FontFamily = "JakartaRegular", Opacity = 0.86, FontSize = 14 };
    private IReadOnlyList<MediaSlide> _slides = [];
    private IDispatcherTimer? _holdTimer;
    private PointF _start;
    private PointF _last;
    private bool _pressed;
    private bool _held;
    private bool _paused;

    public StoryView()
    {
        // Um degradê embaixo do texto e outro, leve, atrás dos traços: os dois ficam legíveis em qualquer foto.
        _caption = new VerticalStackLayout { Spacing = 4, Children = { _title, _text } };
        _overlay = new Grid
        {
            InputTransparent = true,
            Children =
            {
                Shade(top: true),
                Shade(top: false),
                _progress,
            },
        };
        _overlay.Add(new Grid { Padding = new Thickness(18, 0, 18, 18), VerticalOptions = LayoutOptions.End, Children = { _caption } });

        // Uma GraphicsView vazia recebe o dedo: ela avisa o começo, o movimento, o fim e o cancelamento
        // (quando a página toma o gesto para rolar), o que o toque comum não faz.
        var touch = new GraphicsView { BackgroundColor = Colors.Transparent };
        touch.StartInteraction += (_, e) => Press(e.Touches[0]);
        touch.DragInteraction += (_, e) => _last = e.Touches[0];
        touch.EndInteraction += (_, _) => Release(cancelled: false);
        touch.CancelInteraction += (_, _) => Release(cancelled: true);
        Drag.SetAxis(touch, DragAxis.Horizontal);

        Content = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 20 },
            BackgroundColor = Color.FromArgb("#03071E"),
            Content = new Grid { Children = { _photos, _overlay, touch } },
        };

        _progress.Completed += (_, _) => Go(1);
        _progress.Advanced += (_, value) => { if (Current is { } photo) photo.Scale = 1 + 0.08 * value; };
        // Tocar nos lados, deslizar e segurar viram um ajuste (anterior, próxima) e uma ação.
        Accessible.SetRole(this, TouchRole.Slider);
        Accessible.SetActivate(this, () => IsPaused = !IsPaused);
        SemanticProperties.SetHint(this, "Ative para pausar ou tocar");
        Loaded += (_, _) => UpdatePlayback();
        Unloaded += (_, _) => Release(cancelled: true);
    }

    /// <summary>Mudou de slide, ou pausou, ou voltou a tocar.</summary>
    public event EventHandler? Changed;

    public int CurrentIndex => _progress.Index;

    public IReadOnlyList<MediaSlide> Slides
    {
        get => _slides;
        set
        {
            // As fotos ficam todas montadas, uma sobre a outra: a troca não espera carregar.
            _slides = value;
            _photos.Clear();
            foreach (var slide in value) _photos.Add(new Image { Source = slide.Image, Aspect = Aspect.AspectFill, Opacity = 0 });
            _progress.Count = value.Count;
            if (value.Count > 0) Show(0, animate: false);
        }
    }

    /// <summary>Pausado pela pessoa, no botão; segurar com o dedo é outra pausa, que acaba ao soltar.</summary>
    public bool IsPaused
    {
        get => _paused;
        set
        {
            _paused = value;
            UpdatePlayback();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Next() => Go(1);

    public void Previous() => Go(-1);

    private Image? Current => _photos.Children.Count > CurrentIndex ? (Image)_photos.Children[CurrentIndex] : null;

    // Depois do último volta ao primeiro.
    private void Go(int step)
    {
        if (_slides.Count == 0) return;
        Show((CurrentIndex + step + _slides.Count) % _slides.Count, animate: !ReducedMotion.IsOn);
        UpdatePlayback();
    }

    private void Show(int index, bool animate)
    {
        var previous = Current;
        _progress.Show(index);
        _title.Text = _slides[index].Title;
        _text.Text = _slides[index].Text;
        SemanticProperties.SetDescription(this, $"{_title.Text}. {_text.Text}");
        // Quieto: as fotos passam sozinhas, e cada uma cortaria o que está sendo lido.
        Accessible.SetRange(this, new AccessibleRange(-1, _slides.Count, index, $"foto {index + 1} de {_slides.Count}", Go) { IsQuiet = true });

        // A foto nova entra por cima da anterior; as outras somem já, para toques seguidos não se misturarem.
        foreach (var child in _photos.Children)
        {
            var photo = (Image)child;
            photo.CancelAnimations();
            photo.ZIndex = ReferenceEquals(photo, Current) ? 1 : 0;
            photo.Opacity = ReferenceEquals(photo, previous) ? 1 : 0;
        }

        if (Current is { } current)
        {
            if (animate && !ReferenceEquals(current, previous))
            {
                _ = current.FadeToAsync(1, 280, Easing.CubicOut);
                _caption.CancelAnimations();
                _caption.Opacity = 0;
                _caption.TranslationY = 10;
                _ = _caption.FadeToAsync(1, 280, Easing.CubicOut);
                _ = _caption.TranslateToAsync(0, 0, 280, Easing.CubicOut);
            }
            else
            {
                current.Opacity = 1;
            }
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Press(PointF point)
    {
        _start = _last = point;
        _pressed = true;
        _held = false;
        UpdatePlayback();

        // Segurou: some com o texto e os traços para a foto aparecer inteira.
        _holdTimer ??= CreateHoldTimer();
        _holdTimer.Start();
    }

    private void Release(bool cancelled)
    {
        _holdTimer?.Stop();
        if (!_pressed) return;
        _pressed = false;
        _ = _overlay.FadeToAsync(1, 140);

        var dx = _last.X - _start.X;
        if (!cancelled && Math.Abs(dx) > SwipeDistance) Go(dx < 0 ? 1 : -1);
        else if (!cancelled && !_held && Math.Abs(dx) < TapSlop) Go(_start.X < Width / 3 ? -1 : 1);
        else UpdatePlayback();
    }

    private IDispatcherTimer CreateHoldTimer()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = HoldDelay;
        timer.IsRepeating = false;
        timer.Tick += (_, _) =>
        {
            if (!_pressed) return;
            _held = true;
            _ = _overlay.FadeToAsync(0, 140);
        };
        return timer;
    }

    private void UpdatePlayback()
    {
        if (_paused || _pressed || !IsLoaded) _progress.Pause();
        else _progress.Play();
    }

    private static Grid Shade(bool top) => new()
    {
        HeightRequest = top ? 72 : 170,
        VerticalOptions = top ? LayoutOptions.Start : LayoutOptions.End,
        Background = new LinearGradientBrush(
            [
                new GradientStop(Color.FromArgb(top ? "#8003071E" : "#0003071E"), 0),
                new GradientStop(Color.FromArgb(top ? "#0003071E" : "#D003071E"), 1),
            ],
            new Point(0, 0), new Point(0, 1)),
    };
}
// /snippet:control.storyview
