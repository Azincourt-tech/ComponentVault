using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Tooltips;

/// <summary>Uma parada do tour: o elemento destacado e o que dizer sobre ele.</summary>
public sealed record TourStep(VisualElement Target, string Title, string Text);

// snippet:control.spotlighttour
/// <summary>
/// Tour guiado por cima de uma tela: escurece tudo menos um recorte arredondado em volta do elemento
/// da vez, com um balão que explica para que ele serve. Entre uma parada e outra o recorte desliza e
/// muda de tamanho (380 ms). Vai no mesmo Grid do conteúdo, por cima dele; os alvos são achados pela
/// posição dentro desse Grid.
/// </summary>
public class SpotlightTour : Grid, IDrawable
{
    private const string MoveAnimation = "SpotlightMove";
    private const float Pad = 8;

    private readonly GraphicsView _scrim;
    private readonly Border _bubble;
    private readonly Label _title = new() { FontFamily = "JakartaSemiBold", FontSize = 16 };
    private readonly Label _text = new() { FontFamily = "JakartaRegular", FontSize = 14, LineHeight = 1.3 };
    private readonly Label _counter = new() { FontFamily = "JakartaMedium", FontSize = 13, VerticalOptions = LayoutOptions.Center };
    private readonly Button _next;
    private IReadOnlyList<TourStep> _steps = [];
    private int _index;
    private Rect _hole;

    public SpotlightTour()
    {
        IsVisible = false;
        _scrim = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent };
        // O escuro segura o toque: durante o tour, a tela de baixo não responde.
        _scrim.GestureRecognizers.Add(new TapGestureRecognizer());
        Accessible.Hide(_scrim);
        Accessible.SetIsLayer(this, true);
        Accessible.SetClose(this, Finish);

        var skip = new Button { Text = "Pular", Style = Find("TertiaryButton") };
        skip.Clicked += (_, _) => Finish();
        _next = new Button { Text = "Próximo", Style = Find("PrimaryButtonSmall") ?? Find("PrimaryButton") };
        _next.Clicked += (_, _) => Go(_index + 1);

        var actions = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)], ColumnSpacing = 4 };
        actions.Add(_counter);
        actions.Add(skip, 1);
        actions.Add(_next, 2);

        _bubble = new Border
        {
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            MaximumWidthRequest = 300,
            Padding = new Thickness(16, 14, 12, 10),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = new VerticalStackLayout { Spacing = 6, Children = { _title, _text, actions } },
        };
        _bubble.SetThemeColor(BackgroundColorProperty, "SurfaceOpaque");
        _bubble.SetThemeBrush(Border.StrokeProperty, "Hairline");
        _title.SetThemeColor(Label.TextColorProperty, "Ink");
        _text.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        _counter.SetThemeColor(Label.TextColorProperty, "InkTertiary");

        Add(_scrim);
        Add(_bubble);
        SizeChanged += (_, _) => { if (IsVisible) Dispatcher.Dispatch(() => Place(animate: false)); };
    }

    /// <summary>Raio dos cantos do escuro, igual ao do cartão que o tour cobre.</summary>
    public float CornerRadius { get; set; }

    /// <summary>O tour terminou (pelo fim ou por "Pular").</summary>
    public event EventHandler? Finished;

    public void Start(IReadOnlyList<TourStep> steps)
    {
        _steps = steps;
        if (_steps.Count == 0) return;
        IsVisible = true;
        Opacity = 0;
        _index = 0;
        Show();
        Dispatcher.Dispatch(() =>
        {
            Place(animate: false);
            _ = this.FadeToAsync(1, ReducedMotion.IsOn ? 0u : 200u);
        });
    }

    private void Go(int index)
    {
        if (index >= _steps.Count) { Finish(); return; }
        _index = index;
        Show();
        SemanticScreenReader.Announce($"{_counter.Text}. {_title.Text}. {_text.Text}");
        Place(animate: true);
    }

    private void Show()
    {
        var step = _steps[_index];
        _title.Text = step.Title;
        _text.Text = step.Text;
        _counter.Text = $"{_index + 1} de {_steps.Count}";
        _next.Text = _index == _steps.Count - 1 ? "Concluir" : "Próximo";
    }

    private async void Finish()
    {
        this.AbortAnimation(MoveAnimation);
        await this.FadeToAsync(0, ReducedMotion.IsOn ? 0u : 160u);
        IsVisible = false;
        Finished?.Invoke(this, EventArgs.Empty);
    }

    // O recorte vai do lugar atual até o alvo novo; o balão fica embaixo do alvo, ou em cima se não couber.
    private void Place(bool animate)
    {
        if (_steps.Count == 0 || Width <= 0) return;
        // O tour ocupa a mesma célula do conteúdo: as posições contam a partir do Grid em comum.
        var container = Parent as VisualElement ?? this;
        var target = Anchor.BoundsIn(_steps[_index].Target, container).Inflate(Pad, Pad);
        var from = _hole;

        void Apply(double t)
        {
            _hole = from.Width <= 0 ? target : new Rect(
                from.X + (target.X - from.X) * t, from.Y + (target.Y - from.Y) * t,
                from.Width + (target.Width - from.Width) * t, from.Height + (target.Height - from.Height) * t);
            _scrim.Invalidate();
        }

        this.AbortAnimation(MoveAnimation);
        if (animate && !ReducedMotion.IsOn) this.Animate(MoveAnimation, Apply, length: 380, easing: Easing.CubicInOut);
        else Apply(1);

        var size = _bubble.Measure(Math.Min(300, Width - 24), double.PositiveInfinity);
        var below = target.Bottom + 12;
        var y = below + size.Height <= Height ? below : Math.Max(0, target.Top - 12 - size.Height);
        var x = Math.Clamp(target.Center.X - size.Width / 2, 12, Math.Max(12, Width - size.Width - 12));
        _bubble.TranslationX = x;
        _bubble.TranslationY = y;
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        // Retângulo inteiro com um buraco arredondado: a regra par-ímpar deixa o buraco sem tinta.
        var path = new PathF();
        path.AppendRoundedRectangle(rect, CornerRadius);
        path.AppendRoundedRectangle((float)_hole.X, (float)_hole.Y, (float)_hole.Width, (float)_hole.Height, 14);
        canvas.FillColor = Colors.Black.WithAlpha(0.62f);
        canvas.FillPath(path, WindingMode.EvenOdd);

        // Um anel fino na cor de destaque em volta do que está sendo explicado.
        canvas.StrokeColor = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        canvas.StrokeSize = 2;
        canvas.DrawRoundedRectangle((float)_hole.X, (float)_hole.Y, (float)_hole.Width, (float)_hole.Height, 14);
    }

    private static Style? Find(string key) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true ? value as Style : null;
}
// /snippet:control.spotlighttour
