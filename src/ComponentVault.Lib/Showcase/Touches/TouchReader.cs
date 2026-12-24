namespace ComponentVault.Lib.Showcase.Touches;

public enum TouchKind { None, Tap, DoubleTap, LongPress, Swipe, Drag, Pinch }

public enum TouchDirection { None, Left, Right, Up, Down }

/// <summary>O que o dedo fez, com a direção (deslizar), a distância e a duração.</summary>
public readonly record struct TouchReading(TouchKind Kind, TouchDirection Direction = TouchDirection.None, double Distance = 0, int Milliseconds = 0);

// snippet:control.touchreader
/// <summary>
/// Dá nome a um gesto a partir do que toda tela informa: encostou, andou, soltou, e quando. São as mesmas
/// perguntas que o sistema faz: andou mais que a folga do dedo? Passou do tempo de segurar? Soltou andando depressa?
/// <para>
/// Quem chama passa a hora em milissegundos, e por isso a regra é testada sem tela e sem espera.
/// </para>
/// </summary>
public sealed class TouchReader
{
    /// <summary>O dedo nunca fica parado: até aqui, ainda é um toque.</summary>
    public const double Slop = 10;

    public const int LongPressAfter = 500;

    /// <summary>Entre o primeiro toque e o segundo.</summary>
    public const int DoubleTapWithin = 300;

    /// <summary>O segundo toque precisa cair perto do primeiro.</summary>
    public const double DoubleTapNear = 40;

    /// <summary>Pontos por segundo ao soltar: acima disso é deslizar, abaixo é arrastar.</summary>
    public const double SwipeSpeed = 350;

    // A velocidade é a do fim do gesto: arrastar devagar e soltar num tranco é deslizar.
    private const int SpeedWindow = 100;

    private readonly List<(double X, double Y, long At)> _path = [];
    private (double X, double Y, long At)? _lastTap;
    private bool _moved;
    private bool _held;
    private bool _pinched;

    /// <summary>O que o gesto já é, antes de soltar.</summary>
    public TouchKind Current => _path.Count == 0 ? TouchKind.None : _pinched ? TouchKind.Pinch : _moved ? TouchKind.Drag : _held ? TouchKind.LongPress : TouchKind.None;

    public void Down(double x, double y, long now)
    {
        _path.Clear();
        _path.Add((x, y, now));
        (_moved, _held, _pinched) = (false, false, false);
    }

    /// <summary>Um segundo dedo encostou: o gesto passa a ser pinça até todos soltarem.</summary>
    public void SecondFinger() => _pinched = _path.Count > 0;

    public void Move(double x, double y, long now)
    {
        if (_path.Count == 0) return;
        _path.Add((x, y, now));
        if (!_moved && Far(_path[0], x, y) > Slop) _moved = true;
    }

    /// <summary>Chame de tempos em tempos com o dedo parado. Verdadeiro só na hora em que vira toque longo.</summary>
    public bool Tick(long now)
    {
        if (_path.Count == 0 || _held || _moved || _pinched || now - _path[0].At < LongPressAfter) return false;
        return _held = true;
    }

    public TouchReading Up(double x, double y, long now)
    {
        if (_path.Count == 0) return default;
        Move(x, y, now);
        Tick(now);
        var start = _path[0];
        var time = (int)(now - start.At);
        var distance = Far(start, x, y);
        var kind = Current;
        var speed = Speed(now);
        _path.Clear();

        if (kind is TouchKind.Pinch or TouchKind.LongPress) return Done(new(kind, Milliseconds: time));
        if (kind == TouchKind.Drag)
            return Done(speed >= SwipeSpeed ? new(TouchKind.Swipe, DirectionOf(x - start.X, y - start.Y), distance, time) : new(kind, Distance: distance, Milliseconds: time));

        if (_lastTap is { } tap && start.At - tap.At <= DoubleTapWithin && Far(tap, x, y) <= DoubleTapNear) return Done(new(TouchKind.DoubleTap, Milliseconds: time));
        _lastTap = (x, y, now);
        return new(TouchKind.Tap, Milliseconds: time);
    }

    /// <summary>A rolagem em volta tomou o gesto, ou a janela perdeu o foco.</summary>
    public void Cancel()
    {
        _path.Clear();
        _lastTap = null;
    }

    public static TouchDirection DirectionOf(double dx, double dy) =>
        Math.Abs(dx) >= Math.Abs(dy)
            ? dx < 0 ? TouchDirection.Left : TouchDirection.Right
            : dy < 0 ? TouchDirection.Up : TouchDirection.Down;

    // Um gesto que não é toque simples encerra a espera pelo segundo toque.
    private TouchReading Done(TouchReading reading)
    {
        _lastTap = null;
        return reading;
    }

    private double Speed(long now)
    {
        var (x, y, at) = _path[^1];
        var from = _path.FirstOrDefault(p => now - p.At <= SpeedWindow, _path[^1]);
        return at <= from.At ? 0 : Far(from, x, y) * 1000 / (at - from.At);
    }

    private static double Far((double X, double Y, long At) from, double x, double y) => Math.Sqrt((x - from.X) * (x - from.X) + (y - from.Y) * (y - from.Y));
}
// /snippet:control.touchreader
