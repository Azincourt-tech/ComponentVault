using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Speeches;

// snippet:control.micbutton
/// <summary>
/// Microfone redondo que mostra a escuta: parado, ligando, ouvindo (o halo cresce com a voz) e terminando.
/// Tocar de novo encerra a fala. Quem manda é a <see cref="VoiceEar"/>; o botão só a retrata.
/// </summary>
public class MicButton : ContentView
{
    private const string BreathAnimation = "MicBreath";
    private readonly Border _halo;
    private readonly Border _face;
    private readonly Grid _button;
    private readonly MauiIcon _icon;
    private VoiceEar? _ear;

    public MicButton() : this(36) { }

    public MicButton(double size)
    {
        _icon = new MauiIcon { Icon = FluentIcons.Mic24, IconSize = size * 0.5, HeightRequest = size * 0.55, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
        _halo = Circle(size);
        _halo.InputTransparent = true;
        _halo.Opacity = 0;
        _halo.SetThemeColor(BackgroundColorProperty, "Accent");
        _face = Circle(size);
        _face.Content = _icon;
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => { if (_ear is not null) await _ear.ToggleAsync(); };
        // O alvo do toque tem 48, e o halo cresce só até aí: dentro de um campo, passar disso seria cortado.
        var target = _button = new Grid { MinimumWidthRequest = 48, MinimumHeightRequest = 48, GestureRecognizers = { tap }, Children = { _halo, _face } };
        Content = target;
        HorizontalOptions = LayoutOptions.Center;
        Unloaded += (_, _) => this.AbortAnimation(BreathAnimation);
        Show();
    }

    /// <summary>O que este microfone faz, para o leitor de tela: "Buscar por voz".</summary>
    public string Description { get; set; } = "Falar";

    public VoiceEar? Ear
    {
        get => _ear;
        set
        {
            _ear = value;
            if (value is null) return;
            value.Changed += Show;
            value.Level += level => { if (!ReducedMotion.IsOn) _halo.Scale = 1.1 + level * 0.2; };
            Show();
        }
    }

    private static Border Circle(double size) => new()
    {
        WidthRequest = size, HeightRequest = size, StrokeThickness = 0, Padding = 0,
        StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
        HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
    };

    private void Show()
    {
        var state = _ear?.State ?? EarState.Idle;
        var on = state is EarState.Listening or EarState.Hearing;
        _face.SetThemeColor(BackgroundColorProperty, on ? "Accent" : "AccentTint");
        _icon.SetThemeColor(MauiIcon.IconColorProperty, on ? "OnAccent" : "AccentText");
        // Ligando ou terminando, o microfone fica apagado: falar agora não adianta.
        _face.Opacity = state is EarState.Starting or EarState.Finishing ? 0.55 : 1;
        _halo.Opacity = on ? 0.22 : 0;
        SemanticProperties.SetDescription(_button, state switch
        {
            EarState.Idle => Description,
            EarState.Starting => "Ligando o microfone",
            EarState.Finishing => "Terminando de ouvir",
            _ => "Ouvindo, terminar",
        });

        // Ninguém falou ainda: o halo respira, para mostrar que o microfone está ligado.
        this.AbortAnimation(BreathAnimation);
        if (state != EarState.Listening) return;
        if (ReducedMotion.IsOn) _halo.Scale = 1.2;
        else this.Animate(BreathAnimation, v => _halo.Scale = 1.2 + 0.1 * Math.Sin(v), 0, Math.PI * 2, length: 1800, repeat: () => _ear?.State == EarState.Listening);
    }
}
// /snippet:control.micbutton
