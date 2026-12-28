using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.SideMenus;

// snippet:control.dragsurface
/// <summary>
/// Área que arrasta para os lados mesmo quando o dedo começa em cima de um botão ou de um item. No Android, quem
/// recebe o toque é o filho, e um gesto do MAUI no pai nem começa: aqui o pai olha o dedo antes, toma o gesto quando
/// ele anda para o lado e deixa passar o toque simples e a rolagem.
/// </summary>
public abstract class DragSurface : Grid
{
    private readonly VelocityMeter _meter = new();
    private bool _dragging;

    protected DragSurface()
    {
        // A página continua rolando quando o dedo sobe ou desce em cima desta área.
        Drag.SetAxis(this, DragAxis.Horizontal);
#if !ANDROID
        ListenToMouse();
#endif
    }

    /// <summary>O gesto que começou em <paramref name="start"/> interessa? Perguntado só depois de o dedo andar um pouco.</summary>
    protected abstract bool Takes(Point start, double dx, double dy);

    protected abstract void OnDragStarted(Point start);

    protected abstract void OnDragged(double dx, double y);

    /// <param name="velocity">Pontos por segundo; positiva para a direita.</param>
    protected abstract void OnDragEnded(double velocity);

    internal bool TryBegin(Point start, double dx, double dy)
    {
        if (_dragging || !Takes(start, dx, dy)) return false;
        _dragging = true;
        _meter.Reset();
        OnDragStarted(start);
        return true;
    }

    internal void Move(double dx, double y)
    {
        if (!_dragging) return;
        _meter.Add(dx, Environment.TickCount64);
        OnDragged(dx, y);
    }

    internal void End()
    {
        if (!_dragging) return;
        _dragging = false;
        OnDragEnded(_meter.Read(Environment.TickCount64));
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
            else if (_dragging) Move(e.TotalX, start.Y + e.TotalY);
            else if (e.StatusType == GestureStatus.Running && Math.Abs(e.TotalX) > Slop) TryBegin(start, e.TotalX, e.TotalY);
        };
        GestureRecognizers.Add(pointer);
        GestureRecognizers.Add(pan);
    }
#endif
}
// /snippet:control.dragsurface
