namespace ComponentVault.Lib.Theming;

/// <summary>Em que direção um controle arrasta com o dedo.</summary>
[Flags]
public enum DragAxis
{
    None = 0,
    Horizontal = 1,
    Vertical = 2,
    Both = Horizontal | Vertical,
}

/// <summary>
/// Diz em que direção o controle arrasta, para a rolagem em volta não tomar o gesto. No Android, a
/// rolagem decide se o gesto é dela antes de o controle receber o movimento, e o MAUI não avisa que um
/// <see cref="PanGestureRecognizer"/> ou um <see cref="GraphicsView"/> quer o arrasto: a roda não girava
/// e a folha não subia, porque a página rolava no lugar. A rolagem das páginas do app
/// (<c>GestureScrollView</c>) lê esta propriedade no elemento sob o dedo e nos seus pais.
/// <para>
/// Sem valor definido, vale <see cref="DragAxis.Both"/> para quem tem <see cref="PanGestureRecognizer"/> e
/// <see cref="DragAxis.None"/> para o resto. Defina <see cref="DragAxis.Horizontal"/> em quem só arrasta para
/// os lados (linha que desliza, slider): assim a página ainda rola quando o dedo começa em cima dele.
/// </para>
/// </summary>
public static class Drag
{
    public static readonly BindableProperty AxisProperty =
        BindableProperty.CreateAttached("Axis", typeof(DragAxis?), typeof(Drag), null);

    public static DragAxis? GetAxis(BindableObject view) => (DragAxis?)view.GetValue(AxisProperty);

    public static void SetAxis(BindableObject view, DragAxis? value) => view.SetValue(AxisProperty, value);

    /// <summary>A direção declarada, ou a deduzida dos reconhecedores de gesto.</summary>
    public static DragAxis Resolve(View view)
    {
        if (GetAxis(view) is { } axis) return axis;
        foreach (var gesture in view.GestureRecognizers)
        {
            if (gesture is PanGestureRecognizer) return DragAxis.Both;
        }
        return DragAxis.None;
    }
}
