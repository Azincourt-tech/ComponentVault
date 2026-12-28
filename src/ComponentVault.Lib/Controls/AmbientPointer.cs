namespace ComponentVault.Lib.Controls;

/// <summary>
/// Onde está o dedo ou o mouse na janela principal, para o <see cref="AmbientBackground"/>. O fundo fica atrás de
/// tudo e não recebe toque nenhum: quem avisa é a janela, que vê todos e não toma nenhum. No Android, a
/// <c>MainActivity</c>; no Windows, <see cref="Attach"/>.
/// <para>
/// É só uma posição guardada, sem evento: o fundo a lê no quadro que já ia desenhar.
/// </para>
/// </summary>
public static class AmbientPointer
{
    /// <summary>Em unidades da janela; nulo sem dedo na tela ou com o mouse fora dela.</summary>
    public static (double X, double Y)? Position { get; private set; }

    public static void MoveTo(double x, double y) => Position = (x, y);

    public static void Leave() => Position = null;

#if WINDOWS
    private static Microsoft.UI.Input.InputPointerSource? s_input; // guardada: solta, os eventos param
#endif

    /// <summary>Segue o mouse e o toque na janela do Windows. Nas outras plataformas, nada a fazer aqui.</summary>
    public static void Attach(Window window)
    {
#if WINDOWS
        window.Page!.Loaded += (_, _) =>
        {
            if (s_input is not null || window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window { Content.XamlRoot.ContentIsland: { } island }) return;

            // A entrada da janela, e não os eventos do elemento raiz: esses só chegam quando há algo desenhado sob o
            // mouse, e o fundo é o vazio entre as coisas.
            s_input = Microsoft.UI.Input.InputPointerSource.GetForIsland(island);
            s_input.PointerPressed += (_, e) => Follow(e);
            s_input.PointerMoved += (_, e) => Follow(e);
            s_input.PointerExited += (_, _) => Leave();
            // O dedo que solta já não está em lugar nenhum; o mouse continua onde está. E, quando o Windows toma o dedo
            // para rolar a página, estes dois são os últimos avisos dele.
            s_input.PointerReleased += (_, e) => LiftFinger(e);
            s_input.PointerCaptureLost += (_, e) => LiftFinger(e);
            s_input.PointerRoutedAway += (_, e) => LiftFinger(e);
        };

        static void LiftFinger(Microsoft.UI.Input.PointerEventArgs e)
        {
            if (e.CurrentPoint.PointerDeviceType != Microsoft.UI.Input.PointerDeviceType.Mouse) Leave();
        }

        static void Follow(Microsoft.UI.Input.PointerEventArgs e) => MoveTo(e.CurrentPoint.Position.X, e.CurrentPoint.Position.Y);
#endif
    }
}
