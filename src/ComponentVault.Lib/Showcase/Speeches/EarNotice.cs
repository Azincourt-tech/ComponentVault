using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.earnotice
/// <summary>Aparece quando não deu para ouvir: diz o motivo e oferece a saída, que é tentar de novo ou abrir a configuração certa.</summary>
public class EarNotice : ContentView
{
    private readonly Label _title = new();
    private readonly Label _text = new();
    private readonly Button _button = new() { HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(0, 6, 0, 0) };
    private VoiceEar? _ear;
    private EarTrouble _trouble;

    public EarNotice()
    {
        _title.SetDynamicResource(StyleProperty, "CardTitle");
        _text.SetDynamicResource(StyleProperty, "BodySmall");
        _button.SetDynamicResource(StyleProperty, "SecondaryButtonSmall");
        _button.Clicked += async (_, _) => await SolveAsync();
        var frame = new Border
        {
            StrokeThickness = 0, Padding = new Thickness(14, 12), StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = new VerticalStackLayout { Spacing = 2, Children = { _title, _text, _button } },
        };
        frame.SetThemeColor(BackgroundColorProperty, "WarningTint");
        Content = frame;
        IsVisible = false;
    }

    public VoiceEar? Ear
    {
        get => _ear;
        set
        {
            _ear = value;
            if (value is not null) value.Changed += () => Show(value.State == EarState.Idle ? value.Trouble : EarTrouble.None);
        }
    }

    public void Show(EarTrouble trouble)
    {
        _trouble = trouble;
        var advice = EarTroubles.Explain(trouble);
        IsVisible = advice is not null;
        if (advice is null) return;
        (_title.Text, _text.Text, _button.Text) = (advice.Title, advice.Text, advice.Button ?? "");
        _button.IsVisible = advice.Button is not null;
        SemanticScreenReader.Default.Announce($"{advice.Title}. {advice.Text}");
    }

    private async Task SolveAsync()
    {
        if (EarTroubles.Explain(_trouble) is not { } advice) return;
        if (advice.Remedy != EarRemedy.TryAgain) await VoiceEars.OpenSettingsAsync(advice.Remedy, _trouble);
        else if (_ear is not null) await _ear.StartAsync();
    }
}
// /snippet:control.earnotice
