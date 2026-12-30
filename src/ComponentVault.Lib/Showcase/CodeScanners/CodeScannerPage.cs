using System.Diagnostics;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Showcase.Cameras;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using ZXing;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.codescannerpage
/// <summary>A resposta do app para um código lido: vale, já tinha passado ou não serve.</summary>
public enum ScanVerdict { Accept, Repeat, Reject }

/// <param name="Text">O que mostrar: o nome do produto, de quem é o bilhete ou por que não serve.</param>
public sealed record ScanReply(ScanVerdict Verdict, string Text);

/// <summary>Um código aceito e quantas vezes foi contado.</summary>
public sealed record ScanEntry(ScannedCode Code, string Name, int Count);

/// <summary>O que o leitor faz em cada uso. Sem nada, lê o primeiro código que aparecer e fecha.</summary>
public sealed record ScanOptions
{
    /// <summary>Quais tipos ler. Nulo lê todos os comuns.</summary>
    public IReadOnlyList<BarcodeFormat>? Formats { get; init; }

    /// <summary>Guia comprida, para barras longas. Em pé, ela fica vertical: basta virar o celular.</summary>
    public bool Long { get; init; }

    /// <summary>Continua lendo até a pessoa concluir.</summary>
    public bool Continuous { get; init; }

    /// <summary>Com <see cref="Continuous"/>: ler de novo soma mais um.</summary>
    public bool Counting { get; init; }

    /// <summary>Marca todos os códigos da imagem e espera a pessoa escolher um.</summary>
    public bool Choose { get; init; }

    public string Hint { get; init; } = "Aponte para um código";

    /// <summary>Confere cada código com a regra do app. Nulo aceita tudo.</summary>
    public Func<ScannedCode, ScanReply>? Check { get; init; }
}

/// <summary>
/// Leitor em tela cheia sobre o CameraView do Toolkit. Os quadros vêm do <see cref="CodeWatcher"/>, e o
/// <see cref="CodeReader"/> procura só dentro da guia. Quem não consegue usar a câmera lê de uma imagem ou digita.
/// </summary>
public class CodeScannerPage : ContentPage
{
    /// <summary>O que o fluxo de leitura precisa saber da tela. Trocado inteiro, porque é lido de outra thread.</summary>
    private sealed record Region(double Width, double Height, PhotoBox Area, bool Mirrored);

    private readonly ScanOptions _options;
    private readonly CodeReader _reader;
    private readonly ScanGate _gate = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly TaskCompletionSource<IReadOnlyList<ScanEntry>> _result = new();
    private readonly CancellationTokenSource _closed = new();
    private readonly List<ScanEntry> _entries = [];
    private readonly Dictionary<string, (ScannedCode Code, Rect Box, TimeSpan Seen, long Frame)> _choices = [];

