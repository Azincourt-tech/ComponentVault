using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Showcase.Galleries;
using ComponentVault.Lib.Showcase.Popups;
using ComponentVault.Lib.Showcase.Videos;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Cameras;

[ShowcasePreview("camera.base")]
public partial class CameraBasePreview : ContentView
{
    public CameraBasePreview() => InitializeComponent();

    // snippet:camera.base.code
    private async void OnPhotoClicked(object? sender, EventArgs e)
    {
        try
        {
            var photo = await MediaPicker.Default.CapturePhotoAsync();
            if (photo is null) return; // desistiu
            await using var stream = await photo.OpenReadAsync();
            var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            PhotoImage.Source = ImageSource.FromStream(() => new MemoryStream(copy.ToArray()));
            PhotoImage.IsVisible = true;
            PhotoLabel.Text = $"{photo.FileName} ({copy.Length} bytes)";
        }
        catch (PermissionException) { PhotoLabel.Text = "Sem permissão para a câmera"; }
        catch (FeatureNotSupportedException) { PhotoLabel.Text = "Este aparelho não tem câmera"; }
    }

    private async void OnVideoClicked(object? sender, EventArgs e)
    {
        try
        {
            if (await MediaPicker.Default.CaptureVideoAsync() is not { } video) return;
            await using var stream = await video.OpenReadAsync();
            VideoLabel.Text = $"{video.FileName} ({stream.Length} bytes)";
        }
        catch (PermissionException) { VideoLabel.Text = "Sem permissão para a câmera"; }
        catch (FeatureNotSupportedException) { VideoLabel.Text = "Este aparelho não tem câmera"; }
    }

    private async void OnPickClicked(object? sender, EventArgs e)
    {
        var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 5 });
        if (photos is { Count: > 0 }) PickLabel.Text = string.Join('\n', photos.Select(p => p.FileName));
    }
    // /snippet:camera.base.code
}

[ShowcasePreview("camera.styled")]
public partial class CameraStyledPreview : ContentView
{
    private const int MaxPhotos = 6;
    private static readonly (string Name, int? Side, int Quality)[] Qualities = [("Original", null, 100), ("Boa", 1600, 80), ("Leve", 800, 60)];

    private readonly List<byte[]> _photos = [];

    public CameraStyledPreview()
    {
        InitializeComponent();
        QualityPicker.Items = [.. Qualities.Select(q => q.Name)];
        QualityPicker.SelectedIndex = 1;
        ShowPhotos();
    }

    // snippet:camera.styled.code
    // As opções fazem o trabalho pesado: reduzir, comprimir, desvirar e tirar os dados escondidos (como o local).
    private static MediaPickerOptions Options(int? side = 1200, int quality = 80, int limit = 1) => new()
    {
        MaximumWidth = side,
        MaximumHeight = side,
        CompressionQuality = quality,
        RotateImage = true,
        PreserveMetaData = false,
        SelectionLimit = limit,
    };

    // Uma pergunta só: câmera ou galeria. Devolve as fotos já lidas.
    private async Task<IReadOnlyList<byte[]>> AskAsync(string title, MediaPickerOptions options, bool canRemove = false)
    {
        if (PageLocator.FindPage(this) is not { } page) return [];
        var choice = await page.DisplayActionSheetAsync(title, "Cancelar", canRemove ? "Remover foto" : null, "Tirar foto", "Escolher da galeria");
        try
        {
            IEnumerable<FileResult?>? files = choice switch
            {
                "Tirar foto" => (FileResult?[])[await MediaPicker.Default.CapturePhotoAsync(options)],
                "Escolher da galeria" => [.. await MediaPicker.Default.PickPhotosAsync(options) ?? []],
                "Remover foto" => throw new OperationCanceledException(),
                _ => null,
            };
            var photos = new List<byte[]>();
            foreach (var file in files ?? [])
            {
                if (file is null) continue;
                await using var stream = await file.OpenReadAsync();
                using var copy = new MemoryStream();
                await stream.CopyToAsync(copy);
                photos.Add(copy.ToArray());
            }
            return photos;
        }
        catch (PermissionException)
        {
            if (await page.DisplayAlertAsync("Sem acesso à câmera", "Permita a câmera nos ajustes do aparelho.", "Abrir ajustes", "Agora não")) AppInfo.Current.ShowSettingsUI();
        }
        catch (FeatureNotSupportedException)
        {
            await page.DisplayAlertAsync("Sem câmera", "Este aparelho não tem câmera. Escolha uma foto da galeria.", "OK");
        }
        return [];
    }

