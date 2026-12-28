#if ANDROID
using Android.Content;
using Android.Views;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.dragsurface.android
/// <summary>Registrado no <c>UseVaultDesignSystem</c>.</summary>
internal sealed class DragSurfaceHandler : LayoutHandler
{
    protected override LayoutViewGroup CreatePlatformView()
    {
        var group = new DragSurfaceGroup(Context) { CrossPlatformLayout = VirtualView, Owner = () => VirtualView as DragSurface };
        group.SetClipChildren(false);
        return group;
    }
}

/// <summary>Vê o toque antes dos filhos (<c>OnInterceptTouchEvent</c>) e o toma quando o dedo anda para onde interessa.</summary>
internal sealed class DragSurfaceGroup : LayoutViewGroup
{
    private readonly int _slop;
    private readonly float _density;
    private float _downX, _downY; // na tela: a área pode se mover enquanto o dedo anda
    private Point _start;
    private bool _mine;

    public DragSurfaceGroup(Context context) : base(context)
    {
        _slop = ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 16;
        _density = context.Resources?.DisplayMetrics?.Density ?? 1;
    }

    public Func<DragSurface?>? Owner { get; init; }

    public override bool OnInterceptTouchEvent(MotionEvent? e)
    {
        if (e is null) return false;
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                Press(e);
                return false;
            case MotionEventActions.Move:
                return TryTake(e); // tomado: o filho recebe Cancel, e o item não é tocado sem querer
            default:
                return false;
        }
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (e is null) return false;
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                // Nenhum filho quis: sem aceitar aqui, o resto do gesto não chegaria.
                base.OnTouchEvent(e);
                return true;
            case MotionEventActions.Move:
                if (_mine) Owner?.Invoke()?.Move((e.RawX - _downX) / _density, (e.RawY - _downY) / _density);
                else TryTake(e);
                return true;
            case MotionEventActions.Up:
            case MotionEventActions.Cancel:
                if (_mine) Owner?.Invoke()?.End();
                _mine = false;
                return true;
            default:
                return base.OnTouchEvent(e);
        }
    }

    private void Press(MotionEvent e)
    {
        (_downX, _downY, _mine) = (e.RawX, e.RawY, false);
        _start = new Point(e.GetX() / _density, e.GetY() / _density);
    }

    private bool TryTake(MotionEvent e)
    {
        if (_mine || Owner?.Invoke() is not { } owner) return _mine;
        var (dx, dy) = ((e.RawX - _downX) / _density, (e.RawY - _downY) / _density);
        _mine = owner.HasMoved(dx, dy, _slop / _density) && owner.TryBegin(_start, dx, dy);
        // Daqui em diante, a rolagem da página não toma mais o gesto.
        if (_mine) Parent?.RequestDisallowInterceptTouchEvent(true);
        return _mine;
    }
}
// /snippet:control.dragsurface.android
#endif
