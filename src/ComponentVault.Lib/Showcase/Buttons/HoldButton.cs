using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Buttons;

// snippet:control.holdbutton
/// <summary>
/// Botão de "segurar para confirmar": para ações destrutivas, em vez de um diálogo "Tem certeza?".
/// Enquanto o dedo (ou o mouse) fica pressionado, um preenchimento cruza o botão; soltar antes
/// desfaz o preenchimento, e chegar ao fim confirma. O texto diz o que fazer e o que aconteceu.
/// A lixeira acompanha: a tampa se abre com o tempo segurado, ela treme perto do fim e vira um "certo".
/// </summary>
public class HoldButton : ContentView, IDrawable
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(HoldButton), "Segure para excluir",
        propertyChanged: (b, _, _) => ((HoldButton)b).UpdateLabel());

    public static readonly BindableProperty DoneTextProperty = BindableProperty.Create(
        nameof(DoneText), typeof(string), typeof(HoldButton), "Excluído");

    public static readonly BindableProperty HoldDurationProperty = BindableProperty.Create(
        nameof(HoldDuration), typeof(uint), typeof(HoldButton), 1200u);

    private const string FillAnimation = "HoldFill";
    private const string CheckAnimation = "HoldCheck";
    private readonly GraphicsView _canvas;
    private readonly GraphicsView _icon;
    private readonly Label _label;
    private double _progress;
    private double _check; // quanto do "certo" já foi desenhado
    private bool _done;

    public event EventHandler? Confirmed;

    public HoldButton()
    {
        _canvas = new GraphicsView { Drawable = this, BackgroundColor = Colors.Transparent };
        _canvas.StartInteraction += (_, _) => Press();
        _canvas.EndInteraction += (_, _) => Release();
        _canvas.CancelInteraction += (_, _) => Release();

        _label = new Label
        {
            FontFamily = "JakartaSemiBold",
            FontSize = 15,
            VerticalOptions = LayoutOptions.Center,
        };
        _icon = new GraphicsView
        {
            Drawable = new HoldIcon(this), BackgroundColor = Colors.Transparent,
            WidthRequest = 32, HeightRequest = 32, VerticalOptions = LayoutOptions.Center,
        };

        HeightRequest = 52;
        var face = new HorizontalStackLayout
        {
            Spacing = 4, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            InputTransparent = true, Children = { _icon, _label },
        };
        Content = new Grid { Children = { _canvas, face } };
        // Segurar não existe no leitor de tela nem no teclado, e um toque só tiraria a proteção: ali são dois.
        SemanticProperties.SetHint(this, "Ative duas vezes para confirmar");
        Accessible.SetRole(this, TouchRole.Button);
        Accessible.SetActivate(this, ConfirmByTouch);
        Accessible.Hide(_canvas);
        Accessible.Hide(face);
        UpdateLabel();

        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) =>
        {
            ThemeColors.PaletteChanged -= OnPaletteChanged;
            this.AbortAnimation(FillAnimation);
            this.AbortAnimation(CheckAnimation);
        };
    }

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public string DoneText { get => (string)GetValue(DoneTextProperty); set => SetValue(DoneTextProperty, value); }

    /// <summary>Quanto tempo segurar até confirmar, em milissegundos.</summary>
    public uint HoldDuration { get => (uint)GetValue(HoldDurationProperty); set => SetValue(HoldDurationProperty, value); }

    /// <summary>Volta ao estado inicial (para usar de novo).</summary>
    public void Reset()
    {
        this.AbortAnimation(CheckAnimation);
        _done = false;
        _progress = _check = 0;
        UpdateLabel();
        Redraw();
    }

    // Segurando: o preenchimento corre do ponto atual até o fim, no tempo que falta.
    private void Press()
    {
        if (_done) return;
        this.AbortAnimation(FillAnimation);
        var remaining = (uint)Math.Max(1, HoldDuration * (1 - _progress));
        this.Animate(FillAnimation, v => { _progress = v; Redraw(); }, _progress, 1, length: remaining, easing: Easing.Linear,
            finished: (_, cancelled) => { if (!cancelled && _progress >= 0.999) Complete(); });
    }

    // Soltou antes do fim: o preenchimento volta rápido, sem confirmar nada.
    private void Release()
    {
        if (_done) return;
        this.AbortAnimation(FillAnimation);
        this.Animate(FillAnimation, v => { _progress = v; Redraw(); }, _progress, 0, length: 260, easing: Easing.CubicOut);
    }

    private void ConfirmByTouch()
    {
        if (_done) return;
        var armed = Environment.TickCount64 - _askedAt < 6000;
        _askedAt = Environment.TickCount64;
        if (armed) Complete();
        else SemanticScreenReader.Announce("Ative de novo para confirmar");
    }

    private long _askedAt = -6000;

    private void Complete()
    {
        _done = true;
        _progress = 1;
        UpdateLabel();
        if (ReducedMotion.IsOn) _check = 1;
        else this.Animate(CheckAnimation, v => { _check = v; Redraw(); }, 0, 1, length: 420, easing: Easing.CubicInOut);
        Redraw();
        SemanticScreenReader.Announce(DoneText);
        Haptics.Confirm();
        Confirmed?.Invoke(this, EventArgs.Empty);
        Pulse();
    }

    // Um "pulo" curto confirma o gesto também para quem não está lendo o texto.
    private async void Pulse()
    {
        await this.ScaleToAsync(1.03, 90, Easing.CubicOut);
        await this.ScaleToAsync(1, 120, Easing.CubicIn);
    }

    private void UpdateLabel()
    {
        _label.Text = _done ? DoneText : Text;
        if (_done) _label.TextColor = Colors.White; // sobre o preenchimento sólido de perigo
        else _label.SetThemeColor(Label.TextColorProperty, "DangerText");
        SemanticProperties.SetDescription(this, _label.Text);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var radius = rect.Height / 2;
        var danger = ThemeColors.Resolve("Danger", Colors.Red);

        // Trilha: tom de perigo bem leve, com contorno fino.
        canvas.FillColor = ThemeColors.Resolve("DangerTint", Colors.MistyRose);
        canvas.FillRoundedRectangle(rect, radius);
        canvas.StrokeColor = danger.WithAlpha(0.35f);
        canvas.StrokeSize = 1;
        canvas.DrawRoundedRectangle(rect.Inflate(-0.5f, -0.5f), radius);

        if (_progress <= 0.001) return;

        // Preenchimento: da esquerda para a direita, recortado pela forma do botão.
        canvas.SaveState();
        var path = new PathF();
        path.AppendRoundedRectangle(rect, radius);
        canvas.ClipPath(path);
        canvas.FillColor = _done ? danger : danger.WithAlpha(0.28f);
        canvas.FillRectangle(rect.X, rect.Y, (float)(rect.Width * _progress), rect.Height);
        canvas.RestoreState();
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e)
    {
        UpdateLabel();
        Redraw();
    }

    private void Redraw()
    {
        _canvas.Invalidate();
        _icon.Invalidate();
    }

    /// <summary>A lixeira e o "certo", num quadro de 24 por 24 com folga em volta: a tampa aberta sai dele. Para outra ação, troque o desenho daqui.</summary>
    private sealed class HoldIcon(HoldButton button) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            canvas.Scale(rect.Width / 32, rect.Height / 32);
            canvas.Translate(4, 4);
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeColor = button._done ? Colors.White : ThemeColors.Resolve("DangerText", Colors.Red);

            var held = (float)button._progress;
            var check = (float)button._check;
            if (check < 0.4f)
            {
                canvas.SaveState();
                canvas.StrokeSize = 1.8f;
                canvas.Alpha = 1 - check / 0.4f;
                if (!button._done && !ReducedMotion.IsOn) canvas.Rotate(MathF.Sin(held * 70) * held * 6, 12, 13);
                DrawBin(canvas, open: button._done ? 0 : held * 30);
                canvas.RestoreState();
            }
            if (check > 0.25f) DrawCheck(canvas, (check - 0.25f) / 0.75f);
        }

        private static void DrawBin(ICanvas canvas, float open)
        {
            var body = new PathF(6, 7);
            body.LineTo(6.9f, 18.4f);
            body.QuadTo(7.1f, 20, 8.7f, 20);
            body.LineTo(15.3f, 20);
            body.QuadTo(16.9f, 20, 17.1f, 18.4f);
            body.LineTo(18, 7);
            canvas.DrawPath(body);
            canvas.DrawLine(10, 11, 10, 16);
            canvas.DrawLine(14, 11, 14, 16);

            // A tampa gira na dobradiça, à direita.
            canvas.Rotate(open, 19, 7);
            canvas.DrawLine(4, 7, 20, 7);
            var handle = new PathF(9, 7);
            handle.LineTo(9, 5.2f);
            handle.QuadTo(9, 4, 10.2f, 4);
            handle.LineTo(13.8f, 4);
            handle.QuadTo(15, 4, 15, 5.2f);
            handle.LineTo(15, 7);
            canvas.DrawPath(handle);
        }

        // Os dois traços do "certo", na ordem em que a mão os faria: o curto leva um terço do tempo.
        private static void DrawCheck(ICanvas canvas, float part)
        {
            canvas.StrokeSize = 2.4f;
            var (first, second) = (Math.Clamp(part * 3, 0, 1), Math.Clamp((part - 1 / 3f) * 1.5f, 0, 1));
            canvas.DrawLine(5, 12.8f, 5 + 4.6f * first, 12.8f + 4.6f * first);
            if (second > 0) canvas.DrawLine(9.6f, 17.4f, 9.6f + 9.4f * second, 17.4f - 9.4f * second);
        }
    }
}
// /snippet:control.holdbutton
