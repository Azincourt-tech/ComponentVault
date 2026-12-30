using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Forms;

// snippet:control.stepform
/// <summary>Uma etapa: o título e os campos dela. Cada campo diz qual propriedade confere com <c>ErrorFor</c>.</summary>
[ContentProperty(nameof(Body))]
public class FormStep : BindableObject
{
    public string Title { get; set; } = "";

    public View? Body { get; set; }
}

/// <summary>
/// Formulário em etapas: a trilha mostra onde a pessoa está, Continuar confere só a etapa aberta, e
/// voltar não perde nada. Tocar numa etapa já feita volta direto a ela.
/// </summary>
[ContentProperty(nameof(Steps))]
public class StepForm : ContentView
{
    private const double Dot = 28;
    private readonly Grid _rail = new() { ColumnSpacing = 8 };
    private readonly Grid _stage = new();
    private readonly Button _back = new() { Text = "Voltar" };
    private readonly Button _next = new() { Text = "Continuar" };
    private readonly List<(Border Dot, Label Number, Label Title, BoxView? Line)> _marks = [];
    private int _index;
    private bool _moving;

    public StepForm()
    {
        _back.SetDynamicResource(StyleProperty, "SecondaryButton");
        _next.SetDynamicResource(StyleProperty, "PrimaryButton");
        _back.Clicked += async (_, _) => await GoAsync(_index - 1);
        _next.Clicked += OnNext;
        _back.Margin = new Thickness(0, 0, 10, 0); // no botão, e não entre as colunas: escondido, ele leva o espaço junto
        var buttons = new Grid { ColumnDefinitions = [new(GridLength.Auto), new()] };
        buttons.Add(_back);
        buttons.Add(_next, 1);
        Content = new VerticalStackLayout { Spacing = 20, Children = { _rail, _stage, buttons } };
        Loaded += (_, _) => { if (_marks.Count == 0) Build(); };
    }

    public IList<FormStep> Steps { get; } = [];

    public string FinishText { get; set; } = "Concluir";

    /// <summary>A última etapa foi confirmada.</summary>
    public event EventHandler? Finished;

    /// <summary>Uma etapa abriu: a hora de montar a revisão, por exemplo.</summary>
    public event EventHandler<int>? StepOpened;

    public Task RestartAsync() => GoAsync(0);

