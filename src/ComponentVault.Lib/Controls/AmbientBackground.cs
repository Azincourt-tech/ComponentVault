using ComponentVault.Lib.Theming;
using Microsoft.Maui.Layouts;

namespace ComponentVault.Lib.Controls;

// snippet:control.ambient
/// <summary>
/// Fundo ambiente em forma de galáxia: manchas de luz (gradientes radiais) que fluem como líquido,
/// como uma nebulosa, e um campo de estrelas que pisca e gira devagar. Cada mancha percorre a sua
/// curva, se deforma e gira, e as cores se misturam onde se cruzam. É o que dá leitura de vidro às
/// superfícies translúcidas por cima, sem desfoque.
/// As manchas vêm da paleta (AmbientBlue/Teal/Rose). O Vidro tem o movimento mais amplo; no Claro e
/// no Escuro ele é mais contido, para não disputar atenção com o conteúdo. As estrelas só aparecem
/// nos temas escuros.
/// <para>
/// Elas pendem de leve para o dedo ou o mouse (AmbientPull), e cada seção pode ter a sua composição de cores (Tone).
/// </para>
/// </summary>
public class AmbientBackground : AbsoluteLayout
{
    private const string FlowAnimation = "AmbientFlow";
    // Ciclo completo. As frequências de cada mancha são inteiras, então o fim encontra o começo sem salto.
    private const uint CycleMs = 42000;

    public static readonly BindableProperty ToneProperty = BindableProperty.Create(
        nameof(Tone), typeof(int), typeof(AmbientBackground), -1,
        propertyChanged: (b, _, _) => ((AmbientBackground)b).OnToneChanged());

    private readonly Blob[] _blobs;
    private readonly GraphicsView _stars;
    private readonly StarField _field = new();
    private double _intensity = 1;

    // No celular o desenho é mais leve: metade dos quadros e das estrelas. O fluxo é lento (42s por
    // volta), então ninguém nota a diferença, e a rolagem do conteúdo ganha folga.
    private static readonly bool IsMobile = OperatingSystem.IsAndroid();
    private static readonly int FrameStep = IsMobile ? 2 : 1;

    private double _time;
    private long _poseAt;
    private bool _pageVisible = true;
    private bool _windowActive = true;
    private Page? _page;
    private Window? _window;

    /// <param name="View">A mancha.</param>
    /// <param name="Area">Área da mancha, proporcional à página (x, y, largura, altura).</param>
    /// <param name="Pull">Quanto ela pende para o toque.</param>
    /// <param name="Fx">Voltas no eixo X por ciclo.</param>
    /// <param name="Fy">Voltas no eixo Y por ciclo.</param>
    /// <param name="Phase">Defasagem, para as manchas não andarem juntas.</param>
    /// <param name="Spin">Sentido e velocidade do giro (voltas por ciclo).</param>
    private sealed record Blob(Grid View, Rect Area, AmbientPull Pull, int Fx, int Fy, double Phase, int Spin)
    {
        /// <summary>Quanto esticar na vertical o quadrado da mancha para ela ocupar a área toda.</summary>
        public double Stretch { get; set; } = 1;

        /// <summary>Meio da mancha parada, na página.</summary>
        public Point Center { get; set; }
    }

