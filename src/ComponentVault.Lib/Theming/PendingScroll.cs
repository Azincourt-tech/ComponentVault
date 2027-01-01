#if ANDROID
using Microsoft.Maui.Handlers;

namespace ComponentVault.Lib.Theming;

/// <summary>
/// Rolar por código uma rolagem que ainda não foi desenhada (está escondida, ou a tela acabou de abrir). O MAUI 10 espera por
/// ela com um ouvinte pendurado na janela e, se a pessoa sai antes de 4 s, tenta tirá-lo do lugar errado: a janela vive o app
/// inteiro, e a página ficava presa nela para sempre. Aqui quem espera é a própria rolagem, que sai da memória com a página.
/// </summary>
internal static class PendingScroll
{
    private const int Patience = 4000; // ms, como no MAUI: quem chamou ScrollToAsync não pode esperar sem fim

    public static void Register() => ScrollViewHandler.CommandMapper.ModifyMapping(nameof(IScrollView.RequestScrollTo), (handler, view, request, scroll) =>
    {
        if (handler.PlatformView is not { IsLaidOut: false } native || (view as BindableObject)?.Dispatcher is not { } dispatcher)
        {
            scroll?.Invoke(handler, view, request);
            return;
        }

        var served = false;
        native.LayoutChange += OnLayout;
        // Pelo Dispatcher, e não pelo Post da view: numa que nunca chega à tela, o Post não roda e fica guardado para sempre.
        dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(Patience), Serve);

        // O Android só marca a view como desenhada depois de avisar: a rolagem vai na vez seguinte.
        void OnLayout(object? sender, Android.Views.View.LayoutChangeEventArgs e) => dispatcher.Dispatch(Serve);

        void Serve()
        {
            if (served) return;
            served = true;
            native.LayoutChange -= OnLayout;
            if (((IElementHandler)handler).PlatformView is null) return; // a página já saiu
            if (native.IsLaidOut) scroll?.Invoke(handler, view, request);
            else view.ScrollFinished();
        }
    });
}
#endif
