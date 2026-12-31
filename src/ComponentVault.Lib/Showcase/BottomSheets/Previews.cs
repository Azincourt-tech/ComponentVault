using ComponentVault.Lib.Theming;
using Syncfusion.Maui.Toolkit.BottomSheet;

namespace ComponentVault.Lib.Showcase.BottomSheets;

[ShowcasePreview("bottomsheet.base")]
public partial class BottomSheetBasePreview : ContentView
{
    public BottomSheetBasePreview() => InitializeComponent();

    private void OnToggleClicked(object? sender, EventArgs e) => Sheet.IsVisible = !Sheet.IsVisible;
}

[ShowcasePreview("bottomsheet.styled")]
public partial class BottomSheetStyledPreview : ContentView
{
    public BottomSheetStyledPreview()
    {
        InitializeComponent();
        Accessible.SetClose(Sheet, Close);
        // Abre sozinha ao carregar, para o preview já mostrar a folha.
        Loaded += (_, _) => Open();
    }

    private void OnOpenClicked(object? sender, EventArgs e) => Open();

    private void OnCloseTapped(object? sender, TappedEventArgs e) => Close();

    private void OnCloseClicked(object? sender, EventArgs e) => Close();

    private void OnStatePicked(object? sender, int state)
    {
        if (state == 1) Open();
        else Close();
    }

    private async void Open()
    {
        if (Sheet.IsVisible) return;
        Guide.Selected = 1;
        Scrim.IsVisible = Sheet.IsVisible = true;
        await Task.Yield(); // mede a folha antes de posicioná-la logo abaixo da borda
        Sheet.TranslationY = Math.Max(Sheet.Height, 240);
        await Task.WhenAll(Scrim.FadeToAsync(0.4, 220), Sheet.TranslateToAsync(0, 0, 260, Easing.CubicOut));
    }

    private async void Close()
    {
        if (!Sheet.IsVisible) return;
        Guide.Selected = 0;
        await Task.WhenAll(Scrim.FadeToAsync(0, 180), Sheet.TranslateToAsync(0, Math.Max(Sheet.Height, 240), 200, Easing.CubicIn));
        Scrim.IsVisible = Sheet.IsVisible = false;
    }
}

[ShowcasePreview("bottomsheet.custom")]
public partial class BottomSheetCustomPreview : ContentView
{
    public BottomSheetCustomPreview()
    {
        InitializeComponent();
        OnStopChanged(this, EventArgs.Empty);
    }

    private void OnStopChanged(object? sender, EventArgs e)
    {
        if (StopLabel is null || Guide is null) return;
        Guide.Selected = (int)Sheet.Stop;
        StopLabel.Text = Sheet.Stop switch
        {
            SheetStop.Peek => "Recolhido: só o resumo. Arraste o cabeçalho para cima.",
            SheetStop.Half => "Meia altura: resumo, começo da lista e o mapa ainda visível.",
            _ => TapWord.Say("Cheio: a lista inteira; toque no fundo escuro para voltar à metade."),
        };
    }

    private void OnStatePicked(object? sender, int state) => Sheet.Stop = (SheetStop)state;
}

[ShowcasePreview("bottomsheet.syncfusion")]
public partial class BottomSheetSyncfusionPreview : ContentView
{
    public BottomSheetSyncfusionPreview()
    {
        InitializeComponent();
        ApplyColors();
        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged += OnPaletteChanged;
            Sheet.IsOpen = true;
            Guide.Selected = 2; // abre assim, sem avisar pelo StateChanged
        };
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
    }

    private void OnOpenClicked(object? sender, EventArgs e)
    {
        Sheet.State = BottomSheetState.HalfExpanded;
        Sheet.IsOpen = true;
    }

    private void OnStateChanged(object? sender, StateChangedEventArgs e) => (Guide.Selected, StateLabel.Text) = e.NewState switch
    {
        BottomSheetState.FullExpanded => (3, "Cheio"),
        BottomSheetState.HalfExpanded => (2, "Meia altura"),
        BottomSheetState.Collapsed => (1, "Recolhido"),
        _ => (0, TapWord.Say("Fechado: toque em Ver rota para abrir")),
    };

    private void OnStatePicked(object? sender, int state)
    {
        if (state > 0) Sheet.State = state switch { 1 => BottomSheetState.Collapsed, 2 => BottomSheetState.HalfExpanded, _ => BottomSheetState.FullExpanded };
        Sheet.IsOpen = state > 0;
    }

    // Background e GrabberBackground são Brush: o DynamicResource de cor não serve, então vão pelo código.
    private void ApplyColors()
    {
        Sheet.Background = new SolidColorBrush(ThemeColors.Resolve("SurfaceOpaque", Colors.White));
        Sheet.GrabberBackground = new SolidColorBrush(ThemeColors.Resolve("HairlineStrong", Colors.Gray));
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => ApplyColors();
}