    private async void OnAvatarTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            var photo = (await AskAsync("Foto do perfil", Options(side: 512), canRemove: AvatarImage.Source is not null)).FirstOrDefault();
            if (photo is null) return;
            AvatarImage.Source = ImageSource.FromStream(() => new MemoryStream(photo));
            AvatarLabel.Text = $"Foto trocada · {CameraShot.Size(photo.Length)}";
        }
        catch (OperationCanceledException)
        {
            AvatarImage.Source = null;
            AvatarLabel.Text = "Sem foto: aparecem as iniciais";
        }
    }
    // /snippet:camera.styled.code

    private async void OnAddTapped()
    {
        var added = await AskAsync("Fotos do anúncio", Options(limit: MaxPhotos - _photos.Count));
        // Alguns aparelhos antigos ignoram o limite do seletor.
        _photos.AddRange(added.Take(MaxPhotos - _photos.Count));
        if (added.Count > 0) ShowPhotos();
    }

    private void OnPhotosSizeChanged(object? sender, EventArgs e) => PhotoTiles.Square(Photos);

    private void ShowPhotos()
    {
        PhotosLabel.Text = $"{_photos.Count} de {MaxPhotos}";
        Photos.Clear();
        foreach (var (index, photo) in _photos.Index())
        {
            var tile = PhotoTiles.Tile(new Image { Source = ImageSource.FromStream(() => new MemoryStream(photo)), Aspect = Aspect.AspectFill }, $"Foto {index + 1} do anúncio");
            Accessible.SetRole(tile, TouchRole.Image);
            var cross = new Border
            {
                WidthRequest = 30, HeightRequest = 30, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 15 },
                BackgroundColor = Color.FromArgb("#B303071E"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
                Content = new MauiIcon { Icon = FluentIcons.Dismiss16, IconSize = 14, IconColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
            };
            // O desenho é pequeno, para não tapar a foto; o toque pega 44 em volta dele.
            var remove = new Grid { WidthRequest = 44, HeightRequest = 44, BackgroundColor = Colors.Transparent, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start, Children = { cross } };
            SemanticProperties.SetDescription(remove, $"Tirar a foto {index + 1}");
            remove.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _photos.Remove(photo); ShowPhotos(); }) });
            PhotoTiles.Add(Photos, new Grid { Children = { tile, remove } });
        }
        if (_photos.Count < MaxPhotos)
        {
            var icon = new MauiIcon { Icon = FluentIcons.CameraAdd24, IconSize = 26, HeightRequest = 26, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
            var add = PhotoTiles.Tile(icon, "Adicionar fotos");
            add.StrokeThickness = 1.5;
            add.StrokeDashArray = [5, 4];
            add.SetThemeBrush(Border.StrokeProperty, "HairlineStrong");
            Motion.SetPress(add, true);
            add.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(OnAddTapped) });
            PhotoTiles.Add(Photos, add);
        }
        PhotoTiles.Square(Photos);
    }

    // Quanto a foto pesa com as opções escolhidas: o MediaPicker já a entrega reduzida.
    private async void OnCompareClicked(object? sender, EventArgs e)
    {
        var (_, side, quality) = Qualities[Math.Max(0, QualityPicker.SelectedIndex)];
        var photo = (await AskAsync("Foto para enviar", Options(side, quality))).FirstOrDefault();
        if (photo is null) return;
        var size = SkiaSharp.SKBitmap.DecodeBounds(photo);
        CompareImage.Source = ImageSource.FromStream(() => new MemoryStream(photo));
        CompareLabel.Text = $"{size.Width} × {size.Height}\n{CameraShot.Size(photo.Length)}";
        CompareCard.IsVisible = true;
    }
}

/// <summary>Quadros iguais numa grade de três colunas, quadrados pela largura.</summary>
internal static class PhotoTiles
{
    public static Border Tile(View content, string description)
    {
        var tile = new Border { Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = content };
        tile.SetThemeColor(VisualElement.BackgroundColorProperty, "SurfaceAlt");
        SemanticProperties.SetDescription(tile, description);
        return tile;
    }