    public AmbientBackground()
    {
        InputTransparent = true;
        CascadeInputTransparent = true;
        this.SetThemeColor(BackgroundColorProperty, "Ground");

        // Posição e tamanho proporcionais à página: x, y, largura, altura.
        _blobs =
        [
            new(Spot(), new Rect(-0.2, -0.25, 0.9, 0.8), new(0.18), 1, 2, 0.0, 1),
            new(Spot(), new Rect(1.2, 0.2, 0.75, 0.7), new(0.22), 2, 1, 2.1, -1),
            new(Spot(), new Rect(0.3, 1.25, 0.95, 0.75), new(0.18), 1, 3, 4.2, 1),
            // Quarta mancha, menor, que atravessa o meio e mistura as outras.
            new(Spot(), new Rect(0.55, 0.45, 0.6, 0.55), new(0.4), 3, 2, 1.0, -1),
        ];

        // As estrelas ficam por cima da nebulosa. O quadro é maior que a página (diagonal),
        // para o giro não deixar cantos vazios.
        _stars = new GraphicsView { Drawable = _field, InputTransparent = true, BackgroundColor = Colors.Transparent };
        SetLayoutFlags((IView)_stars, AbsoluteLayoutFlags.All);
        SetLayoutBounds((IView)_stars, new Rect(0.5, 0.5, 1.6, 1.6));
        Add(_stars);

        SizeChanged += (_, _) => PlaceBlobs();

        Loaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            ThemeColors.PaletteChanged += OnPaletteChanged;
            Paint();
            WatchVisibility();
            UpdateFlow();
        };
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            UnwatchVisibility();
            this.AbortAnimation(FlowAnimation);
        };
    }

    /// <summary>Composição de cores (<see cref="AmbientTones"/>): cada seção com a sua luz. Negativo é a do app.</summary>
    public int Tone
    {
        get => (int)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    private void OnToneChanged()
    {
        _time = AmbientTones.Start(Tone);
        if (!IsLoaded) return; // o Loaded pinta
        Paint();
        if (this.AbortAnimation(FlowAnimation)) UpdateFlow(); // recomeça do novo ponto
        else Pose(_time);
    }

    private Grid Spot()
    {
        // Grid aceita pincel no Background; BoxView pinta só a Color e ignora o degradê.
        var blob = new Grid { InputTransparent = true };
        Add(blob);
        return blob;
    }

    // A mancha é um quadrado esticado na vertical por ScaleY, e não um retângulo: no Android o raio
    // do degradê radial é medido pelo lado MAIOR, então num retângulo ele passava do lado menor e a
    // luz terminava numa borda reta. No quadrado, o degradê some antes da borda nas duas plataformas.
    private void PlaceBlobs()
    {
        if (Width <= 0 || Height <= 0) return;
        foreach (var blob in _blobs)
        {
            var (side, height) = (blob.Area.Width * Width, blob.Area.Height * Height);
            // Mesma conta da posição proporcional do AbsoluteLayout: a fração é do espaço que sobra.
            var centerX = (Width - side) * blob.Area.X + side / 2;
            var centerY = (Height - height) * blob.Area.Y + height / 2;
            SetLayoutBounds((IView)blob.View, new Rect(centerX - side / 2, centerY - side / 2, side, side));
            blob.Stretch = height / side;
            blob.Center = new Point(centerX, centerY);
        }
        Pose(_time);
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Paint();

    // Um Brush só pode ter um "pai" no MAUI: cada mancha recebe a SUA cópia do pincel da paleta,
    // senão a segunda tela (ou a segunda mancha) que usar o mesmo pincel fica sem nada.
    private void Paint()
    {
        var palette = VaultThemeManager.Current;
        _intensity = palette == VaultPalette.Glass ? 1.0 : 0.65;
        _field.Brightness = palette switch
        {
            VaultPalette.Glass => 1.0,
            VaultPalette.Dark => 0.7,
            _ => 0.0,
        };
        _stars.IsVisible = _field.Brightness > 0;
        _stars.Invalidate();

        for (var i = 0; i < _blobs.Length; i++)
        {
            _blobs[i].View.Background = Application.Current?.Resources.TryGetValue(AmbientTones.BrushKey(Tone, i), out var value) == true && value is GradientBrush source
                ? Clone(source)
                : null;
        }
    }

    private static RadialGradientBrush Clone(GradientBrush source)
    {
        var copy = new RadialGradientBrush
        {
            Center = (source as RadialGradientBrush)?.Center ?? new Point(0.5, 0.5),
            Radius = (source as RadialGradientBrush)?.Radius ?? 0.5,
        };
        foreach (var stop in source.GradientStops) copy.GradientStops.Add(new GradientStop(stop.Color, stop.Offset));
        return copy;
    }

    // O fundo só se move quando alguém o vê: a página coberta por outra e o app em segundo plano
    // param a animação, e ela continua de onde estava ao voltar.
    private void WatchVisibility()
    {
        UnwatchVisibility();
        for (Element? current = Parent; current is not null && _page is null; current = current.Parent) _page = current as Page;
        if (_page is not null)
        {
            _page.Appearing += OnPageAppearing;
            _page.Disappearing += OnPageDisappearing;
        }

        _window = Window;
        if (_window is not null)
        {
            _window.Resumed += OnWindowResumed;
            _window.Stopped += OnWindowStopped;
        }

        _pageVisible = _windowActive = true;
    }

    private void UnwatchVisibility()
    {
        if (_page is not null)
        {
            _page.Appearing -= OnPageAppearing;
            _page.Disappearing -= OnPageDisappearing;
        }
        if (_window is not null)
        {
            _window.Resumed -= OnWindowResumed;
            _window.Stopped -= OnWindowStopped;
        }
        _page = null;
        _window = null;
    }

    private void OnPageAppearing(object? sender, EventArgs e) { _pageVisible = true; UpdateFlow(); }

    private void OnPageDisappearing(object? sender, EventArgs e) { _pageVisible = false; UpdateFlow(); }

    private void OnWindowResumed(object? sender, EventArgs e)
    {
        // A pessoa pode ter mudado "remover animações" fora do app.
        ReducedMotion.Refresh();
        _windowActive = true;
        UpdateFlow();
    }

    private void OnWindowStopped(object? sender, EventArgs e) { _windowActive = false; UpdateFlow(); }

    private void UpdateFlow()
    {
        // Menos movimento pedido no sistema: as luzes ficam numa pose fixa, sem fluir.
        if (ReducedMotion.IsOn)
        {
            this.AbortAnimation(FlowAnimation);
            if (IsLoaded) Pose(_time);
            return;
        }

        var shouldFlow = IsLoaded && _pageVisible && _windowActive;
        if (!shouldFlow) this.AbortAnimation(FlowAnimation);
        else if (!this.AnimationIsRunning(FlowAnimation)) StartFlow();
    }

    private void StartFlow()
    {
        var frame = 0;
        var start = _time;
        var flow = new Animation(t =>
        {
            frame++;
            if (frame % FrameStep != 0) return;
            _time = (start + t) % 1;
            Pose(_time);

            // O brilho das estrelas muda devagar: redesenhar a cada 2 poses basta.
            if (_stars.IsVisible && frame % (FrameStep * 2) == 0) _stars.Invalidate();
        });
        flow.Commit(this, FlowAnimation, rate: 16, length: CycleMs, easing: Easing.Linear, repeat: () => true);
    }

    private void Pose(double t)
    {
        var angle = t * Math.PI * 2;
        var k = _intensity;

        // Depois de uma pausa, a luz continua de onde estava, sem dar um salto pelo tempo parado.
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        var seconds = Math.Min(System.Diagnostics.Stopwatch.GetElapsedTime(_poseAt, now).TotalSeconds, 0.1);
        _poseAt = now;
        var limit = Math.Min(Width, Height) * 0.17 * k; // mais que isto junta as luzes e tira contraste do texto

        // Translation, Scale e Rotation mexem só no desenho: nenhum quadro dispara layout.
        foreach (var b in _blobs)
        {
            var p = b.Phase;
            var (x, y) = (Math.Sin(angle * b.Fx + p) * Width * 0.16 * k, Math.Cos(angle * b.Fy + p * 1.3) * Height * 0.14 * k);
            if (ReducedMotion.IsOn) b.Pull.Reset();
            else b.Pull.Step(seconds, AmbientPointer.Position, b.Center.X + x, b.Center.Y + y, limit);
            b.View.TranslationX = x + b.Pull.X;
            b.View.TranslationY = y + b.Pull.Y;
            // Escalas fora de fase em X e Y: a mancha "respira" e se alonga como uma gota.
            b.View.ScaleX = 1 + Math.Sin(angle * 2 + p) * 0.22 * k;
            b.View.ScaleY = (1 + Math.Cos(angle * 3 + p * 0.7) * 0.18 * k) * b.Stretch;
            b.View.Rotation = (t * 360 * b.Spin + p * 57.3) % 360;
        }

        if (!_stars.IsVisible) return;
        // A galáxia dá 1/8 de volta por ciclo: perceptível só para quem repara.
        _stars.Rotation = t * 45;
        _field.Time = t;
    }

    /// <summary>Estrelas em posições fixas (semente constante), cada uma piscando no seu ritmo.</summary>
    private sealed class StarField : IDrawable
    {
        private readonly (float X, float Y, float Size, float Phase, int Speed, bool Warm)[] _stars;

        public double Time { get; set; }
        public double Brightness { get; set; } = 1;

        public StarField()
        {
            var random = new Random(7);
            _stars = new (float, float, float, float, int, bool)[IsMobile ? 70 : 140];
            for (var i = 0; i < _stars.Length; i++)
            {
                // Poucas estrelas grandes, muitas pequenas.
                var size = (float)(0.5 + Math.Pow(random.NextDouble(), 3) * 1.3);
                _stars[i] = ((float)random.NextDouble(), (float)random.NextDouble(), size,
                    (float)(random.NextDouble() * Math.PI * 2), random.Next(2, 7), random.NextDouble() < 0.3);
            }
        }

        public void Draw(ICanvas canvas, RectF rect)
        {
            if (Brightness <= 0) return;
            var angle = Time * Math.PI * 2;
            // Tons da própria paleta: a maioria quase branca, algumas puxando para o âmbar.
            var white = Color.FromArgb("#FFF6EC");
            var warm = Color.FromArgb("#FFBA08");
            foreach (var (x, y, size, phase, speed, isWarm) in _stars)
            {
                var twinkle = 0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(angle * speed + phase));
                // Só o ponto, sem halo: um halo translúcido sobre o fundo escuro vira um disco cinza.
                var alpha = (float)Math.Min(1, twinkle * Brightness * (0.55 + size / 3));
                canvas.FillColor = (isWarm ? warm : white).WithAlpha(alpha);
                canvas.FillCircle(rect.X + x * rect.Width, rect.Y + y * rect.Height, size);
            }
        }
    }
}
// /snippet:control.ambient
