#if WINDOWS
using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Hosting;

/// <summary>
/// Campo que ignora mudanças depois de desmontado. Ao sair da página com o cursor nele, o MAUI solta o controle nativo e
/// só então avisa que o foco acabou. Quem escreve no campo nessa hora (os de número da Syncfusion põem o valor no
/// formato) dava erro no meio da navegação, e a página continuava na tela.
/// </summary>
internal sealed class QuietEntryHandler : EntryHandler
{
    public override void UpdateValue(string property)
    {
        if (((IElementHandler)this).PlatformView is not null) base.UpdateValue(property);
    }
}
#endif
