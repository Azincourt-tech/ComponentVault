using System.Diagnostics;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.camerapage
/// <summary>O que a tela da câmera oferece em cada uso. Sem nada, é a câmera completa com uma foto só.</summary>
public sealed record CameraOptions
{
    public bool Photo { get; init; } = true;
    public bool Video { get; init; } = true;

    /// <summary>Abre na câmera da frente.</summary>
    public bool Front { get; init; }

    /// <summary>Moldura na tela; a foto é cortada nela.</summary>
    public CameraGuide Guide { get; init; }

    /// <summary>Quantas capturas antes de fechar sozinha. Com mais de uma, aparece "Concluir".</summary>
    public int MaxShots { get; init; } = 1;

    public TimeSpan MaxVideo { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>Texto gravado na foto, com a data e a hora embaixo.</summary>
    public string? Stamp { get; init; }

    public string? Hint { get; init; }
}

/// <summary>
/// Câmera em tela cheia sobre o CameraView do Toolkit: foto e vídeo, zoom por pinça, foco no toque, flash,
/// temporizador, grade com nível, proporções, guias e revisão com filtros. A revisão fica em
/// <c>CameraPage.Review.cs</c>.
/// </summary>
public partial class CameraPage : ContentPage
{
    private static readonly (string Name, double Ratio)[] Ratios = [("4:3", 4 / 3d), ("1:1", 1), ("16:9", 16 / 9d)];

    private readonly CameraOptions _options;
    private readonly TaskCompletionSource<IReadOnlyList<CameraShot>> _result = new();
    private readonly List<CameraShot> _shots = [];
    private readonly CancellationTokenSource _closed = new();
    private readonly Stopwatch _clock = new();

    private readonly Grid _root = new() { BackgroundColor = Colors.Black, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None) };
    private readonly Grid _stageHost = new();
    private readonly Border _stage = new() { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }, BackgroundColor = Color.FromArgb("#111827"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Grid _live = new();
    private readonly CameraOverlay _overlay = new();
    private readonly Grid _white = new() { BackgroundColor = Colors.White, Opacity = 0, InputTransparent = true };
    private readonly Label _count = new() { TextColor = Colors.White, FontFamily = "JakartaBold", FontSize = 96, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, IsVisible = false, InputTransparent = true, Shadow = new Shadow { Radius = 12, Opacity = 0.6f } };
    private readonly HorizontalStackLayout _zooms = new() { Spacing = 6, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.End, Margin = new Thickness(0, 0, 0, 12) };
    private readonly Slider _exposure = new() { MinimumTrackColor = Colors.White, MaximumTrackColor = Color.FromArgb("#66FFFFFF"), ThumbColor = Color.FromArgb("#FFBA08") };
    private readonly Border _exposureBar = new() { IsVisible = false, HeightRequest = 44, Padding = new Thickness(14, 0, 4, 0), Margin = new Thickness(20, 12), StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 22 }, BackgroundColor = Color.FromArgb("#9903071E"), VerticalOptions = LayoutOptions.Start };
    private readonly Border _timePill;
    private readonly Label _time = White("0:00", 15, "JetBrainsMono");
    private readonly Label _hint = White("", 14);
    private readonly VerticalStackLayout _notice = new() { Spacing = 12, IsVisible = false, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Padding = 28 };

