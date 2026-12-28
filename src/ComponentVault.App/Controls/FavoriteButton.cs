using System.Windows.Input;
using ComponentVault.Lib.Theming;

namespace ComponentVault.App.Controls;

/// <summary>
/// Estrela de favorito. No toque, ela salta e solta um anel; quando o estado chega de fora (a página abriu, a lista
/// reciclou a linha), só muda de cor.
/// <para>
/// É um desenho só, e não uma pilha de controles: há uma em cada linha do Catálogo, e montar um botão nativo por linha
/// fazia a rolagem engasgar no celular. No Windows, um botão transparente por cima cuida do teclado e do foco.
/// </para>
/// </summary>
public sealed class FavoriteButton : Grid
{
    public static readonly BindableProperty IsFavoriteProperty = BindableProperty.Create(
        nameof(IsFavorite), typeof(bool), typeof(FavoriteButton), false,
        propertyChanged: (b, _, _) => ((FavoriteButton)b).OnFavoriteChanged());

    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command), typeof(ICommand), typeof(FavoriteButton));

    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter), typeof(object), typeof(FavoriteButton));

    public static readonly BindableProperty ItemNameProperty = BindableProperty.Create(
        nameof(ItemName), typeof(string), typeof(FavoriteButton),
        propertyChanged: (b, _, _) => ((FavoriteButton)b).Describe());

    public static readonly BindableProperty HasFrameProperty = BindableProperty.Create(
        nameof(HasFrame), typeof(bool), typeof(FavoriteButton), false,
        propertyChanged: (b, _, n) => ((FavoriteButton)b)._star.HasFrame = (bool)n);

    private const double Target = 44; // alvo de toque
    private const uint PopLength = 380;
    private const string PopAnimation = "FavoritePop";

    private readonly StarView _star = new();
    private readonly View _touch; // quem recebe o toque e o leitor de tela
    private bool _touched;

    public FavoriteButton()
    {
        WidthRequest = HeightRequest = Target;
        Add(_star);
#if WINDOWS
        var button = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, Padding = 0, CornerRadius = (int)(Target / 2) };
        button.Clicked += (_, _) => Tap();
        Add(button);
        _touch = button;
#else
        // No próprio desenho: dentro de uma linha que também é tocável, o toque fica com a estrela.
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => Tap();
        _star.GestureRecognizers.Add(tap);
        _touch = _star;