    public static void Add(Grid grid, View tile)
    {
        var index = grid.Children.Count;
        if (index / 3 >= grid.RowDefinitions.Count) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.Add(tile, index % 3, index / 3);
    }

    public static void Square(Grid grid)
    {
        if (grid.Width <= 0) return;
        var side = Math.Floor(Math.Min((grid.Width - 2 * grid.ColumnSpacing) / 3, 180));
        foreach (var tile in grid.Children.OfType<View>())
            if (Math.Abs(tile.HeightRequest - side) > 1) tile.HeightRequest = side;
    }
}

[ShowcasePreview("camera.custom")]
public partial class CameraCustomPreview : ContentView
{
    private readonly List<CameraShot> _shots = [];
    private bool _opening;

    // snippet:camera.custom.code
    private static readonly (string Title, string Detail, FluentIcons Icon, CameraOptions Options)[] AllUses =
    [
        ("Foto ou vídeo", "Zoom, foco no toque, flash, temporizador, grade e filtros", FluentIcons.Camera24, new CameraOptions()),
        ("Documento", "Moldura no tamanho de um cartão, e a foto já sai cortada", FluentIcons.ContactCard24,
            new CameraOptions { Video = false, Guide = CameraGuide.Document, Hint = "Encaixe o documento na moldura, sem reflexo" }),
        ("Foto do perfil", "Câmera da frente, círculo de guia e recorte quadrado", FluentIcons.PersonCircle24,
            new CameraOptions { Video = false, Front = true, Guide = CameraGuide.Portrait, Hint = "Centralize o rosto no círculo" }),
        ("Várias de uma vez", "Até 6 seguidas, sem parar para revisar", FluentIcons.ImageMultiple24,
            new CameraOptions { Video = false, MaxShots = 6 }),
        ("Vistoria com carimbo", "Texto, data e hora gravados na própria foto", FluentIcons.CalendarClock24,
            new CameraOptions { Video = false, Stamp = "Vistoria · Bloco B" }),
        ("Vídeo curto", "Até 15 segundos; o anel mostra quanto falta", FluentIcons.Video24,
            new CameraOptions { Photo = false, MaxVideo = TimeSpan.FromSeconds(15) }),
    ];

    private async Task OpenAsync(CameraOptions options, Border thumb)
    {
        if (_opening || PageLocator.FindPage(this) is not { } page) return;
        _opening = true;
        try
        {
            var shots = await CameraPage.OpenAsync(page.Navigation, options);
            if (shots.Count == 0) return; // desistiu
            _shots.AddRange(shots);
            ShowShots();
            if (shots[^1] is { IsVideo: false } photo) ShowThumb(thumb, photo, round: options.Guide == CameraGuide.Portrait);
        }
        finally
        {
            _opening = false;
        }
    }
    // /snippet:camera.custom.code

    public CameraCustomPreview()
    {
        InitializeComponent();
        for (var i = 0; i < AllUses.Length; i++)
        {
            if (i > 0) Uses.Add(new BoxView { Style = (Style)Application.Current!.Resources["Divider"], Margin = new Thickness(78, 0, 0, 0) });
            Uses.Add(Row(AllUses[i]));
        }
    }

