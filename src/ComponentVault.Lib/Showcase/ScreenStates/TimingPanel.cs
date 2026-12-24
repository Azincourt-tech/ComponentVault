using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.ScreenStates;

/// <summary>Um cartão pequeno que carrega e conta por quanto tempo o esqueleto apareceu.</summary>
public class TimingPanel : ContentView
{
    private readonly SampleServer _server = new(TimeProvider.System);
    private readonly ScreenLoader<string> _loader;
    private readonly Label _status = new() { Text = "Escolha um tempo." };
    private long _shownAt;

    public TimingPanel(string title, LoadTimes times)
    {
        _loader = new(token => _server.GetAsync<string>(["R$ 1.250,00"], token), TimeProvider.System, times);
        _loader.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_loader.State)) OnStateChanged(); };

        var bones = new VerticalStackLayout { Spacing = 10, VerticalOptions = LayoutOptions.Center, Children = { Bone(64, 10), Bone(96, 16) } };
        var name = new Label { Text = "Saldo" };
        var value = new Label { Text = "R$ 1.250,00" };
        var content = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { name, value } };
        ShowWhen.SetIs(bones, nameof(ScreenState.Loading));
        ShowWhen.SetIs(content, nameof(ScreenState.Ready));
        var stage = new Grid { HeightRequest = 56, Children = { bones, content } };
        stage.SetBinding(ShowWhen.StateProperty, static (ScreenLoader<string> loader) => loader.State, source: _loader);

        var card = new Border { Padding = new Thickness(14, 6), Content = stage };
        card.SetDynamicResource(StyleProperty, "Card");
        var heading = new Label { Text = title };
        foreach (var label in new[] { name, heading, _status }) label.SetDynamicResource(StyleProperty, "BodySmall");
        value.SetDynamicResource(StyleProperty, "CardTitle");
        Content = new VerticalStackLayout { Spacing = 6, Children = { heading, card, _status } };
    }

    public void Start(double seconds)
    {
        _server.Time = TimeSpan.FromSeconds(seconds);
        _shownAt = 0;
        _loader.Reset();
        _status.Text = "Buscando…";
        _loader.LoadCommand.Execute(null);
    }

    private void OnStateChanged()
    {
        if (_loader.State == ScreenState.Loading) _shownAt = TimeProvider.System.GetTimestamp();
        if (_loader.State == ScreenState.Ready)
            _status.Text = _shownAt == 0 ? "Sem esqueleto." : $"Esqueleto por {TimeProvider.System.GetElapsedTime(_shownAt).TotalSeconds:0.0} s.";
    }

    private static Border Bone(double width, double height)
    {
        var bone = new Border { WidthRequest = width, HeightRequest = height, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = height / 2 }, HorizontalOptions = LayoutOptions.Start };
        bone.SetThemeColor(BackgroundColorProperty, "SurfaceHover");
        return bone;
    }
}
