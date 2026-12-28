using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.dragsurface
/// <summary>
/// Área que arrasta (para os lados, para cima e para baixo, ou os dois) mesmo quando o dedo começa em cima de um botão ou de um item. No Android, quem
/// recebe o toque é o filho, e um gesto do MAUI no pai nem começa: aqui o pai olha o dedo antes, toma o gesto quando
/// ele anda e deixa passar o toque simples e a rolagem.
/// </summary>
public abstract class DragSurface : Grid
{
    private readonly VelocityMeter _acrossMeter = new();
    private readonly VelocityMeter _downMeter = new();
    private Point _moved;
    private bool _dragging;

    /// <param name="axis">Só para os lados, a página em volta continua rolando com o dedo em cima desta área.</param>
    protected DragSurface(DragAxis axis = DragAxis.Horizontal)
    {
        Axis = axis;
        Drag.SetAxis(this, axis);
#if !ANDROID
        ListenToMouse();
#endif
    }

    public DragAxis Axis { get; }

    /// <summary>O gesto que começou em <paramref name="start"/> interessa? Perguntado só depois de o dedo andar um pouco.</summary>
    protected abstract bool Takes(Point start, double dx, double dy);

    protected abstract void OnDragStarted(Point start);

    /// <summary>Quanto o dedo andou desde o começo do gesto.</summary>
    protected abstract void OnDragged(double dx, double dy);

    /// <param name="velocity">Pontos por segundo; positiva para a direita e para baixo.</param>
    protected abstract void OnDragEnded(Point moved, Point velocity);

    /// <summary>O dedo já andou o bastante, numa direção que interessa, para não ser só um toque?</summary>
    internal bool HasMoved(double dx, double dy, double slop) =>
        (Axis.HasFlag(DragAxis.Horizontal) && Math.Abs(dx) > slop) || (Axis.HasFlag(DragAxis.Vertical) && Math.Abs(dy) > slop);

    internal bool TryBegin(Point start, double dx, double dy)
    {
        if (_dragging || !Takes(start, dx, dy)) return false;
        _dragging = true;
        _acrossMeter.Reset();
        _downMeter.Reset();
        _moved = Point.Zero;
        OnDragStarted(start);
        return true;
    }

    internal void Move(double dx, double dy)
    {
        if (!_dragging) return;
        _acrossMeter.Add(dx, Environment.TickCount64);
        _downMeter.Add(dy, Environment.TickCount64);
        _moved = new Point(dx, dy);
        OnDragged(dx, dy);
    }

    internal void End()
    {
        if (!_dragging) return;
        _dragging = false;
        OnDragEnded(_moved, new Point(_acrossMeter.Read(Environment.TickCount64), _downMeter.Read(Environment.TickCount64)));
    }

#if !ANDROID
    private const double Slop = 8;

    // No Windows, o evento sobe do filho para o pai, e o gesto do MAUI basta.
    private void ListenToMouse()
    {
        var start = Point.Zero;
        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, e) => start = e.GetPosition(this) ?? Point.Zero;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += (_, e) =>
        {
            if (e.StatusType is GestureStatus.Completed or GestureStatus.Canceled) End();
            else if (_dragging) Move(e.TotalX, e.TotalY);
            else if (e.StatusType == GestureStatus.Running && HasMoved(e.TotalX, e.TotalY, Slop)) TryBegin(start, e.TotalX, e.TotalY);
        };
        GestureRecognizers.Add(pointer);
        GestureRecognizers.Add(pan);
    }
#endif
}
// /snippet:control.dragsurface