    private Grid Row((string Title, string Detail, FluentIcons Icon, CameraOptions Options) use)
    {
        var icon = new MauiIcon { Icon = use.Icon, IconSize = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        var thumb = new Border { WidthRequest = 46, HeightRequest = 46, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, VerticalOptions = LayoutOptions.Center, Content = icon };
        thumb.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        var title = new Label { Text = use.Title, FontFamily = "JakartaSemiBold", FontSize = 16 };
        title.SetThemeColor(Label.TextColorProperty, "Ink");
        var detail = new Label { Text = use.Detail, FontFamily = "JakartaRegular", FontSize = 13 };
        detail.SetThemeColor(Label.TextColorProperty, "InkSecondary");
        var arrow = new MauiIcon { Icon = FluentIcons.ChevronRight20, IconSize = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
        arrow.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        var row = new Grid { Padding = new Thickness(16, 13), ColumnSpacing = 16, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], BackgroundColor = Colors.Transparent };
        row.Add(thumb);
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { title, detail } }, 1);
        row.Add(arrow, 2);
        Motion.SetPress(row, true);
        SemanticProperties.SetDescription(row, $"{use.Title}. {use.Detail}");
        row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = OpenAsync(use.Options, thumb)) });
        return row;
    }

    private static void ShowThumb(Border thumb, CameraShot photo, bool round)
    {
        thumb.StrokeShape = new RoundRectangle { CornerRadius = round ? 23 : 12 };
        thumb.Content = new Image { Source = ImageSource.FromFile(photo.Path), Aspect = Aspect.AspectFill };
    }

    private void OnShotsSizeChanged(object? sender, EventArgs e) => PhotoTiles.Square(Shots);

    private void ShowShots()
    {
        Captures.IsVisible = _shots.Count > 0;
        CountLabel.Text = _shots.Count == 1 ? _shots[0].Details : $"{_shots.Count} arquivos · {CameraShot.Size(_shots.Sum(s => s.Bytes))}";
        Shots.Clear();
        foreach (var (index, shot) in _shots.Index())
        {
            View content = new Image { Source = shot.IsVideo ? null : ImageSource.FromFile(shot.Path), Aspect = Aspect.AspectFill };
            if (shot.IsVideo)
            {
                var play = new MauiIcon { Icon = FluentIcons.Play24, IconSize = 28, HeightRequest = 28, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
                play.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
                content = play;
            }
            var tile = PhotoTiles.Tile(content, shot.IsVideo ? $"Abrir o vídeo {index + 1}, de {shot.Duration:m\\:ss}" : $"Abrir a foto {index + 1}");
            Motion.SetPress(tile, true);
            tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = ShowAsync(shot)) });
            PhotoTiles.Add(Shots, tile);
        }
        PhotoTiles.Square(Shots);
    }

    // Foto abre no visualizador de fotos; vídeo, na tela cheia do player: os dois já são do catálogo.
    private async Task ShowAsync(CameraShot shot)
    {
        if (_opening || PageLocator.FindPage(this) is not { } page) return;
        _opening = true;
        string[] photos = [.. _shots.Where(s => !s.IsVideo).Select(s => s.Path)];
        await Theming.Modal.PushAsync(page.Navigation, shot.IsVideo
            ? new VideoFullScreenPage(MediaSource.FromFile(shot.Path), TimeSpan.Zero, true, 1, false, false, Aspect.AspectFit)
            : new LightboxPage(photos, Array.IndexOf(photos, shot.Path)));
        _opening = false;
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            var saved = 0;
            foreach (var shot in _shots) if (await shot.SaveToGalleryAsync()) saved++;
            StatusLabel.Text = saved switch { 0 => "Nada foi salvo.", 1 => "1 arquivo salvo.", _ => $"{saved} arquivos salvos." };
        }
        catch (Exception error)
        {
            StatusLabel.Text = $"Não deu para salvar: {error.Message}";
        }
    }

    private async void OnShareClicked(object? sender, EventArgs e) =>
        await Share.Default.RequestAsync(new ShareMultipleFilesRequest("Capturas", _shots.Select(s => new ShareFile(s.Path))));

    private void OnClearClicked(object? sender, EventArgs e)
    {
        foreach (var shot in _shots) { try { File.Delete(shot.Path); } catch (IOException) { } }
        _shots.Clear();
        ShowShots();
        StatusLabel.Text = "Capturas apagadas do app.";
    }
}

[ShowcasePreview("camera.toolkit")]
public partial class CameraToolkitPreview : ContentView
{
    private static readonly CameraFlashMode[] FlashModes = [CameraFlashMode.Off, CameraFlashMode.Auto, CameraFlashMode.On];

    private CameraView? _camera;
    private IReadOnlyList<CameraInfo> _cameras = [];
    private Size[] _sizes = [];
    private IReadOnlyList<(string Name, int Mode)> _modes = [];
    private bool _recording;
    private bool _paused;

