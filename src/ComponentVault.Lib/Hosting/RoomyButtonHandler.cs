#if ANDROID
namespace ComponentVault.Lib.Hosting;

/// <summary>
/// Dá uma folga de 1 à largura do botão. O FlexLayout arredonda as contas e entregava ao botão um tico menos do que ele
/// pediu: a última letra ia para uma segunda linha, que não aparece. "Grande" virava "Grand" ao girar o celular.
/// </summary>
internal sealed class RoomyButtonHandler : UraniumUI.Handlers.StatefulButtonHandler
{
    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
        var size = base.GetDesiredSize(widthConstraint, heightConstraint);
        return new Size(Math.Min(size.Width + 1, widthConstraint), size.Height);
    }
}
#endif
