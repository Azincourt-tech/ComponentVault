using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.holdtotalk
/// <summary>
/// Segurar para falar, como num rádio: ouve enquanto o dedo está no botão, envia ao soltar e desiste ao deslizar para
/// a esquerda. Um toque curto deixa ligado até o próximo toque, para quem não consegue manter o dedo na tela.
/// </summary>
public class HoldToTalk : GraphicsView, IDrawable
{
    /// <summary>Quanto o dedo precisa andar para a esquerda para desistir.</summary>
    public const double CancelDistance = 90;
    private const long ShortTap = 350;
    private VoiceEar? _ear;
    private float _startX;
    private long _pressedAt;
    private bool _pressed;
    private bool _endsOnRelease;
    private double _level;

    public HoldToTalk()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        (WidthRequest, HeightRequest) = (72, 72);
        // O gesto é do botão: sem isto, no Android a rolagem da página o tomaria no meio da fala.
        Drag.SetAxis(this, DragAxis.Both);
        StartInteraction += (_, e) => Press(e.Touches);
        DragInteraction += (_, e) => Slide(e.Touches);
        EndInteraction += (_, _) => Release();
        CancelInteraction += (_, _) => Leave();
        Loaded += (_, _) => ThemeColors.PaletteChanged += OnPaletteChanged;
        Unloaded += (_, _) => ThemeColors.PaletteChanged -= OnPaletteChanged;
        SemanticProperties.SetDescription(this, "Falar a mensagem");
        SemanticProperties.SetHint(this, "Ative para falar, e de novo para terminar");
        Accessible.SetRole(this, TouchRole.Button);
        Accessible.SetActivate(this, async () => { if (_ear is not null) await _ear.ToggleAsync(); });
    }

    /// <summary>De 0 a 1, o quanto falta para desistir, para a tela mostrar.</summary>
    public event EventHandler<double>? Sliding;

    public VoiceEar? Ear
    {
        get => _ear;
        set
        {
            _ear = value;
            if (value is null) return;
            value.Changed += () => { if (!value.IsOn) _level = 0; Accessible.SetState(this, value.IsOn ? "ouvindo" : null); Invalidate(); };
            value.Level += level => { _level = level; Invalidate(); };
        }
    }

    private async void Press(PointF[] touches)
    {
        if (_ear is null || touches.Length == 0) return;
        (_pressed, _startX, _pressedAt) = (true, touches[0].X, Environment.TickCount64);
        _endsOnRelease = _ear.IsOn;
        if (_endsOnRelease) return;
        Haptics.Tick();
        await _ear.StartAsync();
    }

    private void Slide(PointF[] touches)
    {
        if (!_pressed || _ear is null || touches.Length == 0) return;
        var gone = Math.Clamp((_startX - touches[0].X) / CancelDistance, 0, 1);
        Sliding?.Invoke(this, gone);
        if (gone < 1) return;
        Haptics.Confirm();
        Leave();
    }

    private async void Release()
    {
        if (!_pressed || _ear is null) return;
        _pressed = false;
        Sliding?.Invoke(this, 0);
        // Toque curto no microfone desligado: fica ligado, sem precisar segurar.
        if (!_endsOnRelease && Environment.TickCount64 - _pressedAt < ShortTap) return;
        await _ear.StopAsync();
    }

    private void Leave()
    {
        _pressed = false;
        Sliding?.Invoke(this, 0);
        _ear?.Cancel();
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        var on = _ear?.State is EarState.Listening or EarState.Hearing;
        var center = rect.Center;
        var accent = ThemeColors.Resolve("Accent", Colors.OrangeRed);
        if (on)
        {
            canvas.FillColor = accent.WithAlpha(0.22f);
            canvas.FillCircle(center, 28 + (float)_level * 8);
        }

        canvas.FillColor = _ear?.IsOn == true && !on ? accent.WithAlpha(0.55f) : accent;
        canvas.FillCircle(center, 26);
        VoiceOrb.Microphone(canvas, center, 12, ThemeColors.Resolve("OnAccent", Colors.Black));
    }

    private void OnPaletteChanged(object? sender, AppThemeChangedEventArgs e) => Invalidate();
}
// /snippet:control.holdtotalk
