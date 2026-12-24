using CommunityToolkit.Mvvm.Input;
using ComponentVault.Lib.Theming;
using Syncfusion.Maui.Toolkit.EffectsView;

namespace ComponentVault.Lib.Showcase.Touches;

[ShowcasePreview("touch.toolkit")]
public partial class TouchToolkitPreview : ContentView
{
    private static readonly int[] HoldTimes = [300, 500, 1000];
    private int _outer;
    private int _inner;

    public TouchToolkitPreview()
    {
        InitializeComponent();
        // snippet:touch.toolkit.code
        // Behavior não está na árvore da tela: DynamicResource e o BindingContext da página não chegam até ele.
        Tint.HoveredBackgroundColor = ThemeColors.Resolve("SurfaceHover", Colors.Gainsboro);
        Tint.PressedBackgroundColor = ThemeColors.Resolve("AccentTint", Colors.Bisque);
        Live.Command = new RelayCommand(() => LiveResult.Text = "Toque");
        Live.LongPressCommand = new RelayCommand(() =>
        {
            LiveResult.Text = $"Toque longo, depois de {Live.LongPressDuration} ms";
            Haptics.Confirm();
        });
        // /snippet:touch.toolkit.code
        ShowLive();
    }

    private void OnHoldTimeChanged(object? sender, int index) => Live.LongPressDuration = HoldTimes[index];

    private void OnLiveToggled(object? sender, ToggledEventArgs e) => Live.IsEnabled = e.Value;

    private void OnLiveChanged(object? sender, EventArgs e) => ShowLive();

    private void ShowLive() =>
        LiveStatus.Text = $"TouchState   {Live.CurrentTouchState}\nTouchStatus  {Live.CurrentTouchStatus}\nInteraction  {Live.CurrentInteractionStatus}\nHoverState   {Live.CurrentHoverState}";

    private int _loose;
    private int _strict;

    private void OnLooseCompleted(object? sender, EventArgs e) => LooseText.Text = $"Sem limite: {++_loose}";

    private void OnStrictCompleted(object? sender, EventArgs e) => StrictText.Text = $"Até 12 pontos: {++_strict}";

    private void OnOuterCompleted(object? sender, EventArgs e) => NestedText.Text = $"Cartão: {++_outer}, botão: {_inner}";

    private void OnInnerClicked(object? sender, EventArgs e) => NestedText.Text = $"Cartão: {_outer}, botão: {++_inner}";
}

[ShowcasePreview("touch.syncfusion")]
public partial class TouchSyncfusionPreview : ContentView
{
    public TouchSyncfusionPreview() => InitializeComponent();

    // snippet:touch.syncfusion.code
    // O ângulo é absoluto: para girar de novo no próximo toque, o alvo precisa mudar.
    private void OnSpun(object? sender, EventArgs e) => Spinner.Angle = Spinner.Angle == 180 ? 360 : 180;

    private void OnWaveTimeChanged(object? sender, ValueChangedEventArgs e)
    {
        Wave.RippleAnimationDuration = e.NewValue;
        WaveText.Text = $"Duração: {e.NewValue:0} ms";
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        var count = new[] { FirstPlace, SecondPlace, ThirdPlace }.Count(place => place.IsSelected);
        SelectionText.Text = count switch { 0 => "Segurar seleciona (LongPressEffects)", 1 => "1 selecionado", _ => $"{count} selecionados" };
    }

    private void OnClearClicked(object? sender, EventArgs e)
    {
        foreach (var place in new[] { FirstPlace, SecondPlace, ThirdPlace }) place.IsSelected = false;
    }

    private void OnDown(object? sender, EventArgs e) => EventText.Text = "TouchDown";

    private void OnUp(object? sender, EventArgs e) => EventText.Text = EventText.Text == "LongPressed" ? "LongPressed, TouchUp" : "TouchUp";

    private void OnLong(object? sender, EventArgs e) => EventText.Text = "LongPressed";
    // /snippet:touch.syncfusion.code
}

[ShowcasePreview("touch.uranium")]
public partial class TouchUraniumPreview : ContentView
{
    private readonly Queue<string> _log = [];
    private bool _held;

    public TouchUraniumPreview()
    {
        InitializeComponent();
        // snippet:touch.uranium.code
        Card.PressedCommand = new RelayCommand(() => { Note("Pressed"); _held = false; });
        Card.LongPressCommand = new RelayCommand<string>(name => { Note("LongPress"); _held = true; CardText.Text = $"Opções de {name}"; Haptics.Confirm(); });
        // No Android, soltar depois do toque longo também chama o TappedCommand: sem a conferência, as opções abririam o item.
        Card.TappedCommand = new RelayCommand<string>(name => { Note("Tapped"); if (!_held) CardText.Text = $"Abriu: {name}"; });
        Card.HoverCommand = new RelayCommand(() => Note("Hover"));
        Card.HoverExitCommand = new RelayCommand(() => Note("HoverExit"));

        foreach (var tile in new[] { WalkTile, BikeTile, CarTile })
            tile.TappedCommand = new RelayCommand<string>(way => TileText.Text = $"{way}.");
        // /snippet:touch.uranium.code

        var times = 0;
        FocusCard.TappedCommand = new RelayCommand(() => FocusText.Text = ++times == 1 ? "Acionado 1 vez." : $"Acionado {times} vezes.");
    }

    // Os quatro últimos, do mais antigo para o mais novo.
    private void Note(string what)
    {
        _log.Enqueue(what);
        if (_log.Count > 4) _log.Dequeue();
        Log.Text = string.Join(" → ", _log);
    }

    private void OnFocusChanged(object? sender, FocusEventArgs e) => FocusFrame.SetThemeBrush(Border.StrokeProperty, e.IsFocused ? "Accent" : "CardStroke");
}
