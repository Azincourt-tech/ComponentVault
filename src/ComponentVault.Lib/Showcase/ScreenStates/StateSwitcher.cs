using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:control.stateswitcher
/// <summary>Um caso do <see cref="StateSwitcher"/>: os estados em que vale e o que mostrar.</summary>
[ContentProperty(nameof(Content))]
public class StateCase
{
    /// <summary>Um ou mais nomes de estado, separados por vírgula.</summary>
    public string When { get; set; } = "";

    /// <summary>O que o leitor de tela fala ao entrar.</summary>
    public string? Says { get; set; }

    public DataTemplate? Content { get; set; }
}

/// <summary>
/// Troca o conteúdo conforme o estado, e a altura acompanha: o que está embaixo desliza, em vez de pular.
/// Cada caso só é montado quando chega a vez dele, e mudar de estado no meio da troca é permitido.
/// </summary>
[ContentProperty(nameof(Cases))]
public class StateSwitcher : ContentView
{
    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(object), typeof(StateSwitcher), null, propertyChanged: (view, _, _) => ((StateSwitcher)view).Change());

    private const string HeightAnimation = "StateHeight";
    private readonly Grid _stage = new() { IsClippedToBounds = true };
    private StateCase? _shown;

    public StateSwitcher()
    {
        Content = _stage;
        Loaded += (_, _) => Change();
    }

    public object? State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }

    public IList<StateCase> Cases { get; } = [];

    private void Change()
    {
        var name = State?.ToString();
        var next = Cases.FirstOrDefault(item => item.When.Split(',', StringSplitOptions.TrimEntries).Contains(name));
        if (next == _shown) return; // outro estado do mesmo caso: a tela continua como está
        _shown = next;
        var entering = next?.Content?.CreateContent() as View;
        var leaving = _stage.OfType<View>().ToList();

        if (!IsLoaded || _stage.Width <= 0 || ReducedMotion.IsOn)
        {
            this.AbortAnimation(HeightAnimation);
            _stage.HeightRequest = -1;
            _stage.Clear();
            if (entering is not null) _stage.Add(entering);
        }
        else
        {
            var from = _stage.Height;
            foreach (var view in leaving) _ = LeaveAsync(view);
            if (entering is not null)
            {
                entering.VerticalOptions = LayoutOptions.Start;
                entering.Opacity = 0;
                _stage.Add(entering);
                _ = EnterAsync(entering);
            }

            var to = entering?.Measure(_stage.Width, double.PositiveInfinity).Height ?? 0;
            this.AbortAnimation(HeightAnimation);
            _stage.HeightRequest = from;
            this.Animate(HeightAnimation, height => _stage.HeightRequest = height, from, to, length: 340, easing: Easing.CubicInOut,
                finished: (_, cancelled) => { if (!cancelled) _stage.HeightRequest = -1; }); // solta a altura: a letra pode crescer depois
        }

        if (IsLoaded && next?.Says is { } says) SemanticScreenReader.Announce(says);
    }

    private async Task LeaveAsync(View view)
    {
        view.InputTransparent = true; // o que está saindo não recebe mais toque
        await view.FadeToAsync(0, 120);
        _stage.Remove(view);
    }

    private static async Task EnterAsync(View view)
    {
        view.TranslationY = 10;
        await Task.Delay(90);
        await Task.WhenAll(view.FadeToAsync(1, 240, Easing.CubicOut), view.TranslateToAsync(0, 0, 240, Easing.CubicOut));
    }
}
// /snippet:control.stateswitcher