    private readonly Grid _top = new() { Padding = new Thickness(8, 8), ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
    private readonly HorizontalStackLayout _tools = new() { HorizontalOptions = LayoutOptions.Center, Spacing = 2 };
    private readonly Border _flash;
    private readonly Border _timer;
    private readonly Border _grid;
    private readonly Border _ratio;
    private readonly Button _done = new() { IsVisible = false, HeightRequest = 40, Padding = new Thickness(16, 0), CornerRadius = 20 };

    private readonly Grid _controls = new() { SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
    private readonly HorizontalStackLayout _modes = new() { Spacing = 6, HorizontalOptions = LayoutOptions.Center };
    private readonly ShutterButton _shutter = new();
    private readonly Border _side;
    private readonly Border _switch;

    private CameraView? _camera;
    private IReadOnlyList<CameraInfo> _cameras = [];
    private CancellationTokenSource? _countdown;
    private FileStream? _video;
    private string _videoPath = "";
    private CameraFlashMode _flashMode = CameraFlashMode.Off;
    private bool _videoMode;
    private int _delay;
    private int _ratioIndex;
    private double _zoom = 1;
    private bool? _wide;
    private bool _busy;
    private bool _recording;
    private bool _closing;
    private bool _starting;

    private CameraPage(CameraOptions options)
    {
        _options = options;
        _videoMode = !options.Photo;
        BackgroundColor = Colors.Black;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None);
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);

        _flash = Round(Icon(FluentIcons.FlashOff24), "Flash", NextFlash);
        _timer = Round(Icon(FluentIcons.Timer24), "Temporizador", NextTimer);
        _grid = Round(Icon(FluentIcons.Grid24), "Grade e nível", ToggleGrid);
        _ratio = Round(White(Ratios[0].Name, 14, "JakartaSemiBold"), "Proporção da foto", NextRatio);
        Accessible.SetState(_timer, "desligado");
        Accessible.SetRole(_grid, TouchRole.Toggle);
        Accessible.SetIsOn(_grid, false);
        Accessible.SetState(_ratio, Ratios[0].Name);
        _side = Round(Icon(FluentIcons.Image24), "Escolher da galeria", OnSideTapped, 52, "#33FFFFFF");
        _switch = Round(Icon(FluentIcons.CameraSwitch24, 26), "Trocar de câmera", SwitchCamera, 52, "#33FFFFFF");
        _timePill = new Border { IsVisible = false, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, BackgroundColor = Color.FromArgb("#D00000"), Padding = new Thickness(12, 4), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Content = _time };

        Build();
        Content = _root;
        SizeChanged += (_, _) => { if (!_closing) { Immersive.Set(true); Arrange(); } };
        _stageHost.SizeChanged += (_, _) => FitStage();
    }

    /// <summary>Abre a câmera e espera a pessoa terminar. Lista vazia quando ela desistiu.</summary>
    public static async Task<IReadOnlyList<CameraShot>> OpenAsync(INavigation navigation, CameraOptions? options = null)
    {
        var page = new CameraPage(options ?? new CameraOptions());
        await Theming.Modal.PushAsync(navigation, page);
        return await page._result.Task;
    }

