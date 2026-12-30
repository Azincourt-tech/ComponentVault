using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Theming;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Cameras;

// snippet:control.camerareview
/// <summary>
/// A revisão antes de usar: a foto com filtros e giro, ou o vídeo tocando. A câmera fica desligada enquanto
/// isso, para poupar bateria.
/// </summary>
public partial class CameraPage
{
    private Grid? _review;
    private ScrollView? _filters;
    private Image? _photo;
    private MediaElement? _player;
    private bool _replays; // tocava quando o app saiu da frente
    private CameraShot? _shot; // como saiu da câmera
    private CameraShot? _edited; // com filtro, giro e carimbo
    private PhotoFilter _filter = PhotoFilter.None;
    private int _turns;
    private int _edit;
    private Task _editing = Task.CompletedTask;
    private bool _kept;

    private async Task ReviewAsync(CameraShot shot, bool kept = false)
    {
        (_shot, _edited, _filter, _turns, _kept, _filters) = (shot, shot, PhotoFilter.None, 0, kept, null);
        try { _camera?.StopCameraPreview(); } catch (InvalidOperationException) { }

        var body = new Grid { Padding = new Thickness(12, 0) };
        if (shot.IsVideo)
        {
            _player = new MediaElement { Source = MediaSource.FromFile(shot.Path), ShouldAutoPlay = true, ShouldLoopPlayback = true, ShouldShowPlaybackControls = true, Aspect = Aspect.AspectFit };
            body.Add(_player);
        }
        else
        {
            _photo = new Image { Aspect = Aspect.AspectFit, Source = ImageSource.FromFile(shot.Path) };
            SemanticProperties.SetDescription(_photo, "A foto tirada");
            body.Add(_photo);
        }

        var top = new Grid { Padding = new Thickness(8, 8), SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container), ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)] };
        top.Add(Round(Icon(FluentIcons.Dismiss24), kept ? "Voltar para a câmera" : "Descartar", Retake));
        top.Add(White(shot.IsVideo && shot.Duration == default ? CameraShot.Size(shot.Bytes) : shot.Details, 13), 1);
        if (!shot.IsVideo && !kept) top.Add(Round(Icon(FluentIcons.ArrowRotateClockwise24), "Girar a foto", () => { _turns = (_turns + 1) % 4; _editing = EditAsync(); }), 2);

        var buttons = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 12, Padding = new Thickness(16, 4, 16, 22), SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.Container) };
        buttons.Add(Action(kept ? "Apagar" : shot.IsVideo ? "Gravar de novo" : "Tirar outra", "#33FFFFFF", kept ? RemoveKept : Retake));
        buttons.Add(Action(kept ? "Continuar" : shot.IsVideo ? "Usar vídeo" : "Usar foto", "#E85D04", kept ? Retake : () => _ = AcceptAsync()), 1);

        // Sem esta camada receber toques, eles passariam para os botões da câmera, embaixo.
        _review = new Grid { BackgroundColor = Colors.Black, InputTransparent = false, SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None), RowSpacing = 10, RowDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)] };
        _review.GestureRecognizers.Add(new TapGestureRecognizer());
        AutomationProperties.SetIsInAccessibleTree(_review, false);
        Accessible.SetIsLayer(_review, true);
        Grid.SetRowSpan(_review, 3);
        Grid.SetColumnSpan(_review, 2);
        _review.Add(body);
        _review.Add(top);
        _review.Add(buttons);
        var review = _review;
        void Arrange()
        {
            // Deitado, a foto fica com a altura toda, e o resto vai para uma coluna ao lado.
            var wide = review.Width > review.Height;
            // Larguras exatas: numa coluna "*", uma foto grande a alargava e empurrava os botões para fora.
            var panel = Math.Min(340, review.Width * 0.42);
            review.ColumnDefinitions = wide ? [new(new GridLength(review.Width - panel)), new(new GridLength(panel))] : [new(GridLength.Star)];
            var side = wide ? 1 : 0;
            Place(body, wide ? 0 : 1, 0, wide ? 4 : 1);
            Place(top, 0, side);
            Place(buttons, 3, side);
            if (_filters is not null) Place(_filters, 2, side);
        }
        review.SizeChanged += (_, _) => Arrange();
        _root.Add(_review);
        if (!ReducedMotion.IsOn)
        {
            _review.Opacity = 0;
            _ = _review.FadeToAsync(1, 160);
        }
        if (shot.IsVideo || kept) return;
        if (_options.Stamp is not null) await EditAsync();
        await AddFiltersAsync(_review, shot);
    }

    private async Task AddFiltersAsync(Grid review, CameraShot shot)
    {
        var thumbs = await PhotoLab.FilterThumbsAsync(shot.Path, 160);
        if (_review != review || _shot != shot) return; // já saiu da revisão
        var strip = new HorizontalStackLayout { Spacing = 10, Padding = new Thickness(16, 0) };
        for (var i = 0; i < thumbs.Length; i++)
        {
            var (filter, bytes) = (PhotoFilter.All[i], thumbs[i]);
            var frame = new Border { WidthRequest = 60, HeightRequest = 60, Padding = 0, StrokeThickness = 2, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = new Image { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), Aspect = Aspect.AspectFill } };
            var name = White(filter.Name, 12, "JakartaMedium");
            var item = new VerticalStackLayout { Spacing = 5, Children = { frame, name }, BindingContext = filter };
            SemanticProperties.SetDescription(item, $"Filtro {filter.Name}");
            Accessible.SetRole(item, TouchRole.Choice);
            item.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { _filter = filter; Mark(); _editing = EditAsync(); }) });
            strip.Add(item);
        }
        void Mark()
        {
            foreach (var item in strip.Children.Cast<VerticalStackLayout>())
            {
                var on = (PhotoFilter)item.BindingContext == _filter;
                ((Border)item[0]).Stroke = new SolidColorBrush(on ? Color.FromArgb("#E85D04") : Colors.Transparent);
                Accessible.SetIsOn(item, on);
            }
        }
        Mark();
        _filters = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, HeightRequest = 86, Content = strip };
        review.Add(_filters, review.Width > review.Height ? 1 : 0, 2);
    }

    // Sempre a partir da foto original: trocar de filtro várias vezes não estraga a imagem.
    private async Task EditAsync()
    {
        if (_shot is not { } shot) return;
        var edit = ++_edit;
        var edited = await PhotoLab.FinishAsync(shot, _filter, _turns, StampText());
        if (edit != _edit || _shot != shot)
        {
            if (edited != shot) TryDelete(edited.Path);
            return;
        }
        if (_edited is { } old && old != shot) TryDelete(old.Path);
        _edited = edited;
        if (_photo is not null) _photo.Source = ImageSource.FromFile(edited.Path);
    }

    private async Task AcceptAsync()
    {
        await _editing; // o último filtro pode ainda estar sendo aplicado
        if (_edited is not { } shot || _closing) return;
        if (_shot is { } original && original != shot) TryDelete(original.Path);
        _shots.Add(shot);
        Haptics.Confirm();
        await CloseAsync();
    }

    private void RemoveKept()
    {
        if (_shot is { } shot && _shots.Remove(shot)) TryDelete(shot.Path);
        _kept = true;
        ShowLast();
        Retake();
    }

    private async void Retake()
    {
        if (_review is not { } review) return;
        if (!_kept)
        {
            if (_shot is { } shot) TryDelete(shot.Path);
            if (_edited is { } edited && edited != _shot) TryDelete(edited.Path);
        }
        CloseReviewPlayer();
        _shot = _edited = null;
        _photo = null;
        _review = null;
        _root.Remove(review);
        UpdateTools();
        if (_camera is not { } camera) return;
        try
        {
            await camera.StartCameraPreview(_closed.Token);
            SetZoom(_zoom);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            ShowNotice(FluentIcons.CameraOff24, "A câmera não voltou", error.Message, null, null);
        }
    }

    private void CloseReviewPlayer()
    {
        _player?.Stop();
        _player?.Handler?.DisconnectHandler();
        _player = null;
    }

    private static Button Action(string text, string background, Action run)
    {
        var button = new Button { Text = text, BackgroundColor = Color.FromArgb(background), TextColor = Colors.White, FontFamily = "JakartaSemiBold", FontSize = 16, HeightRequest = 50, CornerRadius = 25 };
        button.Clicked += (_, _) => run();
        return button;
    }
}
// /snippet:control.camerareview
