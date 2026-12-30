namespace ComponentVault.App.Controls;

/// <summary>
/// O que está dentro usa as cores de fábrica do sistema. No Android, os controles nativos pegam a cor de destaque do
/// tema do app, que é a da marca: sem isto, o nível Base saía laranja, quase igual ao Estilizado. No Windows não muda
/// nada, porque lá o controle cru já segue o sistema.
/// </summary>
public sealed class NativeLook : ContentView
{
}