    public CameraToolkitPreview()
    {
        InitializeComponent();
        FlashPicker.Items = ["Desligado", "Automático", "Ligado"];
        FlashPicker.SelectionChanged += (_, i) => { if (_camera is not null) _camera.CameraFlashMode = FlashModes[i]; };
        CameraPicker.SelectionChanged += (_, i) => Select(_cameras[i]);
        SizePicker.SelectionChanged += (_, i) => { if (_camera is not null && i < _sizes.Length) _camera.ImageCaptureResolution = _sizes[i]; };
        ModePicker.SelectionChanged += (_, i) => SetMode(i);
        Unloaded += (_, _) => TurnOff();
    }

    private void OnFrameSizeChanged(object? sender, EventArgs e)
    {
        // Celular deitado: a imagem precisa caber inteira, com a ponta dos botões à vista para mostrar que há mais abaixo.
        var room = Window is { Height: > 0 } window ? Math.Max(140, window.Height - 226) : 460;
        var height = Math.Round(Math.Min(LiveFrame.Width * 4 / 3, Math.Min(460, room)));
        if (LiveFrame.Width > 0 && Math.Abs(LiveFrame.HeightRequest - height) > 1) LiveFrame.HeightRequest = height;
    }

    // snippet:camera.toolkit.code
    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (_camera is not null) return;
        if (!await CameraDevice.RequestAsync())
        {
            StatusLabel.Text = "Sem permissão para a câmera. Ela pode ser liberada nos ajustes do aparelho.";
            return;
        }
        try
        {
            var camera = (CameraView)((DataTemplate)Resources["LiveCamera"]).CreateContent();
            _cameras = [.. (await camera.GetAvailableCameras(CancellationToken.None)).OrderBy(c => c.Position == CameraPosition.Front)]; // a traseira primeiro
            if (_cameras.Count == 0) { StatusLabel.Text = "Nenhuma câmera neste aparelho."; return; }
            camera.SelectedCamera = _cameras[0];
            _camera = camera;
            Live.Content = camera; // é aqui que a câmera liga
            PhotoButton.Command = camera.CaptureImageCommand;
            PhotoButton.CommandParameter = CancellationToken.None;
            CameraPicker.Items = [.. _cameras.Select(CameraDevice.NameOf)];
            CameraPicker.SelectedIndex = 0;
            CameraRow.IsVisible = _cameras.Count > 1;
            StartButton.IsVisible = false;
            Panel.IsVisible = true;
            StatusLabel.Text = "Ligada. A imagem não sai do aparelho.";
            Select(_cameras[0]);
        }
        catch (Exception error)
        {
            StatusLabel.Text = $"A câmera não abriu: {error.Message}";
        }
    }

    // Cada câmera tem os seus limites: zoom, flash, tamanhos e modos mudam junto.
    private async void Select(CameraInfo info)
    {
        if (_camera is not { } camera) return;
        camera.SelectedCamera = info;
        FlashRow.IsVisible = info.IsFlashSupported;
        ZoomRow.IsVisible = info.MaximumZoomFactor > info.MinimumZoomFactor;
        if (ZoomRow.IsVisible)
        {
            ZoomSlider.Maximum = Math.Min(info.MaximumZoomFactor, 10);
            ZoomSlider.Minimum = info.MinimumZoomFactor;
            ZoomSlider.Value = 1;
            ZoomLabel.Text = $"1× (de {info.MinimumZoomFactor:0.#}× a {info.MaximumZoomFactor:0.#}×)";
        }

        var all = info.SupportedResolutions.Distinct().OrderByDescending(s => s.Width * s.Height).ToArray();
        _sizes = all.Length <= 3 ? all : [all[0], all[all.Length / 2], all[^1]];
        SizePicker.Items = [.. _sizes.Select(s => $"{s.Width:0}×{s.Height:0}")];
        SizePicker.SelectedIndex = 0;
        if (_sizes.Length > 0) camera.ImageCaptureResolution = _sizes[0];
        SizesLabel.Text = all.Length == 1 ? "Esta câmera só tem um tamanho." : $"Esta câmera tem {all.Length} tamanhos; aqui estão o maior, um do meio e o menor.";

        _modes = await CameraDevice.ModesAsync(info);
        ModePicker.IsVisible = _modes.Count > 0;
        ModePicker.Items = ["Normal", .. _modes.Select(m => m.Name)];
        ModePicker.SelectedIndex = 0;
        ModesLabel.Text = DeviceInfo.Platform != DevicePlatform.Android ? "Só existe no Android."
            : _modes.Count == 0 ? "O fabricante deste aparelho não oferece noite, retrato nem HDR para outros apps."
            : "O tratamento é do fabricante e vale para a imagem ao vivo e para a foto.";
    }

    private async void SetMode(int index)
    {
#if ANDROID
        if (_camera is not null) await _camera.SetExtensionMode(index == 0 ? AndroidX.Camera.Extensions.ExtensionMode.None : _modes[index - 1].Mode);
#else
        await Task.CompletedTask;
#endif
    }

    private void OnZoomChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_camera?.SelectedCamera is not { } info) return;
        _camera.ZoomFactor = (float)e.NewValue;
        ZoomLabel.Text = $"{e.NewValue:0.0}× (de {info.MinimumZoomFactor:0.#}× a {info.MaximumZoomFactor:0.#}×)";
    }

    private void OnTorchToggled(object? sender, ToggledEventArgs e)
    {
        if (_camera is not null) _camera.IsTorchOn = e.Value;
    }

    // O evento chega fora da tela, e a foto vem deitada, com uma anotação de como virar.
    private async void OnMediaCaptured(object? sender, MediaCapturedEventArgs e)
    {
        try
        {
            var photo = await PhotoLab.DevelopAsync(e.Media, null);
            Dispatcher.Dispatch(() => ShowResult(photo));
        }
        catch (InvalidDataException error)
        {
            Dispatcher.Dispatch(() => StatusLabel.Text = error.Message);
        }
    }

    private async void OnRecordClicked(object? sender, EventArgs e)
    {
        if (_camera is null) return;
        try
        {
            if (!_recording)
            {
                if (!await CameraDevice.RequestAsync(sound: true)) { StatusLabel.Text = "Sem o microfone não dá para gravar."; return; }
                await _camera.StartVideoRecording(CancellationToken.None); // num fluxo na memória
                _recording = true;
                StatusLabel.Text = "Gravando…";
            }
            else
            {
                _recording = false;
                await using var video = await _camera.StopVideoRecording(CancellationToken.None);
                var path = CameraShot.NewPath("video", ".mp4");
                await using (var file = File.Create(path)) await video.CopyToAsync(file);
                ShowResult(new CameraShot(path, true));
            }
        }
        catch (Exception error)
        {
            _recording = false;
            StatusLabel.Text = $"Não deu para gravar: {error.Message}";
        }
        RecordButton.Text = _recording ? "Parar" : "Gravar";
        PhotoButton.IsEnabled = !_recording;
    }

    private async void OnPreviewClicked(object? sender, EventArgs e)
    {
        if (_camera is null) return;
        _paused = !_paused;
        if (_paused) _camera.StopCameraPreview();
        else await _camera.StartCameraPreview(CancellationToken.None);
        PreviewButton.Text = _paused ? "Voltar a imagem" : "Pausar a imagem";
    }

    private void OnCaptureFailed(object? sender, MediaCaptureFailedEventArgs e) =>
        Dispatcher.Dispatch(() => StatusLabel.Text = $"A foto falhou: {e.FailureReason}");

    private void OnErrorOccurred(object? sender, ErrorOccurredEventArgs e) =>
        Dispatcher.Dispatch(() => StatusLabel.Text = $"A câmera avisou: {e.Exception.Message}");

    // Sem soltar o controle nativo, a câmera continuaria ligada depois de sair da página.
    private void TurnOff()
    {
        if (_camera is not { } camera) return;
        _camera = null;
        _recording = _paused = false;
        try { camera.StopCameraPreview(); } catch (InvalidOperationException) { }
        Live.Content = null;
        camera.Handler?.DisconnectHandler();
        Panel.IsVisible = false;
        StartButton.IsVisible = true;
    }
    // /snippet:camera.toolkit.code

    private void ShowResult(CameraShot shot)
    {
        ResultCard.IsVisible = true;
        ResultImage.Source = shot.IsVideo ? null : ImageSource.FromFile(shot.Path);
        ResultLabel.Text = shot.IsVideo ? $"Vídeo gravado\n{CameraShot.Size(shot.Bytes)}" : $"{shot.Width} × {shot.Height}\n{CameraShot.Size(shot.Bytes)}";
        StatusLabel.Text = shot.IsVideo ? "Vídeo pronto." : "Foto pronta.";
    }
}
