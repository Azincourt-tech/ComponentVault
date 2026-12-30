using System.Windows.Input;
using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Touches;

// snippet:control.longpress
/// <summary>
/// Toque e toque longo no mesmo elemento, sem biblioteca: o MAUI não tem reconhecedor de toque longo.
/// Rolar a página, tirar o dedo de cima ou andar além da folga cancela os dois.
/// </summary>
public static class LongPress
{
    public static readonly BindableProperty HeldProperty = BindableProperty.CreateAttached("Held", typeof(ICommand), typeof(LongPress), null, propertyChanged: OnChanged);
    public static readonly BindableProperty TappedProperty = BindableProperty.CreateAttached("Tapped", typeof(ICommand), typeof(LongPress), null, propertyChanged: OnChanged);
    public static readonly BindableProperty ParameterProperty = BindableProperty.CreateAttached("Parameter", typeof(object), typeof(LongPress), null);
    private static readonly BindableProperty WatcherProperty = BindableProperty.CreateAttached("Watcher", typeof(Watcher), typeof(LongPress), null);

    /// <summary>O que o toque longo faz, em uma ou duas palavras: entra no menu de ações do leitor de tela.</summary>
    public static readonly BindableProperty HeldNameProperty = BindableProperty.CreateAttached("HeldName", typeof(string), typeof(LongPress), "Segurar", propertyChanged: OnChanged);

    public static string GetHeldName(BindableObject view) => (string)view.GetValue(HeldNameProperty);
    public static void SetHeldName(BindableObject view, string value) => view.SetValue(HeldNameProperty, value);

    public static ICommand? GetHeld(BindableObject view) => (ICommand?)view.GetValue(HeldProperty);
    public static void SetHeld(BindableObject view, ICommand? value) => view.SetValue(HeldProperty, value);
    public static ICommand? GetTapped(BindableObject view) => (ICommand?)view.GetValue(TappedProperty);
    public static void SetTapped(BindableObject view, ICommand? value) => view.SetValue(TappedProperty, value);
    public static object? GetParameter(BindableObject view) => view.GetValue(ParameterProperty);
    public static void SetParameter(BindableObject view, object? value) => view.SetValue(ParameterProperty, value);

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not View view) return;
        if (view.GetValue(WatcherProperty) is null) view.SetValue(WatcherProperty, new Watcher(view));
        // O leitor de tela não segura: o toque duplo dele é o toque, e o longo é uma ação.
        Accessible.SetActivate(view, () => Run(view, GetTapped(view)));
        if (GetHeld(view) is not null) Accessible.SetActions(view, new AccessibleAction(GetHeldName(view), () => Run(view, GetHeld(view))));
    }

    private static void Run(View view, ICommand? command)
    {
        var parameter = GetParameter(view);
        if (command?.CanExecute(parameter) == true) command.Execute(parameter);
    }

    private sealed class Watcher
    {
        private readonly View _view;
        private readonly TouchReader _reader = new();
        private readonly IDispatcherTimer _clock;
        private bool _held;

        public Watcher(View view)
        {
            _view = view;
            _clock = view.Dispatcher.CreateTimer();
            _clock.Interval = TimeSpan.FromMilliseconds(30);
            _clock.Tick += (_, _) => OnClock();
            view.Unloaded += (_, _) => Cancel();
#if ANDROID
            // O toque nativo avisa quando a rolagem toma o gesto (Cancel); o PointerGestureRecognizer, não.
            view.HandlerChanging += (_, e) => { if (e.OldHandler?.PlatformView is Android.Views.View old) old.Touch -= OnTouch; };
            view.HandlerChanged += (_, _) => { if (view.Handler?.PlatformView is Android.Views.View native) native.Touch += OnTouch; };
            if (view.Handler?.PlatformView is Android.Views.View current) current.Touch += OnTouch;
#else
            var pointer = new PointerGestureRecognizer();
            pointer.PointerPressed += (_, e) => { if (e.GetPosition(view) is { } p) Press(p.X, p.Y); };
            pointer.PointerMoved += (_, e) => { if (e.GetPosition(view) is { } p) Move(p.X, p.Y); };
            pointer.PointerReleased += (_, e) => { if (e.GetPosition(view) is { } p) Release(p.X, p.Y); };
            pointer.PointerExited += (_, _) => Cancel();
            view.GestureRecognizers.Add(pointer);
#endif
        }

#if ANDROID
        private void OnTouch(object? sender, Android.Views.View.TouchEventArgs e)
        {
            if (e.Event is not { } touch) return;
            var density = _view.Handler?.MauiContext?.Context?.Resources?.DisplayMetrics?.Density ?? 1;
            var (x, y) = (touch.GetX() / density, touch.GetY() / density);
            switch (touch.ActionMasked)
            {
                case Android.Views.MotionEventActions.Down: Press(x, y); break;
                case Android.Views.MotionEventActions.Move: Move(x, y); break;
                case Android.Views.MotionEventActions.Up: Release(x, y); break;
                case Android.Views.MotionEventActions.Cancel: Cancel(); break;
            }
            e.Handled = true; // sem isto, o Android não manda o resto do gesto
        }
#endif

        private static long Now => Environment.TickCount64;

        private void Press(double x, double y)
        {
            _held = false;
            _reader.Down(x, y, Now);
            _clock.Start();
            _ = _view.ScaleToAsync(0.985, 90, Easing.CubicOut);
        }

        private void Move(double x, double y)
        {
            _reader.Move(x, y, Now);
            if (_reader.Current == TouchKind.Drag) Cancel();
        }

        private void OnClock()
        {
            if (!_reader.Tick(Now)) return;
            _clock.Stop();
            _held = true;
            Haptics.Confirm(); // o dedo ainda está em cima: a vibração avisa que já valeu
            Run(_view, GetHeld(_view));
        }

        private void Release(double x, double y)
        {
            var reading = _reader.Up(x, y, Now);
            Rest();
            if (_held) return;
            if (reading.Kind is TouchKind.Tap or TouchKind.DoubleTap) Run(_view, GetTapped(_view));
            else if (reading.Kind == TouchKind.LongPress) Run(_view, GetHeld(_view));
        }

        private void Cancel()
        {
            _reader.Cancel();
            Rest();
        }

        private void Rest()
        {
            _clock.Stop();
            _ = _view.ScaleToAsync(1, 160, Easing.CubicOut);
        }

    }
}
// /snippet:control.longpress
