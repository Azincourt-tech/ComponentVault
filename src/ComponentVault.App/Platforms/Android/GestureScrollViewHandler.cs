using Android.Content;
using Android.Views;
using ComponentVault.App.Controls;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ComponentVault.App;

/// <summary>Handler da <see cref="GestureScrollView"/> no Android.</summary>
internal sealed class GestureScrollViewHandler : ScrollViewHandler
{
    protected override MauiScrollView CreatePlatformView() =>
        new GestureAwareScrollView(Context)
        {
            ClipToOutline = true,
            FillViewport = true,
            Owner = () => VirtualView as GestureScrollView,
        };
}

/// <summary>
/// A rolagem nativa vê o toque antes dos filhos (<c>OnInterceptTouchEvent</c>) e toma o gesto assim que o
/// dedo anda alguns pixels para cima ou para baixo. Um filho nativo que arrasta (o slider) pede o gesto
/// de volta com <c>RequestDisallowInterceptTouchEvent</c>, mas os gestos do MAUI e o
/// <see cref="GraphicsView"/> não pedem. Por isso, no toque inicial, a rolagem pergunta à página o que
/// está sob o dedo (<see cref="GestureScrollView.DragAxisAt"/>) e:
/// <list type="bullet">
///   <item>se arrasta na vertical, deixa o gesto inteiro com ele;</item>
///   <item>se não arrasta na horizontal e a página quer saber do deslizar para os lados, toma o gesto
///   quando o dedo anda bem mais para os lados do que na vertical e, ao soltar, avisa a direção. O limite
///   é o dobro da folga de toque, para um slider nativo pedir o gesto antes.</item>
/// </list>
/// </summary>
internal sealed class GestureAwareScrollView : MauiScrollView
{
    private const float SwipeDistanceDp = 48;
    private const float LabelRoomDp = 44; // o rótulo que fica em cima do campo, e um respiro

    private readonly int _slop;
    private readonly float _density;
    private float _downX, _downY;
    private bool _childDrags;   // o filho sob o dedo arrasta na vertical: o gesto é dele
    private bool _tracking;     // pode virar um deslizar para os lados
    private bool _swiping;      // virou: o gesto é desta rolagem até soltar

    public GestureAwareScrollView(Context context) : base(context)
    {
        _slop = ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 16;
        _density = context.Resources?.DisplayMetrics?.Density ?? 1;
    }

    public Func<GestureScrollView?>? Owner { get; set; }

    // O teclado abriu e a rolagem encolheu: o Android só garante que o campo apareça, rente à borda de
    // baixo, e a dica e a força da senha logo abaixo dele ficavam escondidas. Leva o campo focado para
    // o terço de cima da área que sobrou, sem deixá-lo por trás de um cabeçalho que fica por cima dela.
    protected override void OnSizeChanged(int w, int h, int oldw, int oldh)
    {
        base.OnSizeChanged(w, h, oldw, oldh);
        if (w != oldw || oldh - h < 100 * _density) return;
        if (FindFocus() is not { } focused || ReferenceEquals(focused, this)) return;
        if (Owner?.Invoke() is { } form && Reveal.IsFollowing(form)) return; // o formulário rola só o necessário

        Post(() =>
        {
            var rect = new Android.Graphics.Rect();
            focused.GetDrawingRect(rect);
            OffsetDescendantRectToMyCoords(focused, rect);
            var cover = Owner?.Invoke() is { } owner ? Math.Max(0, Reveal.GetCover(owner)) : 0;
            var lead = Math.Max(Height / 3, (int)((cover + LabelRoomDp) * _density));
            // Celular deitado: o cabeçalho e o teclado quase se encontram. O campo tem a preferência.
            lead = Math.Min(lead, Math.Max(0, Height - rect.Height()));
            SmoothScrollTo(0, Math.Max(0, rect.Top - lead));
        });
    }

    // O leitor de tela pede só que o item em foco apareça, e voltando para cima ele parava atrás do cabeçalho que flutua aqui.
    protected override int ComputeScrollDeltaToGetChildRectOnScreen(Android.Graphics.Rect? rect)
    {
        var delta = base.ComputeScrollDeltaToGetChildRectOnScreen(rect);
        if (rect is null || !Accessible.IsReaderOn || Owner?.Invoke() is not { } owner) return delta;
        var cover = (int)((Math.Max(0, Reveal.GetCover(owner)) + 8) * _density);
        return rect.Top - ScrollY - delta < cover ? Math.Max(-ScrollY, rect.Top - ScrollY - cover) : delta;
    }

    public override bool OnInterceptTouchEvent(MotionEvent? ev)
    {
        if (ev is null) return base.OnInterceptTouchEvent(ev);

        switch (ev.ActionMasked)
        {
            case MotionEventActions.Down:
                Begin(ev);
                break;
            case MotionEventActions.Move when _tracking && IsHorizontal(ev):
                // Toma o gesto: os filhos recebem Cancel e o resto vem para o OnTouchEvent.
                StartSwipe();
                return true;
            case MotionEventActions.Move when _childDrags:
                return false;
            case MotionEventActions.Up:
            case MotionEventActions.Cancel:
                _tracking = _childDrags = false;
                break;
        }

        return base.OnInterceptTouchEvent(ev);
    }

    public override bool OnTouchEvent(MotionEvent? ev)
    {
        if (ev is null) return base.OnTouchEvent(ev);

        if (_swiping)
        {
            if (ev.ActionMasked == MotionEventActions.Up) Finish(ev);
            if (ev.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel) _swiping = _tracking = false;
            return true;
        }

        // Sem filho que aceite o toque, os eventos vêm direto para cá, sem passar pelo Intercept.
        if (ev.ActionMasked == MotionEventActions.Move && _tracking && IsHorizontal(ev))
        {
            StartSwipe();
            using var cancel = MotionEvent.Obtain(ev);
            if (cancel is not null)
            {
                cancel.Action = MotionEventActions.Cancel;
                base.OnTouchEvent(cancel);
            }
            return true;
        }

        if (ev.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel) _tracking = _childDrags = false;
        return base.OnTouchEvent(ev);
    }

    private void Begin(MotionEvent ev)
    {
        _downX = ev.RawX;
        _downY = ev.RawY;
        _swiping = false;

        var owner = Owner?.Invoke();
        var axis = owner?.DragAxisAt(new Point(_downX / _density, _downY / _density)) ?? DragAxis.None;
        _childDrags = axis.HasFlag(DragAxis.Vertical);
        _tracking = owner?.DetectsSwipes == true && !axis.HasFlag(DragAxis.Horizontal);
    }

    private bool IsHorizontal(MotionEvent ev)
    {
        var dx = Math.Abs(ev.RawX - _downX);
        var dy = Math.Abs(ev.RawY - _downY);
        return dx > _slop * 2 && dx > dy * 2;
    }

    private void StartSwipe()
    {
        _swiping = true;
        Parent?.RequestDisallowInterceptTouchEvent(true);
    }

    private void Finish(MotionEvent ev)
    {
        var dx = ev.RawX - _downX;
        if (Math.Abs(dx) < SwipeDistanceDp * _density) return;
        Owner?.Invoke()?.RaiseSwiped(dx < 0 ? SwipeDirection.Left : SwipeDirection.Right);
    }
}
