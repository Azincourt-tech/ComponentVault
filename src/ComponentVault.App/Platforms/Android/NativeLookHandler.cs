using Microsoft.Maui.Handlers;
using ContextThemeWrapper = AndroidX.AppCompat.View.ContextThemeWrapper;

namespace ComponentVault.App;

/// <summary>
/// Handler da <see cref="Controls.NativeLook"/>: quem é criado dentro dela recebe um contexto com as cores do estilo
/// NativeColors (Resources/values/styles.xml), inclusive nas janelas que abre, como o calendário do DatePicker.
/// </summary>
internal sealed class NativeLookHandler : ContentViewHandler
{
    private ContextThemeWrapper? _themed; // o MauiContext guarda só uma referência fraca

    public override void SetMauiContext(IMauiContext mauiContext)
    {
        if (mauiContext.Context is { } context)
        {
            _themed = new ContextThemeWrapper(context, Resource.Style.NativeColors);
            mauiContext = new MauiContext(mauiContext.Services, _themed);
        }
        base.SetMauiContext(mauiContext);
    }
}
