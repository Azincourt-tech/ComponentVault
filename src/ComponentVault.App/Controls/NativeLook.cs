using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

/// <summary>
/// O que está dentro usa as cores de fábrica do sistema. No Android, os controles nativos pegam a cor de destaque do
/// tema do app, que é a da marca: sem isto, o nível Base saía laranja, quase igual ao Estilizado. No Windows, onde o
/// controle cru já segue o sistema, ele só fica sem a mãozinha e o destaque da casa (<see cref="PointerCue"/>).
/// </summary>
public sealed class NativeLook : ContentView
{
    public NativeLook() => PointerCue.SetIsRaw(this, true);
}
