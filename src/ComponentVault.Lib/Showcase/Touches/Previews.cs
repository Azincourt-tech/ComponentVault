using CommunityToolkit.Mvvm.Input;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Touches;

[ShowcasePreview("touch.base")]
public partial class TouchBasePreview : ContentView
{
    private int _taps;
    private Point _boxAt;
    private double _zoom = 1;

    public TouchBasePreview()
    {
        InitializeComponent();
        // Sem estas duas linhas, no Android a rolagem da página toma o gesto.
        Drag.SetAxis(PanArea, DragAxis.Both);
        Drag.KeepPinch(PinchArea);
    }

    // snippet:touch.base.code
    // A posição vem relativa a qualquer elemento, ou à janela quando se passa nulo.
    private void OnTapped(object? sender, TappedEventArgs e)
    {
        var at = e.GetPosition((View)sender!);
        TapStatus.Text = $"Toque {++_taps}, em {at?.X:0} × {at?.Y:0}.";
    }

    private void OnSecondaryTapped(object? sender, TappedEventArgs e) => TapStatus.Text = "Botão direito.";

    private void OnDoubleTapped(object? sender, TappedEventArgs e) => TapStatus.Text = "Toque duplo.";

    private void OnPointerEntered(object? sender, PointerEventArgs e) => PointerStatus.Text = "Entrou";

    private void OnPointerExited(object? sender, PointerEventArgs e) => PointerStatus.Text = "Saiu";

    private void OnPointerMoved(object? sender, PointerEventArgs e) => ShowPointer("Andando", sender, e);

    private void OnPointerPressed(object? sender, PointerEventArgs e) => ShowPointer("Pressionado", sender, e);

    private void OnPointerReleased(object? sender, PointerEventArgs e) => ShowPointer("Solto", sender, e);

    private void ShowPointer(string what, object? sender, PointerEventArgs e)
    {
        var at = e.GetPosition((View)sender!);
        PointerStatus.Text = $"{what} em {at?.X:0} × {at?.Y:0}";
    }

    private void OnSwiped(object? sender, SwipedEventArgs e) =>
        SwipeStatus.Text = e.Direction == SwipeDirection.Left ? "← para a esquerda" : "para a direita →";

    // TotalX e TotalY contam desde o começo do gesto: some-os ao lugar em que a caixa estava.
    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started) _boxAt = new Point(PanBox.TranslationX, PanBox.TranslationY);
        if (e.StatusType != GestureStatus.Running) return;
        PanBox.TranslationX = Math.Clamp(_boxAt.X + e.TotalX, 0, PanArea.Width - PanBox.Width);
        PanBox.TranslationY = Math.Clamp(_boxAt.Y + e.TotalY, 0, PanArea.Height - PanBox.Height);
    }

    // A escala vem em relação ao evento anterior, e não ao começo da pinça.
    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status != GestureStatus.Running) return;
        _zoom = Math.Clamp(_zoom * e.Scale, 0.5, 3);
        PinchText.Scale = _zoom;
    }

    private void OnDragStarting(object? sender, DragStartingEventArgs e) => e.Data.Text = "Entregue";

    private void OnDragOver(object? sender, DragEventArgs e) => DropStatus.Text = "Pode soltar";

    private void OnDragLeave(object? sender, DragEventArgs e) => DropStatus.Text = "Solte aqui";

    private async void OnDrop(object? sender, DropEventArgs e) => DropStatus.Text = await e.Data.GetTextAsync();
    // /snippet:touch.base.code
}

[ShowcasePreview("touch.styled")]
public partial class TouchStyledPreview : ContentView
{
    private static readonly (string From, string Text)[] Mails = [("Marina", "Fotos da trilha de sábado"), ("Clube da Serra", "Inscrição confirmada"), ("Rui", "Carona para o festival?"), ("Biblioteca", "O livro vence na sexta")];
    private readonly List<MailRow> _mails = [];
    private readonly RelayCommand<MailRow> _hold;
    private readonly RelayCommand<MailRow> _tap;
    private View? _dragged;
    private bool _saved;
    private bool _liked;
    private bool _selecting;