    private void Build()
    {
        foreach (var tool in new[] { _flash, _timer, _grid, _ratio }) _tools.Add(tool);
        _done.BackgroundColor = Color.FromArgb("#E85D04");
        _done.TextColor = Colors.White;
        _done.FontFamily = "JakartaSemiBold";
        _done.Clicked += (_, _) => _ = CloseAsync();
        _top.Add(Round(Icon(FluentIcons.Dismiss24), "Fechar a câmera", () => _ = CancelAsync()));
        _top.Add(_tools, 1);
        _top.Add(_timePill, 1);
        _top.Add(_done, 2);

        _hint.HorizontalTextAlignment = TextAlignment.Center;
        _hint.LineBreakMode = LineBreakMode.WordWrap;
        _hint.Text = _options.Hint ?? "";
        _hint.InputTransparent = true;
        _hint.VerticalOptions = LayoutOptions.Start;
        _hint.Margin = new Thickness(24, 20, 24, 0);
        _overlay.Guide = _options.Guide;
        var light = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)] };
        light.Add(Icon(FluentIcons.WeatherSunny24, 20));
        light.Add(_exposure, 1);
        _exposureBar.Content = light;
        _exposure.ValueChanged += OnExposureChanged;
        SemanticProperties.SetDescription(_exposure, "Claridade");

        // Os gestos ficam na camada de cima: pinça para o zoom, toque para o foco.
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, e) => { if (e.GetPosition(_overlay) is { } point) _ = FocusAsync(point); };
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += (_, e) => { if (e.Status == GestureStatus.Running) SetZoom(_zoom * e.Scale); };
        SemanticProperties.SetDescription(_overlay, "Imagem da câmera");
        SemanticProperties.SetHint(_overlay, "Foca no meio");
        Accessible.SetActivate(_overlay, () => _ = FocusAsync(new Point(_overlay.Width / 2, _overlay.Height / 2)));
        _overlay.GestureRecognizers.Add(tap);
        _overlay.GestureRecognizers.Add(pinch);

        _stage.Content = new Grid { Children = { _live, _overlay, _hint, _exposureBar, _zooms, _count, _notice } };
        _stageHost.Add(_stage);

        if (_options is { Photo: true, Video: true })
        {
            _modes.Add(Mode("Foto", false));
            _modes.Add(Mode("Vídeo", true));
        }
        _shutter.Pressed += (_, _) => OnShutter();
        _controls.Add(_modes);
        _controls.Add(_side);
        _controls.Add(_shutter);
        _controls.Add(_switch);

        _root.Add(_top);
        _root.Add(_stageHost);
        _root.Add(_controls);
        _root.Add(_white);
        UpdateTools();
    }

    // Em pé, os botões ficam embaixo; deitado ou numa janela larga, à direita, para a imagem usar a altura toda.
    private void Arrange()
    {
        if (Width <= 0) return;
        var wide = Width > Height;
        if (_wide == wide) return;
        _wide = wide;
        _root.RowDefinitions = wide ? [new(GridLength.Auto), new(GridLength.Star)] : [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)];
        _root.ColumnDefinitions = wide ? [new(GridLength.Star), new(GridLength.Auto)] : [new(GridLength.Star)];
        Grid.SetRow(_stageHost, 1);
        Place(_controls, wide ? 0 : 2, wide ? 1 : 0, wide ? 2 : 1);
        foreach (var layer in new View?[] { _white, _review })
            if (layer is not null) { Grid.SetRowSpan(layer, 3); Grid.SetColumnSpan(layer, 2); }

        if (wide)
        {
            _controls.Padding = new Thickness(16, 16);
            _controls.RowSpacing = 0;
            _controls.ColumnDefinitions = [new(GridLength.Auto)];
            _controls.RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)];
            Place(_modes, 0, 0);
            Place(_switch, 1, 0);
            Place(_shutter, 2, 0);
            Place(_side, 3, 0);
        }
        else
        {
            _controls.Padding = new Thickness(16, 14, 16, 22);
            _controls.RowSpacing = 14;
            _controls.RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)];
            _controls.ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto), new(GridLength.Star)];
            Place(_modes, 0, 0, columns: 3);
            Place(_side, 1, 0);
            Place(_shutter, 1, 1);
            Place(_switch, 1, 2);
        }
        FitStage();
    }

    private static void Place(View view, int row, int column, int rows = 1, int columns = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetRowSpan(view, rows);
        Grid.SetColumnSpan(view, columns);
    }

    // A moldura tem a proporção da foto: o que aparece dentro dela é o que fica guardado.
    private void FitStage()
    {
        if (_stageHost.Width <= 0 || _stageHost.Height <= 0) return;
        var ratio = _videoMode ? 16 / 9d : _options.Guide != CameraGuide.None ? 4 / 3d : Ratios[_ratioIndex].Ratio;
        var (width, height) = PhotoFrames.Fit(_stageHost.Width, _stageHost.Height, _wide == true ? ratio : 1 / ratio);
        _stage.WidthRequest = Math.Floor(width);
        _stage.HeightRequest = Math.Floor(height);
        _overlay.Invalidate();
    }

    // ----- Abrir e fechar -----

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Immersive.Set(true);
        DeviceDisplay.Current.KeepScreenOn = true;
        if (Application.Current?.Windows.FirstOrDefault() is { } window)
        {
            window.Stopped -= OnAppStopped;
            window.Resumed -= OnAppResumed;
            window.Stopped += OnAppStopped;
            window.Resumed += OnAppResumed;
        }
        _ = StartAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_review is { IsVisible: true }) Retake();
        else _ = CancelAsync();
        return true;
    }

    private async Task StartAsync()
    {
        if (_camera is not null || _starting) return;
        _starting = true;
        try
        {
            if (!await CameraDevice.RequestAsync(sound: _videoMode))
            {
                // Em vídeo, a câmera pode estar liberada e faltar só o microfone.
                var onlySound = _videoMode && await Permissions.CheckStatusAsync<Permissions.Camera>() == PermissionStatus.Granted;
                ShowNotice(onlySound ? FluentIcons.MicOff24 : FluentIcons.CameraOff24, onlySound ? "Sem o microfone" : "Sem acesso à câmera",
                    onlySound ? "O vídeo é sempre gravado com som. Permita o microfone nos ajustes do aparelho e volte aqui."
                    : _videoMode ? "Para gravar, permita a câmera e o microfone nos ajustes do aparelho."
                    : "Permita a câmera nos ajustes do aparelho e volte aqui.", "Abrir ajustes", AppInfo.Current.ShowSettingsUI);
                return;
            }
            ShowStartingLater();
            var camera = new CameraView();
            _cameras = await camera.GetAvailableCameras(_closed.Token);
            var wanted = _options.Front ? CameraPosition.Front : CameraPosition.Rear;
            if ((_cameras.FirstOrDefault(c => c.Position == wanted) ?? _cameras.FirstOrDefault()) is not { } first)
            {
                ShowNotice(FluentIcons.CameraOff24, "Nenhuma câmera", "Este aparelho não tem câmera, ou ela está em uso por outro app.", null, null);
                return;
            }
            if (_closing) return;
            _notice.IsVisible = false;
            camera.ErrorOccurred += (_, e) => Dispatcher.Dispatch(() => ShowNotice(FluentIcons.CameraOff24, "A câmera não abriu", e.Exception.Message, null, null));
            camera.SelectedCamera = first;
            UseBestSize(camera, first);
            _camera = camera;
            _live.Add(camera);
            OnCameraChanged();
            StartLevel();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            ShowNotice(FluentIcons.CameraOff24, "A câmera não abriu", error.Message, null, null);
        }
        finally
        {
            _starting = false;
        }
    }

    // Há computadores em que a lista de câmeras demora segundos: sem aviso, parece que travou.
    private async void ShowStartingLater()
    {
        await Task.Delay(500);
        if (!_starting || _camera is not null || _closing) return;
        _notice.Clear();
        _notice.Add(new ActivityIndicator { IsRunning = true, Color = Colors.White, WidthRequest = 34, HeightRequest = 34, HorizontalOptions = LayoutOptions.Center });
        var text = White("Ligando a câmera…", 14);
        text.HorizontalTextAlignment = TextAlignment.Center;
        _notice.Add(text);
        _notice.IsVisible = true;
    }

    private static void UseBestSize(CameraView view, CameraInfo camera)
    {
        if (PhotoFrames.BestSize(camera.SupportedResolutions.Select(s => (s.Width, s.Height))) is { } size)
            view.ImageCaptureResolution = new Size(size.Width, size.Height);
    }

    // O sistema fecha a câmera com o app em segundo plano: a gravação acaba ali, e o que já foi gravado fica.
    private void OnAppStopped(object? sender, EventArgs e)
    {
        _countdown?.Cancel();
        if (_recording) _ = StopRecordingAsync();
        // Na revisão, o vídeo gravado toca em repetição: fora do app, o som dele seguiria sem botão para parar.
        _replays = _player?.CurrentState == CommunityToolkit.Maui.Core.MediaElementState.Playing;
        if (OperatingSystem.IsAndroid()) _player?.Pause();
    }

    // Voltou dos ajustes: tenta de novo com a permissão que a pessoa acabou de dar.
    private void OnAppResumed(object? sender, EventArgs e)
    {
        Immersive.Set(true);
        if (_camera is null && _notice.IsVisible) _ = StartAsync();
        if (_replays) _player?.Play();
    }

    private async Task CancelAsync()
    {
        if (_countdown is not null) { _countdown.Cancel(); return; }
        if (_recording) await StopRecordingAsync(keep: false);
        if (_shots.Count > 0 && !await DisplayAlertAsync("Descartar as capturas?", _shots.Count == 1 ? "A captura feita aqui será apagada." : $"As {_shots.Count} capturas feitas aqui serão apagadas.", "Descartar", "Continuar"))
        {
            Immersive.Set(true);
            return;
        }
        foreach (var shot in _shots) TryDelete(shot.Path);
        _shots.Clear();
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (_closing) return;
        _closing = true;
        _closed.Cancel();
        _countdown?.Cancel();
        StopLevel();
        CloseReviewPlayer();
        DeviceDisplay.Current.KeepScreenOn = false;
        if (Application.Current?.Windows.FirstOrDefault() is { } window)
        {
            window.Stopped -= OnAppStopped;
            window.Resumed -= OnAppResumed;
        }
        if (_camera is { } camera)
        {
            // Tirar da tela não basta: sem soltar o controle nativo, a luz da câmera continua acesa.
            try { camera.StopCameraPreview(); } catch (InvalidOperationException) { }
            _live.Clear();
            camera.Handler?.DisconnectHandler();
            _camera = null;
        }
        Immersive.Set(false);
        await Navigation.PopModalAsync(false);
        _result.TrySetResult([.. _shots]);
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { }
    }

    // ----- Ferramentas -----

    private bool IsFront => _camera?.SelectedCamera?.Position == CameraPosition.Front;

    private bool HasFlash => _camera?.SelectedCamera?.IsFlashSupported == true;

    // Sem flash na frente, a tela inteira branca ilumina o rosto.
    private bool UsesScreenFlash => IsFront && !HasFlash && !_videoMode;

    private void OnCameraChanged()
    {
        _zoom = 1;
        _exposureBar.IsVisible = false;
        _switch.IsVisible = _cameras.Count > 1;
        _zooms.Clear();
        if (_camera?.SelectedCamera is { } camera)
        {
            var max = Math.Min(camera.MaximumZoomFactor, 10);
            double[] steps = [.. new double[] { camera.MinimumZoomFactor, 1, 2, 5 }.Where(z => z >= camera.MinimumZoomFactor && z <= max).Distinct().Order()];
            if (steps.Length > 1) foreach (var step in steps) _zooms.Add(ZoomChip(step));
        }
        UpdateTools();
        MarkZoom();
    }

    private void UpdateTools()
    {
        _flash.IsVisible = HasFlash || UsesScreenFlash;
        _ratio.IsVisible = !_videoMode && _options.Guide == CameraGuide.None;
        _grid.IsVisible = _options.Guide == CameraGuide.None;
        _tools.IsVisible = !_recording;
        _timePill.IsVisible = _recording;
        _modes.IsVisible = !_recording && _modes.Count > 0 && _shots.Count == 0;
        _switch.Opacity = _side.Opacity = _recording ? 0 : 1;
        _switch.InputTransparent = _side.InputTransparent = _recording;
        _hint.IsVisible = !_recording && _hint.Text.Length > 0 && !_notice.IsVisible;
        _shutter.Video = _videoMode;
        _shutter.Recording = _recording;
        _done.IsVisible = _options.MaxShots > 1 && _shots.Count > 0 && !_recording;
        _done.Text = $"Concluir ({_shots.Count})";
        ((MauiIcon)_flash.Content!).Icon = _videoMode
            ? _camera?.IsTorchOn == true ? FluentIcons.Flashlight24 : FluentIcons.FlashlightOff24
            : _flashMode switch { CameraFlashMode.On => FluentIcons.Flash24, CameraFlashMode.Auto => FluentIcons.FlashAuto24, _ => FluentIcons.FlashOff24 };
        SemanticProperties.SetDescription(_flash, _videoMode ? "Lanterna" : "Flash");
        Accessible.SetState(_flash, _videoMode
            ? _camera?.IsTorchOn == true ? "ligada" : "desligada"
            : _flashMode switch { CameraFlashMode.On => "ligado", CameraFlashMode.Auto => "automático", _ => "desligado" });
        for (var i = 0; i < _modes.Count; i++)
        {
            var selected = i == 1 == _videoMode;
            var chip = (Border)_modes[i];
            chip.BackgroundColor = selected ? Color.FromArgb("#E85D04") : Colors.Transparent;
            Accessible.SetIsOn(chip, selected);
        }
    }

    private void NextFlash()
    {
        if (_camera is null) return;
        if (_videoMode) _camera.IsTorchOn = !_camera.IsTorchOn;
        else
        {
            _flashMode = _flashMode switch
            {
                CameraFlashMode.Off when !UsesScreenFlash => CameraFlashMode.Auto,
                CameraFlashMode.Off or CameraFlashMode.Auto => CameraFlashMode.On,
                _ => CameraFlashMode.Off,
            };
            if (HasFlash) _camera.CameraFlashMode = _flashMode;
        }
        UpdateTools();
    }

    private void NextTimer()
    {
        _delay = _delay switch { 0 => 3, 3 => 10, _ => 0 };
        var icon = (MauiIcon)_timer.Content!;
        icon.Icon = _delay switch { 3 => FluentIcons.Timer324, 10 => FluentIcons.Timer1024, _ => FluentIcons.Timer24 };
        icon.IconColor = _delay > 0 ? Color.FromArgb("#FFBA08") : Colors.White;
        Accessible.SetState(_timer, _delay > 0 ? $"{_delay} segundos" : "desligado");
    }

    private void ToggleGrid()
    {
        _overlay.ShowGrid = !_overlay.ShowGrid;
        ((MauiIcon)_grid.Content!).IconColor = _overlay.ShowGrid ? Color.FromArgb("#FFBA08") : Colors.White;
        Accessible.SetIsOn(_grid, _overlay.ShowGrid);
    }

    private void NextRatio()
    {
        _ratioIndex = (_ratioIndex + 1) % Ratios.Length;
        ((Label)_ratio.Content!).Text = Ratios[_ratioIndex].Name;
        Accessible.SetState(_ratio, Ratios[_ratioIndex].Name);
        FitStage();
    }

    private Border Mode(string name, bool video)
    {
        var chip = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }, HeightRequest = 36, Padding = new Thickness(18, 0), Content = White(name, 14, "JakartaSemiBold") };
        SemanticProperties.SetDescription(chip, name);
        Accessible.SetRole(chip, TouchRole.Choice);
        chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = SetModeAsync(video)) });
        return chip;
    }

    private async Task SetModeAsync(bool video)
    {
        if (_videoMode == video || _busy) return;
        // O microfone só é pedido aqui, quando faz sentido para a pessoa.
        if (video && !await CameraDevice.RequestAsync(sound: true))
        {
            if (await DisplayAlertAsync("Sem o microfone", "Para gravar vídeo, permita o microfone nos ajustes do aparelho.", "Abrir ajustes", "Agora não")) AppInfo.Current.ShowSettingsUI();
            Immersive.Set(true);
            return;
        }
        _videoMode = video;
        if (_camera is not null) _camera.IsTorchOn = false;
        UpdateTools();
        FitStage();
    }

    private void SwitchCamera()
    {
        if (_camera is not { } camera || _busy || _recording || _cameras.Count < 2) return;
        var index = 0;
        for (var i = 0; i < _cameras.Count; i++) if (_cameras[i].DeviceId == camera.SelectedCamera?.DeviceId) index = i;
        var next = _cameras[(index + 1) % _cameras.Count];
        camera.IsTorchOn = false;
        camera.CameraFlashMode = _flashMode = CameraFlashMode.Off;
        UseBestSize(camera, next);
        camera.SelectedCamera = next;
        if (!ReducedMotion.IsOn)
        {
            _switch.Rotation = 0;
            _ = _switch.RotateToAsync(180, 320, Easing.CubicOut);
        }
        SemanticScreenReader.Announce(CameraDevice.NameOf(next));
        OnCameraChanged();
    }

    // ----- Zoom, foco e claridade -----

    private Border ZoomChip(double value)
    {
        var chip = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 19 }, WidthRequest = 44, HeightRequest = 38, Padding = 0, Content = White("", 13, "JakartaSemiBold"), BindingContext = value };
        chip.Content!.HorizontalOptions = LayoutOptions.Center;
        Accessible.SetRole(chip, TouchRole.Choice);
        chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { Haptics.Tick(); SetZoom(value); }) });
        return chip;
    }

    private void SetZoom(double zoom)
    {
        if (_camera?.SelectedCamera is not { } camera) return;
        _zoom = Math.Clamp(zoom, camera.MinimumZoomFactor, Math.Min(camera.MaximumZoomFactor, 10));
        _camera.ZoomFactor = (float)_zoom;
        MarkZoom();
    }

    // O chip mais perto por baixo mostra o zoom exato: a pinça para em 1,7×, e o "1" passa a dizer isso.
    private void MarkZoom()
    {
        var active = _zooms.Children.Cast<Border>().LastOrDefault(c => (double)c.BindingContext <= _zoom + 0.01);
        foreach (var chip in _zooms.Children.Cast<Border>())
        {
            var on = chip == active;
            chip.BackgroundColor = Color.FromArgb(on ? "#CC03071E" : "#6603071E");
            var label = (Label)chip.Content!;
            label.TextColor = on ? Color.FromArgb("#FFBA08") : Colors.White;
            label.Text = $"{(on ? _zoom : (double)chip.BindingContext):0.#}×";
            SemanticProperties.SetDescription(chip, $"Zoom {label.Text}");
            Accessible.SetIsOn(chip, on);
        }
    }

    private async Task FocusAsync(Point point)
    {
        if (_camera is not { } camera || _countdown is not null) return;
        if (!await CameraDevice.FocusAsync(camera, point)) return;
        Haptics.Tick();
        _overlay.ShowFocus(point);
        if (_exposureBar.IsVisible || await CameraDevice.ExposureRangeAsync(camera) is not { } range || range.Max <= range.Min) return;
        // Maximum antes de Minimum: com o mínimo negativo, a ordem não importa; com positivo, o Slider recusaria.
        _exposure.Maximum = range.Max;
        _exposure.Minimum = range.Min;
        _exposure.Value = 0;
        _hint.IsVisible = false;
        _exposureBar.IsVisible = true;
        HideExposureLater();
    }

    private int _exposureStep;
    private int _exposureTouch;

    private void OnExposureChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_camera is null || !_exposureBar.IsVisible) return;
        HideExposureLater();
        var step = (int)Math.Round(e.NewValue);
        if (step == _exposureStep) return;
        _exposureStep = step;
        _ = CameraDevice.SetExposureAsync(_camera, step);
    }

    private async void HideExposureLater()
    {
        var touch = ++_exposureTouch;
        await Task.Delay(3500);
        if (touch != _exposureTouch || _closing) return;
        _exposureBar.IsVisible = false;
        UpdateTools();
    }

    // ----- Nível -----

    private void StartLevel()
    {
        if (!Accelerometer.Default.IsSupported || Accelerometer.Default.IsMonitoring) return;
        Accelerometer.Default.ReadingChanged += OnTilted;
        Accelerometer.Default.Start(SensorSpeed.UI);
    }

    private void StopLevel()
    {
        Accelerometer.Default.ReadingChanged -= OnTilted;
        if (Accelerometer.Default.IsSupported && Accelerometer.Default.IsMonitoring) Accelerometer.Default.Stop();
    }

    private void OnTilted(object? sender, AccelerometerChangedEventArgs e)
    {
        if (!_overlay.ShowGrid) return;
        var reading = e.Reading.Acceleration;
        _overlay.SetTilt(PhotoFrames.Tilt(reading.X, reading.Y, reading.Z));
    }

    // ----- Capturar -----

    private async void OnShutter()
    {
        if (_countdown is not null) { _countdown.Cancel(); return; } // tocar de novo desiste da contagem
        if (_recording) { await StopRecordingAsync(); return; }
        if (_camera is null || _busy) return;
        _busy = true;
        try
        {
            if (_delay > 0 && !await CountDownAsync()) return;
            if (_videoMode) await StartRecordingAsync();
            else await TakePhotoAsync();
        }
        catch (Exception error) when (!_closing)
        {
            SemanticScreenReader.Announce("Não deu certo. Tente de novo.");
            await DisplayAlertAsync("Não deu certo", error.Message, "OK");
            Immersive.Set(true);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            _busy = false;
            if (!_closing) UpdateTools();
        }
    }

    private async Task<bool> CountDownAsync()
    {
        _countdown = new CancellationTokenSource();
        try
        {
            _tools.IsVisible = false;
            _count.IsVisible = true;
            for (var left = _delay; left > 0; left--)
            {
                _count.Text = left.ToString();
                Haptics.Tick();
                if (left <= 3) SemanticScreenReader.Announce(_count.Text);
                if (!ReducedMotion.IsOn)
                {
                    _count.Scale = 1.3;
                    _ = _count.ScaleToAsync(1, 260, Easing.CubicOut);
                }
                await Task.Delay(1000, _countdown.Token);
            }
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            _count.IsVisible = false;
            _countdown.Dispose();
            _countdown = null;
        }
    }

    private async Task TakePhotoAsync()
    {
        var camera = _camera!;
        var screenFlash = UsesScreenFlash && _flashMode == CameraFlashMode.On;
        if (screenFlash)
        {
            _white.Opacity = 1;
            await Task.Delay(450); // tempo de a câmera se ajustar à luz da tela
        }
        Haptics.Confirm();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);
        limit.CancelAfter(TimeSpan.FromSeconds(12));
        Stream photo;
        try
        {
            photo = await camera.CaptureImage(limit.Token);
        }
        catch (OperationCanceledException) when (!_closing)
        {
            throw new TimeoutException("A câmera demorou demais para responder.");
        }
        finally
        {
            if (screenFlash) _white.Opacity = 0;
        }
        if (!screenFlash && !ReducedMotion.IsOn)
        {
            _white.Opacity = 0.7;
            _ = _white.FadeToAsync(0, 180);
        }

        // Na frente, a imagem ao vivo é um espelho; a foto sai como a pessoa se viu.
        var recipe = new PhotoRecipe(_stage.Width, _stage.Height, _overlay.GuideBox, IsFront && DeviceInfo.Platform == DevicePlatform.Android);
        CameraShot shot;
        await using (photo) shot = await PhotoLab.DevelopAsync(photo, recipe);
        await KeepOrReviewAsync(shot);
    }

    // Uma captura só passa pela revisão. Várias entram na pilha na hora, para não quebrar o ritmo.
    private async Task KeepOrReviewAsync(CameraShot shot)
    {
        if (_closing) { TryDelete(shot.Path); return; }
        if (_options.MaxShots <= 1) { await ReviewAsync(shot); return; }
        if (!shot.IsVideo && _options.Stamp is not null)
        {
            var plain = shot;
            shot = await PhotoLab.FinishAsync(shot, PhotoFilter.None, 0, StampText());
            if (shot != plain) TryDelete(plain.Path);
        }
        _shots.Add(shot);
        ShowLast();
        SemanticScreenReader.Announce($"{_shots.Count} de {_options.MaxShots}");
        if (_shots.Count >= _options.MaxShots) await CloseAsync();
    }

    private string? StampText() => _options.Stamp is { } text ? $"{text}\n{DateTime.Now:dd/MM/yyyy HH:mm}" : null;

    // A última captura aparece no lugar do botão da galeria.
    private void ShowLast()
    {
        var last = _shots.LastOrDefault();
        _side.Content = last is null
            ? Icon(FluentIcons.Image24)
            : last.IsVideo ? Icon(FluentIcons.Video24) : new Image { Source = ImageSource.FromFile(last.Path), Aspect = Aspect.AspectFill };
        SemanticProperties.SetDescription(_side, last is null ? "Escolher da galeria" : "Ver a última captura");
        if (last is null || ReducedMotion.IsOn) return;
        _side.Scale = 1.25;
        _ = _side.ScaleToAsync(1, 220, Easing.CubicOut);
    }

    private async void OnSideTapped()
    {
        if (_busy || _recording) return;
        if (_shots.LastOrDefault() is { } last) { await ReviewAsync(last, kept: true); return; }
        _busy = true;
        try
        {
            var picked = _videoMode
                ? (await MediaPicker.Default.PickVideosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.FirstOrDefault()
                : (await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.FirstOrDefault();
            if (picked is null) return;
            await using var stream = await picked.OpenReadAsync();
            if (_videoMode)
            {
                var path = CameraShot.NewPath("video", ".mp4");
                await using (var copy = File.Create(path)) await stream.CopyToAsync(copy);
                await KeepOrReviewAsync(new CameraShot(path, true));
            }
            else await KeepOrReviewAsync(await PhotoLab.DevelopAsync(stream, null));
        }
        catch (Exception error)
        {
            await DisplayAlertAsync("Não deu para abrir", error.Message, "OK");
        }
        finally
        {
            _busy = false;
            Immersive.Set(true);
        }
    }

    // ----- Vídeo -----

    private async Task StartRecordingAsync()
    {
        _videoPath = CameraShot.NewPath("video", ".mp4");
        _video = new FileStream(_videoPath, FileMode.Create, FileAccess.ReadWrite);
        try
        {
            await _camera!.StartVideoRecording(_video, _closed.Token);
        }
        catch
        {
            await _video.DisposeAsync();
            _video = null;
            TryDelete(_videoPath);
            throw;
        }
        Haptics.Confirm();
        _recording = true;
        _clock.Restart();
        UpdateTools();
        Dispatcher.StartTimer(TimeSpan.FromMilliseconds(100), () =>
        {
            if (!_recording) return false;
            _time.Text = $"{_clock.Elapsed:m\\:ss} / {_options.MaxVideo:m\\:ss}";
            _shutter.Progress = Math.Min(1, _clock.Elapsed / _options.MaxVideo);
            if (_clock.Elapsed < _options.MaxVideo) return true;
            _ = StopRecordingAsync(); // chegou ao limite
            return false;
        });
    }

    private async Task StopRecordingAsync(bool keep = true)
    {
        if (!_recording || _camera is not { } camera || _video is not { } file) return;
        _recording = false;
        _clock.Stop();
        Haptics.Confirm();
        _shutter.Progress = 0;
        UpdateTools();
        var length = 0L;
        try
        {
            await camera.StopVideoRecording(CancellationToken.None);
            length = file.Length;
        }
        catch (Exception error) when (keep && !_closing)
        {
            await DisplayAlertAsync("A gravação falhou", error.Message, "OK");
        }
        await file.DisposeAsync();
        _video = null;
        if (!keep || length == 0) { TryDelete(_videoPath); return; }
        await KeepOrReviewAsync(new CameraShot(_videoPath, true, Duration: _clock.Elapsed));
    }

    // ----- Peças -----

    private void ShowNotice(FluentIcons icon, string title, string text, string? action, Action? run)
    {
        _notice.Clear();
        _notice.Add(Icon(icon, 40));
        var heading = White(title, 18, "JakartaSemiBold");
        heading.HorizontalTextAlignment = TextAlignment.Center;
        _notice.Add(heading);
        var body = White(text, 14);
        body.HorizontalTextAlignment = TextAlignment.Center;
        body.LineBreakMode = LineBreakMode.WordWrap;
        body.Opacity = 0.85;
        _notice.Add(body);
        if (action is not null)
        {
            var button = new Button { Text = action, HorizontalOptions = LayoutOptions.Center };
            if (Application.Current!.Resources.TryGetValue("PrimaryButton", out var style)) button.Style = (Style)style;
            button.Clicked += (_, _) => run?.Invoke();
            _notice.Add(button);
        }
        _notice.IsVisible = true;
        _hint.IsVisible = false;
        SemanticScreenReader.Announce($"{title}. {text}");
    }

    internal static Label White(string text, double size, string family = "JakartaRegular") =>
        new() { Text = text, TextColor = Colors.White, FontSize = size, FontFamily = family, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };

    internal static MauiIcon Icon(FluentIcons icon, double size = 24) =>
        new() { Icon = icon, IconSize = size, HeightRequest = size, IconColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };

    internal static Border Round(View content, string description, Action tapped, double side = 46, string background = "#00000000")
    {
        var button = new Border { WidthRequest = side, HeightRequest = side, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = side / 2 }, BackgroundColor = Color.FromArgb(background), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Content = content };
        Motion.SetPress(button, true);
        SemanticProperties.SetDescription(button, description);
        button.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(tapped) });
        return button;
    }
}
// /snippet:control.camerapage
