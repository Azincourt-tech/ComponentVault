using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

/// <summary>
/// Cabeçalho que se recolhe com a rolagem. Ele fica por cima da lista, que começa com uma folga do tamanho
/// dele: rolar move os dois juntos, um pixel para cada pixel, sem refazer o layout. O que passa por trás da
/// parte que fica (níveis e abas) é recortado, porque o fundo da página é vivo e não dá para tampar com uma cor.
/// </summary>
public sealed class CollapsingHeader
{
    private const string Settle = "HeaderSettle";

    private readonly VerticalStackLayout _stack; // o cabeçalho inteiro
    private readonly View _collapsing; // a parte que some
    private readonly View _pinned; // a de baixo, que sobe e fica
    private readonly View _compactTitle; // título pequeno, no lugar do grande
    private readonly View _shield; // segura os toques na parte que fica, atrás dos botões
    private readonly ScrollView[] _scrolls; // uma visível por vez
    private double _offset;
    private bool _isHidden;

    public CollapsingHeader(VerticalStackLayout stack, View collapsing, View pinned, View compactTitle, View shield, params ScrollView[] scrolls)
    {
        (_stack, _collapsing, _pinned, _compactTitle, _shield, _scrolls) = (stack, collapsing, pinned, compactTitle, shield, scrolls);
        compactTitle.Opacity = 0;
        stack.SizeChanged += (_, _) => Measure();
        // O tamanho do cabeçalho chega antes do das partes dele. Medido só uma vez, o escudo ficava com a altura
        // do cabeçalho aberto e, com ele recolhido, engolia os toques logo abaixo das abas.
        collapsing.SizeChanged += (_, _) => Measure();
        // Um layout novo sem mudança de tamanho (sair do Apresentar) apaga o recorte, e a parte que saiu reaparecia
        // por trás do título pequeno.
        collapsing.HandlerChanged += (_, _) => EdgeClip.AfterLayout(collapsing, () => EdgeClip.Top(collapsing, _offset));
        foreach (var scroll in scrolls)
        {
            // O leitor de tela lê primeiro o que começa mais alto na tela e, no empate, o maior: sem esta folga, o conteúdo
            // vinha antes do título e das abas.
            scroll.Margin = new Thickness(0, 1, 0, 0);
            scroll.Scrolled += (_, _) =>
            {
                if (!scroll.IsVisible) return;
                _stack.AbortAnimation(Settle);
                Apply(scroll.ScrollY);
            };
            // Trocar de aba: cada uma lembra onde parou, e o cabeçalho vai para o lugar dela.
            scroll.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(VisualElement.IsVisible) && scroll.IsVisible) SettleTo(scroll.ScrollY);
            };
            scroll.HandlerChanged += (_, _) => Apply(_offset);
            // Janela que muda de tamanho (tela dividida, dobrável, arrastar a borda): o recorte acompanha.
            scroll.SizeChanged += (_, _) => Apply(_offset);
        }
    }

    /// <summary>Quanto o cabeçalho encolhe.</summary>
    public double Distance => _collapsing.Height > 0 ? _collapsing.Height + _stack.Spacing : 0;

    /// <summary>
    /// O cabeçalho inteiro sai, inclusive os níveis e as abas (teclado aberto com o celular deitado). A folga
    /// da rolagem fica como está, para o conteúdo não pular.
    /// </summary>
    public bool IsHidden
    {
        get => _isHidden;
        set
        {
            if (_isHidden == value) return;
            _isHidden = value;
            // Por deslocamento: o IsVisible do cabeçalho é da página (modo Apresentar).
            _stack.TranslationY = value ? -2 * _stack.Height : 0;
            _shield.IsVisible = !value;
            Measure();
        }
    }

    /// <summary>Conteúdo novo na mesma aba: volta ao começo dele, sem reabrir o cabeçalho.</summary>
    public void Restart()
    {
        if (_scrolls.FirstOrDefault(s => s.IsVisible) is { } scroll && scroll.ScrollY > Distance)
            _ = scroll.ScrollToAsync(0, Distance, false);
    }

    private void Measure()
    {
        if (_stack.Height <= 0) return;
        _shield.HeightRequest = _stack.Height - Distance;
        foreach (var scroll in _scrolls)
        {
            if (Math.Abs(scroll.Padding.Top - _stack.Height) > 0.5) scroll.Padding = new Thickness(0, _stack.Height, 0, 0);
            EdgeClip.InsetScrollBar(scroll, _stack.Height);
            Reveal.SetCover(scroll, _isHidden ? 0 : _stack.Height - Distance);
        }
        Apply(_scrolls.FirstOrDefault(s => s.IsVisible)?.ScrollY ?? 0);
    }

    private void SettleTo(double scrollY)
    {
        var target = Math.Clamp(scrollY, 0, Distance);
        _stack.AbortAnimation(Settle);
        if (ReducedMotion.IsOn || Math.Abs(target - _offset) < 1) Apply(target);
        else new Animation(Apply, _offset, target, Easing.CubicOut).Commit(_stack, Settle, length: 200);
    }

    private void Apply(double scrollY)
    {
        var distance = Distance;
        _offset = Math.Clamp(scrollY, 0, distance);
        _collapsing.TranslationY = _pinned.TranslationY = -_offset;
        EdgeClip.Top(_collapsing, _offset);

        // O título pequeno só entra quando o grande já saiu quase todo.
        var progress = distance > 0 ? _offset / distance : 0;
        _compactTitle.Opacity = Math.Clamp((progress - 0.6) / 0.35, 0, 1);

        foreach (var scroll in _scrolls)
            if (scroll.IsVisible) EdgeClip.Top(scroll, _isHidden ? 0 : _stack.Height - _offset);
    }
}