#endif
        Describe();
    }

    public bool IsFavorite
    {
        get => (bool)GetValue(IsFavoriteProperty);
        set => SetValue(IsFavoriteProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Nome do componente, para o leitor de tela: numa lista, há uma estrela por linha.</summary>
    public string? ItemName
    {
        get => (string?)GetValue(ItemNameProperty);
        set => SetValue(ItemNameProperty, value);
    }

    /// <summary>Moldura redonda, como a do botão voltar.</summary>
    public bool HasFrame
    {
        get => (bool)GetValue(HasFrameProperty);
        set => SetValue(HasFrameProperty, value);
    }

    private void Tap()
    {
        _touched = true; // a mudança que vier agora é do toque, e merece o salto
        if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        _touched = false;
    }

    private void OnFavoriteChanged()
    {
        _star.IsFilled = IsFavorite;
        Describe();
        if (!_touched) return;
        SemanticScreenReader.Announce(IsFavorite ? "Nos favoritos" : "Fora dos favoritos");
        if (!ReducedMotion.IsOn) Pop();
    }

    private void Describe()
    {
        var name = string.IsNullOrEmpty(ItemName) ? "" : " " + ItemName;
        SemanticProperties.SetDescription(_touch, IsFavorite ? $"Tirar{name} dos favoritos" : $"Favoritar{name}");
#if WINDOWS
        ToolTipProperties.SetText(_touch, IsFavorite ? "Tirar dos favoritos" : "Favoritar");
#endif
    }

    private void Pop()
    {
        this.AbortAnimation(PopAnimation);
        var on = IsFavorite;
        new Animation(t =>
        {
            _star.StarScale = on ? 0.55 + (0.45 * Easing.SpringOut.Ease(t)) : 0.85 + (0.15 * Easing.CubicOut.Ease(t));
            _star.Ring = on ? t : 1;
            _star.Invalidate();
        }).Commit(this, PopAnimation, length: PopLength, finished: (_, _) => _star.Rest());
    }

    /// <summary>Moldura, anel e estrela num desenho só.</summary>
    private sealed class StarView : GraphicsView, IDrawable
    {
        // As cores são propriedades ligadas à paleta: trocar o tema redesenha, sem assinar um evento por linha.
        private static readonly BindableProperty OutlineProperty = Themed("Outline");
        private static readonly BindableProperty PlateProperty = Themed("Plate");
        private static readonly BindableProperty PlateStrokeProperty = Themed("PlateStroke");
        private static readonly BindableProperty AccentProperty = Themed("Accent");

        private static readonly PathF s_star = PathBuilder.Build("M12 2.8L14.85 8.6L21.2 9.5L16.6 14L17.7 20.3L12 17.3L6.3 20.3L7.4 14L2.8 9.5L9.15 8.6Z");

        private bool _hasFrame;

        public StarView()
        {
            Drawable = this;
            BackgroundColor = Colors.Transparent;
            this.SetThemeColor(OutlineProperty, "InkTertiary");
            this.SetThemeColor(AccentProperty, "Accent");
        }

        public double StarScale { get; set; } = 1;

        /// <summary>Ponto da onda do anel, de 0 a 1; em 1, ela já passou.</summary>
        public double Ring { get; set; } = 1;

        public bool IsFilled
        {
            get;
            set
            {
                if (field == value) return;
                field = value;
                Invalidate();
            }
        }

        public bool HasFrame
        {
            set
            {
                _hasFrame = value;
                if (value)
                {
                    this.SetThemeColor(PlateProperty, "Chrome");
                    this.SetThemeColor(PlateStrokeProperty, "ChromeStroke");
                }
                Invalidate();
            }
        }

        public void Rest()
        {
            (StarScale, Ring) = (1, 1);
            Invalidate();
        }

        public void Draw(ICanvas canvas, RectF rect)
        {
            canvas.Antialias = true;
            var (x, y) = (rect.Center.X, rect.Center.Y);
            var accent = GetValue(AccentProperty) as Color ?? Colors.OrangeRed;
            if (_hasFrame && GetValue(PlateProperty) is Color plate && GetValue(PlateStrokeProperty) is Color edge)
            {
                canvas.FillColor = plate;
                canvas.FillCircle(x, y, 20);
                canvas.StrokeColor = edge;
                canvas.StrokeSize = 1;
                canvas.DrawCircle(x, y, 19.5f);
            }
            if (Ring < 1)
            {
                canvas.StrokeColor = accent.WithAlpha((float)(0.9 * (1 - (Ring * Ring * Ring))));
                canvas.StrokeSize = 2;
                canvas.DrawCircle(x, y, (float)(17 * (0.4 + (0.85 * Easing.CubicOut.Ease(Ring)))));
            }

            canvas.SaveState();
            canvas.Translate(x, y);
            canvas.Scale((float)StarScale, (float)StarScale);
            canvas.Translate(-12, -12);
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeSize = 1.6f;
            canvas.StrokeColor = IsFilled ? accent : GetValue(OutlineProperty) as Color ?? Colors.Gray;
            if (IsFilled)
            {
                canvas.FillColor = accent;
                canvas.FillPath(s_star);
            }
            canvas.DrawPath(s_star);
            canvas.RestoreState();
        }

        private static BindableProperty Themed(string name) => BindableProperty.Create(
            name, typeof(Color), typeof(StarView), null, propertyChanged: (b, _, _) => ((StarView)b).Invalidate());
    }
}
