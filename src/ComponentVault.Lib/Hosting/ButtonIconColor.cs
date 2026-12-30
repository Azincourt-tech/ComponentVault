using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Hosting;

/// <summary>
/// Faz o ícone de todo botão ter a cor do texto. A cor escrita no XAML do ícone é lida uma vez só: ao trocar de tema com
/// a tela aberta, o texto mudava e o ícone ficava na cor antiga, e sumia no fundo.
/// </summary>
internal static class ButtonIconColor
{
    public static void Register()
    {
        // Antes da carga: o ícone já nasce na cor certa. Mudar a cor durante a carga pedia outra, e uma cancelava a outra.
        ButtonHandler.Mapper.PrependToMapping(nameof(IImageSourcePart.Source), (_, view) => Follow(view));
        ButtonHandler.Mapper.AppendToMapping(nameof(ITextStyle.TextColor), (handler, view) =>
        {
            if (view is Button { IsLoaded: true } && Follow(view)) handler.UpdateValue(nameof(IImageSourcePart.Source));
        });
    }

    private static bool Follow(IButton view)
    {
        if (view is not Button { ImageSource: FontImageSource icon, TextColor: { } color } || color.Equals(icon.Color)) return false;
        icon.Color = color;
        return true;
    }
}
