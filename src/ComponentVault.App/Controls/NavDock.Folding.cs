using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.App.Controls;

/// <summary>
/// A barra do celular se recolhe ao rolar para baixo: encolhe até uma cápsula com a seção atual e devolve a tela ao
/// conteúdo. Volta ao rolar para cima, ao tocar na cápsula, ao chegar à página e no começo e no fim dela
/// (<see cref="DockFold"/>).
/// <para>
/// Tudo sai de um número só, <see cref="_folded"/>, e só por escala e opacidade: a área da barra não muda de tamanho, e
/// a página não refaz o layout no meio da rolagem.
/// </para>
/// </summary>
public sealed partial class NavDock
{
    private const string FoldAnimation = "DockFold";
    private const uint FoldLength = 240;
    private const double MiniHeight = 44;
    private const double Away = 1000; // fora da tela: aberta a barra, a cápsula não pode ficar com o toque dos itens

    private readonly DockFold _fold = new();
    private double _folded; // 0: barra inteira; 1: só a cápsula
    private Grid? _mini;
    private MauiIcon? _miniIcon;
    private Label? _miniLabel;
    private View? _scrim;

    /// <summary>
    /// Liga a barra ao que rola na página. Com mais de uma rolagem (as abas do Detalhe), vale a que está à vista.
    /// </summary>
    /// <param name="page">Ao chegar nela ou voltar para ela, a barra abre: a navegação fica à mão.</param>
    /// <param name="scrim">O esmaecimento atrás da barra, que clareia junto.</param>
    public void FoldWith(Page page, View scrim, params View[] scrolls)
    {
        _scrim = scrim;
        page.Appearing += (_, _) => { Unfold(); StandClear(scrolls); };
        // Com a página já parada: montada no meio da primeira rolagem, a cápsula custava um quadro.
        page.Loaded += (_, _) => Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(1.2), () => { if (IsCompact) BuildMini(); });
        foreach (var scroll in scrolls)
        {
#if WINDOWS
            // A rolagem da página é a primeira a receber o foco, e o Windows a cercava com um contorno branco.
            // Os botões e as linhas dentro dela mantêm o seu.
            scroll.HandlerChanged += (_, _) =>
            {
                if (scroll.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.Control native) native.UseSystemFocusVisuals = false;
            };
#elif ANDROID
            // O mesmo no Android, com teclado físico: o realce de foco da lista cobria a página como um véu.
            scroll.HandlerChanged += (_, _) =>
            {
                if (scroll.Handler?.PlatformView is Android.Views.View native) native.DefaultFocusHighlightEnabled = false;
            };
#endif
            if (scroll is ScrollView view)
            {
                var last = 0d;
                view.Scrolled += (_, e) =>
                {
                    var delta = e.ScrollY - last;
                    last = e.ScrollY;
                    OnScrolled(view, delta);
                };
            }
            else if (scroll is ItemsView list)
            {
                list.Scrolled += (_, e) => OnScrolled(list, e.VerticalDelta);
            }

            // Outra aba é outro conteúdo, parado em outro lugar: a barra começa aberta.
            scroll.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IsVisible) && scroll.IsVisible) Unfold();
            };
        }
    }

    // O conteúdo passa por trás da barra, e o leitor de tela considera à vista o item que parou atrás dela. Com ele ligado,
    // a página termina onde a barra começa.
    private void StandClear(View[] scrolls)
    {
        if (IsScreenReaderOn == _standsClear) return;
        _standsClear = !_standsClear;
        foreach (var scroll in scrolls)
        {
            Element? part = scroll;
            while (part is not null && part.Parent != Parent) part = part.Parent;
            if (part is View view) Grid.SetRowSpan(view, _standsClear || !IsCompact ? 1 : 2);
        }
    }

    private bool _standsClear;

    private void OnScrolled(View scroll, double delta)
    {
        // Com o seletor de temas aberto, ela espera a escolha.
        if (!IsCompact || !scroll.IsVisible || _themesOpen) return;
        if (!_fold.IsFolded && IsScreenReaderOn) return;

        var (above, below) = ScrollRoom.Of(scroll);
        if (_fold.Scroll(delta, above, below)) ApplyFold();
    }

    private void Unfold(bool animated = true)
    {
        if (_fold.Open()) ApplyFold(animated);
    }

    private void ApplyFold(bool animated = true)
    {
        if (_mobileBar is null) return;
        if (_fold.IsFolded) BuildMini();

        var target = _fold.IsFolded ? 1d : 0d;
        this.AbortAnimation(FoldAnimation);
        if (!animated || ReducedMotion.IsOn) PlaceFold(target);
        else new Animation(PlaceFold, _folded, target, Easing.CubicOut).Commit(this, FoldAnimation, length: FoldLength);
    }

    // A barra encolhe em direção à cápsula e some; a cápsula nasce um pouco mais larga e assenta. Os ícones saem
    // primeiro, senão apareceriam espremidos. No fim, a barra tem o tamanho da cápsula e está atrás dela: o toque ao
    // lado já é da página, sem precisar de InputTransparent (que no Android troca a view por baixo).
    private void PlaceFold(double folded)
    {
        _folded = folded;
        if (_mobileBar is { Width: > 0, Height: > 0 } bar)
        {
            var width = _mini is { Width: > 0 } ? _mini.Width : 124;
            bar.ScaleX = 1 - (folded * (1 - (width / bar.Width)));
            bar.ScaleY = 1 - (folded * (1 - (MiniHeight / bar.Height)));
            bar.Opacity = 1 - Ramp(folded, 0.35, 0.85);
            if (_mobileNav is not null) _mobileNav.Opacity = 1 - Ramp(folded, 0, 0.4);
        }
        if (_mini is not null)
        {
            _mini.ScaleX = 1 + (0.4 * (1 - folded));
            _mini.ScaleY = 1 + (0.15 * (1 - folded));
            _mini.Opacity = Ramp(folded, 0.35, 0.85);
            _mini.TranslationY = folded > 0 ? 0 : Away;
        }
        if (_scrim is not null) _scrim.Opacity = 1 - (0.65 * folded);
    }

    private static double Ramp(double value, double from, double to) => Math.Clamp((value - from) / (to - from), 0, 1);

    private void BuildMini()
    {
        if (_mini is not null || _mobile is null) return;

        var (glyph, text) = MiniContent();
        _miniIcon = new MauiIcon { Icon = glyph, IconSize = 18, IconAutoScaling = false, HeightRequest = 19, VerticalOptions = LayoutOptions.Center };
        _miniIcon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        _miniLabel = MobileLabel(text);
        _miniLabel.FontSize = 13;
        _miniLabel.VerticalOptions = LayoutOptions.Center;
        _miniLabel.SetThemeColor(Label.TextColorProperty, "Ink");

        _mini = Floating(new HorizontalStackLayout { Spacing = 8, Children = { _miniIcon, _miniLabel } }, new Thickness(16, 0, 18, 0), MiniHeight / 2);
        _mini.HeightRequest = MiniHeight;
        _mini.HorizontalOptions = LayoutOptions.Center;
        _mini.VerticalOptions = LayoutOptions.End;
        _mini.AnchorY = 1;
        _mini.Opacity = 0;
        _mini.TranslationY = Away;
        SemanticProperties.SetDescription(_mini, "Mostrar a barra de navegação");
        ToolTipProperties.SetText(_mini, "Mostrar a barra de navegação");
        Motion.SetPress(_mini, true);
        _mini.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Unfold()) });
        _mobile.Add(_mini);
    }

    private void UpdateMini()
    {
        if (_miniIcon is null || _miniLabel is null) return;
        (_miniIcon.Icon, _miniLabel.Text) = MiniContent();
    }

    private (FluentIcons Glyph, string Text) MiniContent() => Section switch
    {
        NavSection.Catalog => (FluentIcons.Grid24, "Catálogo"),
        NavSection.About => (FluentIcons.Info24, "Sobre"),
        _ => (FluentIcons.Home24, "Início"),
    };

    // Com o leitor de tela, rolar é percorrer a página item por item: a navegação precisa continuar no lugar.
    private static bool IsScreenReaderOn => Accessible.IsReaderOn;
}