    private readonly Grid _root = new() { BackgroundColor = Colors.Black, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None) };
    private readonly Grid _live = new();
    private readonly ScanOverlay _overlay = new();
    private readonly Grid _line = new() { HeightRequest = 2, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start, InputTransparent = true, IsVisible = false };
    private readonly Grid _top = new() { Padding = new Thickness(8), ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], VerticalOptions = LayoutOptions.Start, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
    private readonly Label _hint = CameraPage.White("", 15, "JakartaMedium");
    private readonly Button _done = new() { IsVisible = false, HeightRequest = 44, Padding = new Thickness(18, 0), CornerRadius = 22, BackgroundColor = Color.FromArgb("#E85D04"), TextColor = Colors.White, FontFamily = "JakartaSemiBold", VerticalOptions = LayoutOptions.Center };
    private readonly VerticalStackLayout _bottom = new() { Spacing = 12, Padding = new Thickness(12, 0, 12, 14), VerticalOptions = LayoutOptions.End, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
    private readonly Border _reply;
    private readonly MauiIcon _replyIcon = CameraPage.Icon(FluentIcons.CheckmarkCircle24, 24);
    private readonly Label _replyText = CameraPage.White("", 15, "JakartaSemiBold");
    private readonly Border _panel;
    private readonly VerticalStackLayout _rows = new();
    private readonly HorizontalStackLayout _tools = new() { Spacing = 14, HorizontalOptions = LayoutOptions.Center };
    private readonly Border _torch;
    private readonly Border _zoomButton;
    private readonly Border _switch;
    private readonly VerticalStackLayout _notice = new() { Spacing = 12, IsVisible = false, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Padding = 28, MaximumWidthRequest = 420 };

    private CameraView? _camera;
    private CodeWatcher? _watcher;
    private IReadOnlyList<CameraInfo> _cameras = [];
    private volatile Region? _region;
    private volatile bool _paused;
    private long _frames;
    private double _zoom = 1;
    private int _replies;
    private (string Text, TimeSpan At) _seen;
    private bool _starting;
    private bool _closing;

    private CodeScannerPage(ScanOptions options)
    {
        _options = options;
        _reader = new CodeReader(options.Formats);
        BackgroundColor = Colors.Black;
        SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None);
        Shell.SetPresentationMode(this, PresentationMode.ModalNotAnimated);

        _torch = Tool(FluentIcons.FlashlightOff24, "Lanterna", ToggleTorch);
        Accessible.SetRole(_torch, TouchRole.Toggle);
        Accessible.SetIsOn(_torch, false);
        _zoomButton = Tool(FluentIcons.ZoomIn24, "Zoom", () => SetZoom(_zoom < 1.9 ? 2 : 1));
        Accessible.SetState(_zoomButton, "1×");
        _zoomButton.Content = CameraPage.White("1×", 15, "JakartaSemiBold");
        _switch = Tool(FluentIcons.CameraSwitch24, "Trocar de câmera", SwitchCamera);
        _reply = new Border { IsVisible = false, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 18 }, Padding = new Thickness(16, 12), HorizontalOptions = LayoutOptions.Center };
        _panel = new Border { IsVisible = false, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 22 }, BackgroundColor = Color.FromArgb("#E603071E"), Padding = new Thickness(0, 6) };

        Build();
        Content = _root;
        SizeChanged += (_, _) => { if (!_closing) Immersive.Set(true); };
        _overlay.SizeChanged += (_, _) => Arrange();
        _top.SizeChanged += (_, _) => Arrange();
        _bottom.SizeChanged += (_, _) => Arrange();
    }

    /// <summary>Abre o leitor e espera. Lista vazia quando a pessoa desistiu.</summary>
    public static async Task<IReadOnlyList<ScanEntry>> OpenAsync(INavigation navigation, ScanOptions? options = null)
    {
        var page = new CodeScannerPage(options ?? new ScanOptions());
        await Theming.Modal.PushAsync(navigation, page);
        return await page._result.Task;
    }

    private void Build()
    {
        _overlay.Ratio = _options.Choose ? 0 : 1;
        _hint.Text = _options.Hint;
        _hint.HorizontalTextAlignment = TextAlignment.Center;
        _hint.LineBreakMode = LineBreakMode.WordWrap;
        _done.Clicked += (_, _) => _ = CloseAsync();
        _top.Add(CameraPage.Round(CameraPage.Icon(FluentIcons.Dismiss24), "Fechar o leitor", () => _ = CancelAsync(), 48, "#6603071E"));
        _top.Add(_hint, 1);
        _top.Add(_done, 2);

        _line.Background = new LinearGradientBrush([new GradientStop(Colors.Transparent, 0), new GradientStop(Color.FromArgb("#FFBA08"), 0.5f), new GradientStop(Colors.Transparent, 1)], new Point(0, 0), new Point(1, 0));

        var reply = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 10 };
        _replyText.LineBreakMode = LineBreakMode.WordWrap;
        reply.Add(_replyIcon);
        reply.Add(_replyText, 1);
        _reply.Content = reply;
        _panel.Content = new ScrollView { Content = _rows, MaximumHeightRequest = 216 };

        _tools.Add(_torch);
        _tools.Add(_zoomButton);
        _tools.Add(Tool(FluentIcons.Image24, "Ler de uma imagem", () => _ = PickAsync()));
        _tools.Add(Tool(FluentIcons.Keyboard24, "Digitar o código", () => _ = TypeAsync()));
        _tools.Add(_switch);
        _torch.IsVisible = _zoomButton.IsVisible = _switch.IsVisible = false;
        _bottom.Add(_reply);
        _bottom.Add(_panel);
        _bottom.Add(_tools);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, e) => { if (e.GetPosition(_overlay) is { } point) OnTapped(point); };
        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += (_, e) => { if (e.Status == GestureStatus.Running) SetZoom(_zoom * e.Scale); };
        SemanticProperties.SetDescription(_overlay, "Imagem da câmera");
        SemanticProperties.SetHint(_overlay, "Foca no meio");
        Accessible.SetActivate(_overlay, () => OnTapped(new Point(_overlay.Width / 2, _overlay.Height / 2)));
        _overlay.GestureRecognizers.Add(tap);
        _overlay.GestureRecognizers.Add(pinch);

        foreach (var layer in new View[] { _live, _overlay, _line, _notice, _bottom, _top }) _root.Add(layer);
    }

    // A guia fica no espaço livre entre os botões; o leitor recebe a mesma área, com uma folga em volta.
    private void Arrange()
    {
        if (_overlay.Width <= 0 || _overlay.Height <= 0 || _closing) return;
        var portrait = _overlay.Height > _overlay.Width;
        if (_options.Long) _overlay.Ratio = portrait ? 1 / 2.4 : 2.8;
        // Deitado ou numa janela larga, os botões vão para o lado. Na leitura contínua, o lugar da lista já fica
        // reservado: a guia não pode pular a cada código lido.
        var side = portrait ? 0 : Math.Min(380, _overlay.Width * 0.42);
        _bottom.HorizontalOptions = portrait ? LayoutOptions.Fill : LayoutOptions.End;
        _bottom.WidthRequest = portrait ? -1 : side;
        var below = !portrait ? 16 : _tools.Height + 30 + (_options.Continuous || _options.Choose ? 230 : 0);
        _overlay.Insets = new Thickness(0, _top.Height + 8, side, Math.Min(below, _overlay.Height * 0.5));
        var guide = _overlay.Guide;
        var free = _options.Choose ? new Rect(0, 0, _overlay.Width, _overlay.Height) : guide.Inflate(guide.Width * 0.14, guide.Height * 0.14).Intersect(new Rect(0, 0, _overlay.Width, _overlay.Height));
        // No Android, a imagem da câmera da frente é um espelho; o quadro que se lê, não.
        var mirrored = DeviceInfo.Platform == DevicePlatform.Android && _camera?.SelectedCamera?.Position == CameraPosition.Front;
        _region = new(_overlay.Width, _overlay.Height, new PhotoBox(free.X / _overlay.Width, free.Y / _overlay.Height, free.Width / _overlay.Width, free.Height / _overlay.Height), mirrored);
        MoveLine();
    }

    // A linha que varre a guia diz "estou lendo". É uma view que se desloca: não redesenha a tela.
    private void MoveLine()
    {
        this.AbortAnimation("Line");
        var guide = _overlay.Guide;
        _line.IsVisible = _camera is not null && !_options.Choose && !_paused && !ReducedMotion.IsOn;
        if (!_line.IsVisible) return;
        _line.WidthRequest = guide.Width - 28;
        _line.TranslationX = guide.X + 14;
        new Animation(v => _line.TranslationY = v, guide.Top + 18, guide.Bottom - 18, Easing.SinInOut)
            .Commit(this, "Line", length: 1900, repeat: () => !_closing && !_paused, finished: (_, _) => { });
    }

    // ----- Ler -----

    // Fora da thread da tela, um quadro por vez.
    private void OnFrame(LumaFrame frame)
    {
        if (_paused || _region is not { } region) return;
        var number = Interlocked.Increment(ref _frames);
        var visible = PhotoFrames.Visible(frame.Width, frame.Height, region.Width, region.Height);
        var found = _reader.ReadLive(frame.Crop(PhotoFrames.Inside(visible, region.Area)), _options.Choose);
        if (found.Count == 0 && !_options.Choose) return;
        var now = _clock.Elapsed;
        Dispatcher.Dispatch(() => OnFound([.. found.Select(code => (code, Place(code.Box, region)))], now, number));
    }

    private static Rect Place(PhotoBox box, Region region)
    {
        var x = region.Area.X + box.X * region.Area.Width;
        var width = box.Width * region.Area.Width;
        if (region.Mirrored) x = 1 - x - width;
        return new(x * region.Width, (region.Area.Y + box.Y * region.Area.Height) * region.Height, width * region.Width, box.Height * region.Area.Height * region.Height);
    }

    private void OnFound(IReadOnlyList<(ScannedCode Code, Rect Box)> found, TimeSpan now, long frame)
    {
        if (_closing || _paused) return;
        if (_options.Choose) { ShowChoices(found, now, frame); return; }
        if (found.Any(f => f.Code.Text == _seen.Text)) _seen.At = now;
        foreach (var (code, box) in found)
            if (_gate.Pass(code.Text, code.Format, now, frame)) { _ = TakeAsync(code, box); return; }
    }

    /// <summary>Um código novo, da câmera, de uma imagem ou digitado: passa pela regra do app e entra na conta.</summary>
    private async Task TakeAsync(ScannedCode code, Rect? box = null)
    {
        var reply = _options.Check?.Invoke(code) ?? new ScanReply(ScanVerdict.Accept, code.Text);
        if (reply.Verdict == ScanVerdict.Accept) Haptics.Confirm();
        else Haptics.Tick();
        _seen = (code.Text, _clock.Elapsed);

        if (_options.Continuous)
        {
            if (reply.Verdict == ScanVerdict.Accept) Count(code, reply.Text);
            ShowReply(reply);
            return;
        }
        if (reply.Verdict != ScanVerdict.Accept) { ShowReply(reply); return; }

        _paused = true;
        MoveLine();
        _entries.Clear();
        _entries.Add(new(code, reply.Text, 1));
        SemanticScreenReader.Announce("Código lido");
        if (box is { } place && !_options.Choose) await _overlay.SnapAsync(place);
        await CloseAsync();
    }

    private void Count(ScannedCode code, string name)
    {
        var index = _entries.FindIndex(e => e.Code.Text == code.Text);
        var entry = new ScanEntry(code, name, 1);
        if (index >= 0)
        {
            if (_options.Counting) entry = _entries[index] with { Count = _entries[index].Count + 1 };
            _entries.RemoveAt(index);
        }
        _entries.Insert(0, entry); // o último lido fica em cima
        ShowEntries();
    }

    private void ShowEntries()
    {
        _rows.Clear();
        foreach (var entry in _entries) _rows.Add(EntryRow(entry));
        _panel.IsVisible = _entries.Count > 0;
        _done.IsVisible = _entries.Count > 0;
        _done.Text = $"Concluir ({_entries.Sum(e => e.Count)})";
    }

    private Grid EntryRow(ScanEntry entry)
    {
        var row = Row(entry.Name, $"{entry.Code.FormatName} · {entry.Code.Text}");
        if (!_options.Counting) return row;
        var less = CameraPage.Round(CameraPage.Icon(FluentIcons.Subtract24, 18), $"Tirar um de {entry.Name}", () => Change(entry, -1), 44);
        var count = CameraPage.White($"{entry.Count}", 17, "JakartaBold");
        count.MinimumWidthRequest = 26;
        count.HorizontalTextAlignment = TextAlignment.Center;
        var more = CameraPage.Round(CameraPage.Icon(FluentIcons.Add24, 18), $"Mais um de {entry.Name}", () => Change(entry, 1), 44);
        row.Add(new HorizontalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { less, count, more } }, 1);
        return row;
    }

    private static Grid Row(string title, string detail)
    {
        var name = CameraPage.White(title, 15, "JakartaSemiBold");
        var more = CameraPage.White(detail, 12);
        name.HorizontalOptions = more.HorizontalOptions = LayoutOptions.Start;
        name.LineBreakMode = more.LineBreakMode = LineBreakMode.TailTruncation;
        more.Opacity = 0.75;
        var row = new Grid { Padding = new Thickness(16, 6, 8, 6), MinimumHeightRequest = 52, ColumnSpacing = 10, ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)] };
        row.Add(new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { name, more } });
        return row;
    }

    private void Change(ScanEntry entry, int by)
    {
        var index = _entries.FindIndex(e => e.Code.Text == entry.Code.Text);
        if (index < 0) return;
        Haptics.Tick();
        if (_entries[index].Count + by <= 0) _entries.RemoveAt(index);
        else _entries[index] = _entries[index] with { Count = _entries[index].Count + by };
        ShowEntries();
    }

    // O veredito tem cor, ícone e texto: a cor sozinha não chega a todo mundo.
    private async void ShowReply(ScanReply reply)
    {
        var turn = ++_replies;
        (_reply.BackgroundColor, _replyIcon.Icon) = reply.Verdict switch
        {
            ScanVerdict.Accept => (Color.FromArgb("#0B6E4F"), FluentIcons.CheckmarkCircle24),
            ScanVerdict.Repeat => (Color.FromArgb("#8A5300"), FluentIcons.Warning24),
            _ => (Color.FromArgb("#9D0208"), FluentIcons.DismissCircle24),
        };
        _replyText.Text = reply.Text;
        _reply.IsVisible = true;
        SemanticScreenReader.Announce(reply.Text);
        if (!ReducedMotion.IsOn)
        {
            _reply.Scale = 0.92;
            _ = _reply.ScaleToAsync(1, 180, Easing.CubicOut);
        }
        await Task.Delay(2600);
        // Com o código ainda na mira, o aviso fica: sem ele, a tela pareceria travada.
        while (turn == _replies && !_closing && _clock.Elapsed - _seen.At < TimeSpan.FromSeconds(1)) await Task.Delay(300);
        if (turn == _replies && !_closing) _reply.IsVisible = false;
    }

    // ----- Escolher entre vários -----

    private void ShowChoices(IReadOnlyList<(ScannedCode Code, Rect Box)> found, TimeSpan now, long frame)
    {
        string[] before = [.. _choices.Keys];
        foreach (var (code, box) in found) _choices[code.Text] = (code, box, now, frame);
        // Um quadro tremido perde um código: ele só some da tela depois de um tempo e de várias tentativas.
        foreach (var gone in _choices.Where(c => now - c.Value.Seen > TimeSpan.FromMilliseconds(1100) && frame - c.Value.Frame >= ScanGate.MissedFrames).Select(c => c.Key).ToArray()) _choices.Remove(gone);
        _overlay.Targets = [.. _choices.Values.Select(c => c.Box)];
        if (_choices.Keys.SequenceEqual(before)) return;

        if (_choices.Count > before.Length) Haptics.Tick();
        _rows.Clear();
        var number = 0;
        foreach (var (code, _, _, _) in _choices.Values)
        {
            var content = CodeContent.Read(code.Text, DateOnly.FromDateTime(DateTime.Today));
            var row = Row($"{++number}. {content.Title}", $"{content.KindName} · {code.FormatName}");
            Motion.SetPress(row, true);
            SemanticProperties.SetDescription(row, $"{number}. {content.KindName}, {content.Title}");
            row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = TakeAsync(code)) });
            _rows.Add(row);
        }
        _panel.IsVisible = _choices.Count > 0;
    }

    private void OnTapped(Point point)
    {
        if (_paused) return;
        foreach (var (code, box, _, _) in _choices.Values)
            if (box.Inflate(18, 18).Contains(point)) { _ = TakeAsync(code); return; }
        if (_camera is { } camera) _ = CameraDevice.FocusAsync(camera, point);
    }

    // ----- Sem a câmera: de uma imagem ou digitando -----

    private async Task PickAsync()
    {
        if (_paused) return;
        _paused = true;
        try
        {
            if ((await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.FirstOrDefault() is not { } picked) return;
            await using var stream = await picked.OpenReadAsync();
            var found = await CodeImage.ReadAsync(stream, _options.Formats);
            _paused = false;
            if (found.Count == 0) { ShowReply(new(ScanVerdict.Reject, "Nenhum código nessa imagem")); return; }
            if (_options.Continuous) foreach (var code in found) await TakeAsync(code);
            else await TakeAsync(found[0]);
        }
        catch (Exception error) when (error is IOException or InvalidDataException or FeatureNotSupportedException or PermissionException)
        {
            ShowReply(new(ScanVerdict.Reject, error.Message));
        }
        finally
        {
            Resume();
        }
    }

    private void Resume()
    {
        if (_closing) return;
        _paused = false;
        Immersive.Set(true);
        MoveLine();
    }

    private async Task TypeAsync()
    {
        if (_paused) return;
        _paused = true;
        var numbers = _options.Long || _options.Formats is { } formats && formats.All(CodeReader.Products.Contains);
        var typed = await DisplayPromptAsync("Digitar o código", "Os números ou letras impressos junto dele.", "Usar", "Cancelar", keyboard: numbers ? Keyboard.Numeric : Keyboard.Text);
        Resume();
        if (!string.IsNullOrWhiteSpace(typed)) await TakeAsync(new ScannedCode(typed.Trim(), _options.Formats?[0] ?? BarcodeFormat.CODE_128, PhotoBox.Whole, Typed: true));
    }

    // ----- Câmera -----

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Immersive.Set(true);
        DeviceDisplay.Current.KeepScreenOn = true;
        if (Application.Current?.Windows.FirstOrDefault() is { } window)
        {
            window.Resumed -= OnAppResumed;
            window.Resumed += OnAppResumed;
        }
        _ = StartAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CancelAsync();
        return true;
    }

    private async Task StartAsync()
    {
        if (_camera is not null || _starting) return;
        _starting = true;
        try
        {
            if (!await CameraDevice.RequestAsync())
            {
                ShowNotice(FluentIcons.CameraOff24, "Sem acesso à câmera", "Permita a câmera nos ajustes do aparelho. Enquanto isso, dá para ler de uma imagem ou digitar o código.", canOpenSettings: true);
                return;
            }
            ShowStartingLater();
            var camera = new CameraView();
            _cameras = await camera.GetAvailableCameras(_closed.Token);
            if ((_cameras.FirstOrDefault(c => c.Position == CameraPosition.Rear) ?? _cameras.FirstOrDefault()) is not { } first)
            {
                ShowNotice(FluentIcons.CameraOff24, "Nenhuma câmera", "Leia de uma imagem ou digite o código, nos botões abaixo.");
                return;
            }
            if (_closing) return;
            camera.ErrorOccurred += (_, e) => Dispatcher.Dispatch(() => ShowNotice(FluentIcons.CameraOff24, "A câmera não abriu", e.Exception.Message));
            camera.SelectedCamera = first;
            UseLiveSize(camera, first);
            _notice.IsVisible = false;
            _camera = camera;
            _live.Add(camera);
            _watcher = new CodeWatcher(camera, _options.Long, OnFrame);
            OnCameraChanged();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            ShowNotice(FluentIcons.CameraOff24, "A câmera não abriu", error.Message);
        }
        finally
        {
            _starting = false;
        }
    }

    // 4:3, a mesma proporção dos quadros lidos: assim o que está na guia é o que se lê.
    private static void UseLiveSize(CameraView view, CameraInfo camera)
    {
        if (PhotoFrames.BestSize(camera.SupportedResolutions.Select(s => (s.Width, s.Height)), 2000) is { } size)
            view.ImageCaptureResolution = new Size(size.Width, size.Height);
    }

    private void OnCameraChanged()
    {
        _zoom = 1;
        var camera = _camera?.SelectedCamera;
        _torch.IsVisible = camera?.IsFlashSupported == true;
        _zoomButton.IsVisible = camera?.MaximumZoomFactor >= 2;
        _switch.IsVisible = _cameras.Count > 1;
        ShowTorch();
        SetZoom(1);
        Arrange();
    }

    private void ToggleTorch()
    {
        if (_camera is null) return;
        _camera.IsTorchOn = !_camera.IsTorchOn;
        ShowTorch();
    }

    private void ShowTorch()
    {
        var on = _camera?.IsTorchOn == true;
        var icon = (MauiIcon)_torch.Content!;
        icon.Icon = on ? FluentIcons.Flashlight24 : FluentIcons.FlashlightOff24;
        icon.IconColor = on ? Color.FromArgb("#FFBA08") : Colors.White;
        Accessible.SetIsOn(_torch, on);
    }

    private void SetZoom(double zoom)
    {
        if (_camera?.SelectedCamera is not { } camera) return;
        _zoom = Math.Clamp(zoom, camera.MinimumZoomFactor, Math.Max(camera.MinimumZoomFactor, Math.Min(camera.MaximumZoomFactor, 6)));
        _camera.ZoomFactor = (float)_zoom;
        var label = (Label)_zoomButton.Content!;
        label.Text = $"{_zoom:0.#}×";
        label.TextColor = _zoom > 1.05 ? Color.FromArgb("#FFBA08") : Colors.White;
        Accessible.SetState(_zoomButton, label.Text);
    }

    private void SwitchCamera()
    {
        if (_camera is not { } camera || _cameras.Count < 2) return;
        var index = 0;
        for (var i = 0; i < _cameras.Count; i++) if (_cameras[i].DeviceId == camera.SelectedCamera?.DeviceId) index = i;
        var next = _cameras[(index + 1) % _cameras.Count];
        camera.IsTorchOn = false;
        UseLiveSize(camera, next);
        camera.SelectedCamera = next;
        SemanticScreenReader.Announce(CameraDevice.NameOf(next));
        OnCameraChanged();
    }

    // Voltou dos ajustes com a permissão dada.
    private void OnAppResumed(object? sender, EventArgs e)
    {
        Immersive.Set(true);
        if (_camera is null) _ = StartAsync();
    }

    private async Task CancelAsync()
    {
        if (_options.Continuous && _entries.Count > 0 && !await DisplayAlertAsync("Descartar as leituras?", "O que foi lido aqui será perdido.", "Descartar", "Continuar"))
        {
            Immersive.Set(true);
            return;
        }
        _entries.Clear();
        await CloseAsync();
    }

    private async Task CloseAsync()
    {
        if (_closing) return;
        _closing = _paused = true;
        _closed.Cancel();
        this.AbortAnimation("Line");
        _watcher?.Dispose();
        DeviceDisplay.Current.KeepScreenOn = false;
        if (Application.Current?.Windows.FirstOrDefault() is { } window) window.Resumed -= OnAppResumed;
        if (_camera is { } camera)
        {
            // Tirar da tela não basta: sem soltar o controle nativo, a câmera continua ligada.
            try { camera.StopCameraPreview(); } catch (InvalidOperationException) { }
            _live.Clear();
            camera.Handler?.DisconnectHandler();
            _camera = null;
        }
        Immersive.Set(false);
        await Navigation.PopModalAsync(false);
        _result.TrySetResult([.. _entries]);
    }

    // ----- Peças -----

    private static Border Tool(FluentIcons icon, string description, Action run) =>
        CameraPage.Round(CameraPage.Icon(icon), description, run, 52, "#9903071E");

    private async void ShowStartingLater()
    {
        await Task.Delay(500);
        if (!_starting || _camera is not null || _closing) return;
        _notice.Clear();
        _notice.Add(new ActivityIndicator { IsRunning = true, Color = Colors.White, WidthRequest = 34, HeightRequest = 34, HorizontalOptions = LayoutOptions.Center });
        _notice.Add(CameraPage.White("Ligando a câmera…", 14));
        _notice.IsVisible = true;
    }

    private void ShowNotice(FluentIcons icon, string title, string text, bool canOpenSettings = false)
    {
        _notice.Clear();
        _notice.Add(CameraPage.Icon(icon, 40));
        _notice.Add(CameraPage.White(title, 18, "JakartaSemiBold"));
        var body = CameraPage.White(text, 14);
        body.HorizontalTextAlignment = TextAlignment.Center;
        body.LineBreakMode = LineBreakMode.WordWrap;
        _notice.Add(body);
        if (canOpenSettings)
        {
            var button = new Button { Text = "Abrir ajustes", HorizontalOptions = LayoutOptions.Center };
            if (Application.Current!.Resources.TryGetValue("PrimaryButton", out var style)) button.Style = (Style)style;
            button.Clicked += (_, _) => AppInfo.Current.ShowSettingsUI();
            _notice.Add(button);
        }
        _notice.IsVisible = true;
        _overlay.IsVisible = _line.IsVisible = false; // sem câmera não há o que enquadrar
        _hint.Text = "";
        SemanticScreenReader.Announce($"{title}. {text}");
    }
}
// /snippet:control.codescannerpage