    public TouchStyledPreview()
    {
        InitializeComponent();
        _hold = new RelayCommand<MailRow>(OnMailHeld);
        _tap = new RelayCommand<MailRow>(OnMailTapped);
        foreach (var (from, text) in Mails)
        {
            var row = new MailRow(from, text);
            LongPress.SetHeldName(row, "Selecionar");
            LongPress.SetHeld(row, _hold);
            LongPress.SetTapped(row, _tap);
            LongPress.SetParameter(row, row);
            _mails.Add(row);
            MailList.Children.Add(row);
        }
        foreach (var task in new[] { "Comprar corda", "Revisar mapa", "Carregar lanterna" }) Todo.Children.Add(TaskCard(task));
        ShowMails();
    }

    private void OnCardTapped(object? sender, TappedEventArgs e)
    {
        _saved = !_saved;
        CardIcon.Icon = _saved ? FluentIcons.Checkmark24 : FluentIcons.Bookmark24;
        CardIcon.SetDynamicResource(MauiIcon.IconColorProperty, _saved ? "AccentText" : "InkSecondary");
        CardStatus.Text = _saved ? "Guardada" : "7,4 km, 3 horas";
    }

    // snippet:touch.styled.like
    // O toque duplo só curte, nunca descurte: quem toca rápido demais não desfaz sem querer.
    private void OnPhotoDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (!_liked) SetLiked(true);
        if (e.GetPosition(Photo) is not { } at) return;
        (Burst.TranslationX, Burst.TranslationY) = (at.X - Burst.WidthRequest / 2, at.Y - Burst.HeightRequest / 2);
        _ = BurstAsync();
    }

    private async Task BurstAsync()
    {
        Burst.CancelAnimations();
        (Burst.Opacity, Burst.Scale) = (1, ReducedMotion.IsOn ? 1 : 0.4);
        if (!ReducedMotion.IsOn) await Burst.ScaleToAsync(1, 260, Easing.SpringOut);
        await Task.Delay(320);
        await Burst.FadeToAsync(0, 220);
    }

    private void OnLikeClicked(object? sender, EventArgs e) => SetLiked(!_liked);

    private void SetLiked(bool liked)
    {
        _liked = liked;
        LikeButton.Text = liked ? "Curtida" : "Curtir";
        if (liked) Haptics.Confirm();
    }
    // /snippet:touch.styled.like

    // snippet:touch.styled.select
    private void OnMailHeld(MailRow? row)
    {
        _selecting = true;
        row!.IsSelected = !row.IsSelected;
        ShowMails();
    }

    private void OnMailTapped(MailRow? row)
    {
        if (!_selecting)
        {
            row!.IsRead = true; // fora da seleção, o toque abre a mensagem
            return;
        }
        row!.IsSelected = !row.IsSelected;
        ShowMails();
    }

    private void OnMailButtonClicked(object? sender, EventArgs e)
    {
        _selecting = !_selecting;
        ShowMails();
    }

    private void ShowMails()
    {
        if (!_selecting) foreach (var row in _mails) row.IsSelected = false;
        foreach (var row in _mails) row.ShowsCheck = _selecting;
        var count = _mails.Count(row => row.IsSelected);
        MailTitle.Text = !_selecting ? "Segurar para selecionar" : count switch { 0 => TapWord.Say("Toque para escolher"), 1 => "1 selecionada", _ => $"{count} selecionadas" };
        MailButton.Text = _selecting ? "Cancelar" : "Selecionar";
    }
    // /snippet:touch.styled.select

    // snippet:touch.styled.drag
    private Border TaskCard(string text)
    {
        var label = new Label { Text = text, VerticalOptions = LayoutOptions.Center, LineHeight = 1.2 };
        label.SetDynamicResource(StyleProperty, "BodySmall");
        var move = new MauiIcon { Icon = FluentIcons.ArrowSwap20, IconSize = 18, HeightRequest = 20, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        move.SetDynamicResource(MauiIcon.IconColorProperty, "InkSecondary");
        var arrow = new Grid { WidthRequest = 40, MinimumHeightRequest = 44, BackgroundColor = Colors.Transparent, Children = { move } };
        SemanticProperties.SetDescription(arrow, $"Mover {text} para a outra coluna");
        Grid.SetColumn(arrow, 1);

        var card = new Border
        {
            StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Padding = new Thickness(12, 4, 0, 4),
            Content = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], Children = { label, arrow } },
        };
        card.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        card.SetThemeBrush(Border.StrokeProperty, "Hairline");

        var drag = new DragGestureRecognizer();
        drag.DragStarting += (_, e) =>
        {
            e.Data.Text = text;
            _dragged = card;
            card.Opacity = 0.4;
        };
        drag.DropCompleted += (_, _) => (card.Opacity, _dragged) = (1, null);
        card.GestureRecognizers.Add(drag);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) => MoveTask(card, Todo.Children.Contains(card) ? Done : Todo);
        arrow.GestureRecognizers.Add(tap);
        return card;
    }

    private void OnTaskOver(object? sender, DragEventArgs e)
    {
        // Só aceita tarefa daqui: texto vindo de outro app não entra.
        e.AcceptedOperation = _dragged is null ? DataPackageOperation.None : DataPackageOperation.Copy;
        if (_dragged is not null) ColumnOf(sender).SetThemeBrush(Border.StrokeProperty, "Accent");
    }

    private void OnTaskLeave(object? sender, DragEventArgs e) => ColumnOf(sender).SetThemeBrush(Border.StrokeProperty, "CardStroke");

    private void OnTaskDrop(object? sender, DropEventArgs e)
    {
        var column = ColumnOf(sender);
        column.SetThemeBrush(Border.StrokeProperty, "CardStroke");
        if (_dragged is null) return;
        MoveTask(_dragged, column == DoneColumn ? Done : Todo);
        Haptics.Confirm();
    }

    private static Border ColumnOf(object? sender) => sender as Border ?? (Border)((Element)sender!).Parent;

    private static void MoveTask(View card, VerticalStackLayout to)
    {
        card.Opacity = 1;
        if (card.Parent == to || card.Parent is not VerticalStackLayout from) return;
        from.Children.Remove(card);
        to.Children.Add(card);
    }
    // /snippet:touch.styled.drag
}