/// <summary>Quanto há de página para cima e para baixo do que está à vista, lido da rolagem nativa.</summary>
internal static class ScrollRoom
{
    public static (double Above, double Below) Of(View scroll)
    {
#if ANDROID
        var density = scroll.Handler?.PlatformView is Android.Views.View { Resources.DisplayMetrics: { } metrics } ? metrics.Density : 1;
        switch (scroll.Handler?.PlatformView)
        {
            // A lista estima o próprio tamanho pelos itens que já mediu; nas pontas, ela sabe ao certo.
            case AndroidX.RecyclerView.Widget.RecyclerView list:
                var offset = list.ComputeVerticalScrollOffset();
                var rest = list.ComputeVerticalScrollRange() - list.ComputeVerticalScrollExtent() - offset;
                return (list.CanScrollVertically(-1) ? Math.Max(offset / density, 1) : 0, list.CanScrollVertically(1) ? Math.Max(rest / density, 1) : 0);
            case Android.Views.ViewGroup { ChildCount: > 0 } page:
                return (page.ScrollY / density, (page.GetChildAt(0)!.Bottom + page.PaddingBottom - page.Height - page.ScrollY) / density);
        }
#elif WINDOWS
        if (Find(scroll.Handler?.PlatformView as Microsoft.UI.Xaml.DependencyObject) is { } viewer)
            return (viewer.VerticalOffset, viewer.ScrollableHeight - viewer.VerticalOffset);

        static Microsoft.UI.Xaml.Controls.ScrollViewer? Find(Microsoft.UI.Xaml.DependencyObject? parent)
        {
            if (parent is null or Microsoft.UI.Xaml.Controls.ScrollViewer) return parent as Microsoft.UI.Xaml.Controls.ScrollViewer;
            for (var i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
                if (Find(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i)) is { } found) return found;
            return null;
        }
#endif
        return (double.PositiveInfinity, double.PositiveInfinity);
    }
}
