using ComponentVault.Lib.Theming;

namespace ComponentVault.Lib.Showcase.MediaCarousels;

// snippet:control.storyprogress
/// <summary>
/// Barra de progresso no estilo dos stories: um traço por slide. Os já vistos ficam cheios, o atual
/// enche durante <see cref="SlideDuration"/> e, no fim, <see cref="Completed"/> avisa que é hora de passar.
/// Pausar guarda o ponto, e tocar de novo segue dali.
/// <para>
/// Com "reduzir movimento" ligado, nada passa sozinho: o traço atual aparece cheio e quem usa avança à mão.
/// </para>
/// </summary>
public class StoryProgress : GraphicsView, IDrawable
{
    private const string Run = "StoryRun";
    private int _count = 1;
    private double _progress;

    public StoryProgress()
    {
        Drawable = this;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        HeightRequest = 3;
        Unloaded += (_, _) => Pause();
    }

    /// <summary>O traço atual chegou ao fim.</summary>
    public event EventHandler? Completed;

    /// <summary>De 0 a 1, a cada quadro: para o slide se mover junto (ex.: um zoom lento).</summary>
    public event EventHandler<double>? Advanced;

    public int Count
    {
        get => _count;
        set { _count = Math.Max(1, value); Invalidate(); }
    }

    public int Index { get; private set; }

    public TimeSpan SlideDuration { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Vai para um slide, com o traço dele vazio. Tocando, continua tocando.</summary>
    public void Show(int index)
    {
        var running = this.AnimationIsRunning(Run);
        this.AbortAnimation(Run);
        Index = Math.Clamp(index, 0, Count - 1);
        Advance(0);
        if (running) Play();
    }

    public void Play()
    {
        if (ReducedMotion.IsOn || this.AnimationIsRunning(Run)) return;

        var remaining = (uint)Math.Max(1, SlideDuration.TotalMilliseconds * (1 - _progress));
        this.Animate(Run, Advance, _progress, 1, length: remaining, easing: Easing.Linear,
            finished: (_, cancelled) => { if (!cancelled) Completed?.Invoke(this, EventArgs.Empty); });
    }

    public void Pause() => this.AbortAnimation(Run);

    private void Advance(double progress)
    {
        _progress = progress;
        Invalidate();
        Advanced?.Invoke(this, progress);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        const float gap = 4;
        var width = (rect.Width - gap * (Count - 1)) / Count;
        var radius = rect.Height / 2;

        for (var i = 0; i < Count; i++)
        {
            var x = rect.X + i * (width + gap);
            canvas.FillColor = Colors.White.WithAlpha(0.38f);
            canvas.FillRoundedRectangle(x, rect.Y, width, rect.Height, radius);

            var filled = i < Index ? 1 : i > Index ? 0 : ReducedMotion.IsOn ? 1 : _progress;
            if (filled <= 0) continue;

            // Nunca mais estreito que a altura: a ponta arredondada não vira um risco.
            canvas.FillColor = Colors.White;
            canvas.FillRoundedRectangle(x, rect.Y, Math.Max(rect.Height, (float)(width * filled)), rect.Height, radius);
        }
    }
}
// /snippet:control.storyprogress