[ShowcasePreview("touch.custom")]
public partial class TouchCustomPreview : ContentView
{
    public TouchCustomPreview() => InitializeComponent();

    // snippet:touch.custom.code
    private void OnRead(object? sender, TouchReading reading)
    {
        (GestureName.Text, GestureDetail.Text) = reading.Kind switch
        {
            TouchKind.Tap => ("Toque", $"{reading.Milliseconds} ms na tela"),
            TouchKind.DoubleTap => ("Toque duplo", "dois toques em menos de 0,3 s"),
            TouchKind.LongPress => ("Toque longo", $"{reading.Milliseconds / 1000.0:0.0} s parado"),
            TouchKind.Swipe => ($"Deslizou {Toward(reading.Direction)}", $"{reading.Distance:0} pontos em {reading.Milliseconds} ms"),
            TouchKind.Drag => ("Arrastou", $"soltou devagar, a {reading.Distance:0} pontos do começo"),
            TouchKind.Pinch => ("Pinça", "dois dedos na tela"),
            _ => (GestureName.Text, GestureDetail.Text),
        };
        SemanticScreenReader.Announce(GestureName.Text);
    }

    private static string Toward(TouchDirection direction) => direction switch
    {
        TouchDirection.Left => "para a esquerda",
        TouchDirection.Right => "para a direita",
        TouchDirection.Up => "para cima",
        _ => "para baixo",
    };
    // /snippet:touch.custom.code
}