/// <summary>
/// Esconde o começo de um elemento, a partir de cima, direto na view nativa: o <c>Clip</c> do MAUI refaz a
/// geometria a cada mudança e pesaria a cada quadro da rolagem.
/// </summary>
internal static class EdgeClip
{
#if ANDROID
    private const int Endless = 1 << 20;

#endif
    public static void Top(View view, double top)
    {
#if ANDROID
        if (view.Handler?.PlatformView is not Android.Views.View native || native.Width == 0) return;
        if (top <= 0) { native.ClipBounds = null; return; }
        var density = native.Resources?.DisplayMetrics?.Density ?? 1;
        // Sem fim à direita e embaixo: com o tamanho de agora, a view que crescesse depois sairia cortada.
        native.ClipBounds = new Android.Graphics.Rect(0, (int)Math.Round(top * density), Endless, Endless);
#elif WINDOWS
        if (view.Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement native) return;
        native.Clip = top <= 0 || view.Width <= 0
            ? null
            : new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Windows.Foundation.Rect(0, top, view.Width, Math.Max(0, view.Height - top)) };
#endif
    }

    /// <summary>Chama a cada layout da view nativa: o do MAUI zera o recorte de todo Grid ou pilha que não corta o conteúdo.</summary>
    public static void AfterLayout(View view, Action clip)
    {
#if ANDROID
        if (view.Handler?.PlatformView is Android.Views.View native) native.LayoutChange += (_, _) => clip();
#endif
    }

    /// <summary>No Windows, a barra de rolagem começa embaixo do cabeçalho, e não por trás dele.</summary>
    public static void InsetScrollBar(ScrollView scroll, double top)
    {
#if WINDOWS
        if (scroll.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.ScrollViewer native) return;
        if (Find(native) is { } bar) bar.Margin = new Microsoft.UI.Xaml.Thickness(0, top, 0, 0);

        static Microsoft.UI.Xaml.Controls.Primitives.ScrollBar? Find(Microsoft.UI.Xaml.DependencyObject parent)
        {
            for (var i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is Microsoft.UI.Xaml.Controls.Primitives.ScrollBar { Orientation: Microsoft.UI.Xaml.Controls.Orientation.Vertical } found) return found;
                if (child is Microsoft.UI.Xaml.Controls.ScrollContentPresenter) continue; // o conteúdo da página
                if (Find(child) is { } deeper) return deeper;
            }
            return null;
        }
#endif
    }
}