    private void Build()
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            var index = i;
            var number = new Label { FontFamily = "JakartaSemiBold", FontSize = 13, FontAutoScalingEnabled = false, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            var dot = new Border { WidthRequest = Dot, HeightRequest = Dot, StrokeThickness = 1.5, StrokeShape = new RoundRectangle { CornerRadius = Dot / 2 }, Content = number, HorizontalOptions = LayoutOptions.Start };
            // O nome cresce com a letra do sistema só até onde os três cabem na trilha.
            var title = new Label { Text = Steps[i].Title, FontFamily = "JakartaMedium", FontSize = 13 * Math.Min(LargeText.Scale, 1.4), FontAutoScalingEnabled = false, LineBreakMode = LineBreakMode.TailTruncation };
            var cell = new Grid { RowDefinitions = [new(Dot), new(GridLength.Auto)], RowSpacing = 6 };
            BoxView? line = null;
            if (i < Steps.Count - 1)
            {
                // A linha enche da esquerda para a direita quando a etapa fica pronta.
                var track = new BoxView { HeightRequest = 2, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(Dot + 8, 0, 0, 0) };
                track.SetThemeColor(BoxView.ColorProperty, "HairlineStrong");
                line = new BoxView { HeightRequest = 2, VerticalOptions = LayoutOptions.Center, Margin = track.Margin, AnchorX = 0, ScaleX = 0 };
                line.SetThemeColor(BoxView.ColorProperty, "Accent");
                cell.Add(track);
                cell.Add(line);
            }
            cell.Add(dot);
            cell.Add(title, 0, 1);
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => { if (index < _index) await GoAsync(index); };
            cell.GestureRecognizers.Add(tap);
            _rail.ColumnDefinitions.Add(new(i < Steps.Count - 1 ? GridLength.Star : GridLength.Auto));
            _rail.Add(cell, i);
            _marks.Add((dot, number, title, line));
        }
        for (var i = 0; i < Steps.Count; i++)
        {
            if (Steps[i].Body is not { } body) continue;
            body.IsVisible = i == 0;
            _stage.Add(body);
        }
        Paint(animated: false);
    }

    private async void OnNext(object? sender, EventArgs e)
    {
        if (_moving) return;
        // Só a etapa aberta: cobrar agora um campo que a pessoa ainda nem viu não ajuda.
        if (Steps[_index].Body is { } body && ErrorFor.ShowAll(body) is { } first)
        {
            await ErrorFor.GoToAsync(first);
            return;
        }
        if (_index == Steps.Count - 1) Finished?.Invoke(this, EventArgs.Empty);
        else await GoAsync(_index + 1);
    }

    private async Task GoAsync(int index)
    {
        if (_moving || index < 0 || index >= Steps.Count || index == _index) return;
        _moving = true;
        try
        {
            var (before, after, direction) = (Steps[_index].Body!, Steps[index].Body!, index > _index ? 1 : -1);
            _index = index;
            StepOpened?.Invoke(this, index);
            Paint(animated: true);

            if (ReducedMotion.IsOn) { before.IsVisible = false; after.IsVisible = true; }
            else
            {
                // Sai para um lado e entra pelo outro: a direção diz se avançou ou voltou.
                await Task.WhenAll(before.TranslateToAsync(-24 * direction, 0, 110, Easing.CubicIn), before.FadeToAsync(0, 110));
                (before.IsVisible, before.TranslationX, before.Opacity) = (false, 0, 1);
                (after.TranslationX, after.Opacity, after.IsVisible) = (24 * direction, 0, true);
                await Task.WhenAll(after.TranslateToAsync(0, 0, 200, Easing.CubicOut), after.FadeToAsync(1, 180));
            }
            // A etapa nova pode ser bem menor: sem isto, a trilha fica fora da tela.
            await Reveal.ShowAsync(this);
            SemanticScreenReader.Announce($"Etapa {index + 1} de {Steps.Count}: {Steps[index].Title}");
        }
        finally
        {
            _moving = false;
        }
    }

    private void Paint(bool animated)
    {
        for (var i = 0; i < _marks.Count; i++)
        {
            var (dot, number, title, line) = _marks[i];
            var (done, current) = (i < _index, i == _index);
            number.Text = done ? "✓" : $"{i + 1}";
            dot.SetThemeColor(BackgroundColorProperty, done || current ? "Accent" : "SurfaceAlt");
            dot.SetThemeBrush(Border.StrokeProperty, done || current ? "Accent" : "HairlineStrong");
            number.SetThemeColor(Label.TextColorProperty, done || current ? "OnAccent" : "InkSecondary");
            title.SetThemeColor(Label.TextColorProperty, current ? "Ink" : "InkSecondary");
            // A etapa inteira é um elemento só: o ponto, o número e o nome. Só dá para voltar às que já ficaram prontas.
            if (dot.Parent is Grid cell)
            {
                SemanticProperties.SetDescription(cell, $"Etapa {i + 1}, {Steps[i].Title}");
                Accessible.SetState(cell, done ? "pronta" : current ? "aberta" : "falta preencher");
                cell.IsEnabled = done;
            }
            if (line is null) continue;
            line.CancelAnimations();
            if (animated && !ReducedMotion.IsOn) _ = line.ScaleXToAsync(done ? 1 : 0, 260, Easing.CubicInOut);
            else line.ScaleX = done ? 1 : 0;
        }
        _back.IsVisible = _index > 0;
        _next.Text = _index == Steps.Count - 1 ? FinishText : "Continuar";
    }
}
// /snippet:control.stepform
