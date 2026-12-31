using System.Globalization;
using CommunityToolkit.Maui.Media;
using ComponentVault.Lib.Showcase.Touches;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Speeches;

/// <summary>Uma trilha inventada, para a busca.</summary>
public sealed record SpokenTrail(string Name, string Detail);

[ShowcasePreview("speech.styled")]
public partial class SpeechStyledPreview : ContentView
{
    private static readonly SpokenTrail[] Trails =
    [
        new("Trilha da Pedra Alta", "7,4 km, difícil"), new("Cachoeira do Poço Azul", "3,2 km, fácil"), new("Mirante da Serra", "5,1 km, média"),
        new("Praia do Farol", "2,8 km, fácil"), new("Travessia do Vale", "14 km, difícil"),
    ];

    private readonly VoiceEar _search;
    private readonly VoiceEar _note;
    private readonly Dictation _dictation = new();
    private readonly Span _firm = new();
    private readonly Span _tentative = new();
    private bool _filling; // o texto está vindo da voz, não do teclado

    public SpeechStyledPreview()
    {
        InitializeComponent();

        // snippet:speech.styled.search
        // Três segundos de silêncio encerram: numa busca, ninguém quer tocar de novo para dizer que acabou.
        _search = VoiceEars.For(this, () => new ToolkitEngine(silence: TimeSpan.FromSeconds(3)));
        SearchMic.Ear = SearchNotice.Ear = SearchPhrases.Ear = _search;
        _search.Changed += () => SearchStatus.Text = _search.State.Say(TapWord.Say("Toque no microfone ou digite"));
        _search.Hearing += phrase => Fill(phrase, [phrase]);
        _search.Heard += guesses => Fill(null, guesses);
        // /snippet:speech.styled.search
        SearchPhrases.Phrases = ["quero ver a pedra alta", "cachoeira", "praia do farol"];
        SearchStatus.Text = EarState.Idle.Say(TapWord.Say("Toque no microfone ou digite"));
        ShowResults([.. Trails.Select(trail => trail.Name)]);

        // snippet:speech.styled.dictation
        _note = VoiceEars.For(this, () => new ToolkitEngine());
        _note.KeepsListening = true;
        NoteMic.Ear = NoteNotice.Ear = NotePhrases.Ear = _note;
        _note.Changed += OnNoteChanged;
        _note.Hearing += phrase => { _dictation.Hear(phrase); ShowNote(); };
        _note.Heard += guesses =>
        {
            if (_dictation.Settle(guesses[0])) Haptics.Tick();
            ShowNote();
        };
        // /snippet:speech.styled.dictation
        NotePhrases.Phrases = ["oi vírgula cheguei bem ponto final", "você vem hoje ponto de interrogação", "apaga isso"];
        _firm.SetThemeColor(Span.TextColorProperty, "Ink");
        _tentative.SetThemeColor(Span.TextColorProperty, "InkTertiary");
        _firm.LineHeight = _tentative.LineHeight = 1.45;
        NoteLive.FormattedText = new FormattedString { Spans = { _firm, _tentative } };
        OnNoteChanged();
    }

    private void Fill(string? phrase, IReadOnlyList<string> guesses)
    {
        var (query, items) = SpokenSearch.Find(guesses, [.. Trails.Select(trail => trail.Name)]);
        _filling = true;
        SearchField.Text = phrase ?? query;
        _filling = false;
        ShowResults(items);
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        if (_filling) return;
        _search.Cancel(); // começou a digitar: a voz sai de cena
        ShowResults(SpokenSearch.Find([e.NewTextValue ?? ""], [.. Trails.Select(trail => trail.Name)]).Items);
    }

    private void ShowResults(IReadOnlyList<string> names)
    {
        SearchResults.Children.Clear();
        foreach (var trail in names.Select(name => Trails.First(trail => trail.Name == name)))
        {
            var title = new Label { Text = trail.Name };
            var detail = new Label { Text = trail.Detail };
            title.SetDynamicResource(StyleProperty, "CardTitle");
            detail.SetDynamicResource(StyleProperty, "BodySmall");
            SearchResults.Children.Add(new VerticalStackLayout { Spacing = 1, Padding = new Thickness(0, 9), Children = { title, detail } });
        }

        if (names.Count > 0) return;
        var empty = new Label { Text = "Nenhuma trilha com esse nome", Margin = new Thickness(0, 14) };
        empty.SetDynamicResource(StyleProperty, "BodySmall");
        SearchResults.Children.Add(empty);
    }

    private void OnNoteChanged()
    {
        NoteStatus.Text = _note.State.Say(_dictation.IsEmpty ? "Diga “vírgula”, “nova linha”…" : "Diga “apaga isso”");
        // Ao começar, junta o que foi escrito à mão; ao terminar, devolve tudo ao campo.
        if (_note.IsOn && !NoteLive.IsVisible) _dictation.Continue(NoteEditor.Text ?? "");
        if (!_note.IsOn) _dictation.Forget();
        (NoteEditor.IsVisible, NoteLive.IsVisible) = (!_note.IsOn, _note.IsOn);
        FieldFrames.Apply(NoteFrame, _note.IsOn);
        ShowNote();
    }

    private void ShowNote()
    {
        (_firm.Text, _tentative.Text) = (_dictation.Firm, _dictation.Tentative);
        NoteUndo.IsVisible = _dictation.CanUndo;
        if (_note.IsOn) return;
        _filling = true;
        NoteEditor.Text = _dictation.Text;
        _filling = false;
    }

    private void OnNoteTyped(object? sender, TextChangedEventArgs e)
    {
        if (!_filling) NoteUndo.IsVisible = false; // desfazer é da fala; o que foi digitado, o teclado desfaz
    }

    private void OnNoteFocus(object? sender, FocusEventArgs e) => FieldFrames.Apply(NoteFrame, e.IsFocused || _note.IsOn);

    private void OnNoteUndo(object? sender, EventArgs e)
    {
        _dictation.Undo();
        ShowNote();
    }
}

[ShowcasePreview("speech.custom")]
public partial class SpeechCustomPreview : ContentView
{
    private const string TableIdle = "Diga quantas pessoas, o dia e a hora";
    private const string ChatIdle = "Segure o microfone e fale";
    private readonly RippleTile[] _tiles;
    private readonly Label[] _slots;
    private readonly VoiceEar _chat;
    private readonly VoiceEar _tape;
    private SpokenBooking _booking = new(null, null, null);

    public SpeechCustomPreview()
    {
        InitializeComponent();

        // snippet:speech.custom.guesses
        var orb = VoiceEars.For(this, () => new SystemEngine());
        Orb.Ear = OrbNotice.Ear = OrbPhrases.Ear = orb;
        orb.Changed += () =>
        {
            if (orb.State == EarState.Idle) { if (OrbText.Text == EarState.Finishing.Say("") || orb.Trouble != EarTrouble.None) OrbText.Text = TapWord.Say("Toque e fale"); return; }
            GuessBlock.IsVisible = false;
            if (orb.Phrase.Length == 0) OrbText.Text = orb.State.Say("");
        };
        orb.Hearing += phrase => OrbText.Text = phrase;
        orb.Heard += guesses =>
        {
            OrbText.Text = $"“{guesses[0]}”";
            ShowGuesses(guesses);
        };
        // /snippet:speech.custom.guesses
        OrbText.Text = TapWord.Say("Toque e fale");
        OrbPhrases.OtherGuesses["a cela está no canto"] = ["a sela está no canto", "a cela está no campo"];
        OrbPhrases.Phrases = ["a cela está no canto", "que horas são"];

        // snippet:speech.custom.booking
        var table = VoiceEars.For(this, () => new SystemEngine());
        TableMic.Ear = TableNotice.Ear = TablePhrases.Ear = table;
        table.Hearing += phrase => TableStatus.Text = phrase;
        table.Heard += guesses =>
        {
            var said = SpokenBooking.Read(guesses[0], DateOnly.FromDateTime(DateTime.Today));
            _booking = said.Over(_booking);
            ShowBooking();
            if (said.IsEmpty) TableStatus.Text = "Não achei pessoas, dia nem hora na frase";
        };
        // /snippet:speech.custom.booking
        table.Changed += () => { if (table.Phrase.Length == 0 || table.State == EarState.Idle) { if (table.IsOn) TableStatus.Text = table.State.Say(""); else ShowBooking(); } };
        TablePhrases.Phrases = ["mesa para quatro, sexta às oito da noite", "para duas pessoas", "amanhã ao meio-dia"];
        _slots = [Slot(0, "Pessoas"), Slot(1, "Dia"), Slot(2, "Hora")];
        ShowBooking();

        // snippet:speech.custom.home
        _tiles = [.. Rooms.Children.OfType<RippleTile>()];
        string[] names = [.. _tiles.Select(tile => tile.Title)];
        var home = VoiceEars.For(this, () => new SystemEngine(expected: names));
        HomeMic.Ear = HomeNotice.Ear = HomePhrases.Ear = home;
        home.Changed += () => { if (home.IsOn && home.Phrase.Length == 0) HomeStatus.Text = home.State.Say(""); else if (home.Trouble != EarTrouble.None) HomeStatus.Text = TapWord.Say("Toque num cartão ou fale"); };
        home.Hearing += phrase => HomeStatus.Text = phrase;
        home.Heard += guesses =>
        {
            // O primeiro palpite que traz uma ordem ganha.
            var orders = guesses.Select(guess => SpokenCommands.Read(guess, names)).FirstOrDefault(found => found.Count > 0) ?? [];
            foreach (var (name, on) in orders) _tiles.First(tile => tile.Title == name).IsOn = on;
            if (orders.Count > 0) Haptics.Confirm();
            HomeStatus.Text = orders.Count == 0 ? $"Não achei uma ordem em “{guesses[0]}”" : string.Join(", ", orders.Select(order => Told(order.Name, order.On)));
        };
        // /snippet:speech.custom.home
        HomeStatus.Text = TapWord.Say("Toque num cartão ou fale");
        HomePhrases.Phrases = ["acende a sala e a varanda", "abre o portão e desliga a música", "apaga tudo"];

        _chat = VoiceEars.For(this, () => new SystemEngine());
        Hold.Ear = ChatNotice.Ear = _chat;
        _chat.Changed += () => { if (_chat.Phrase.Length == 0 || !_chat.IsOn) ChatStatus.Text = _chat.State.Say(ChatIdle); };
        _chat.Hearing += phrase => ChatStatus.Text = phrase;
        _chat.Heard += guesses => AddMessage(Dictation.Write("", guesses[0]), mine: true);
        Hold.Sliding += OnSliding;
        ChatStatus.Text = ChatIdle;
        AddMessage("Que horas você chega?", mine: false);

        _tape = VoiceEars.For(this, () => new SystemEngine());
        TapeNotice.Ear = _tape;
        TapeBlock.IsVisible = SystemEngine.ReadsRecordings;
        _tape.Changed += () => TapeButton.Text = _tape.IsOn ? "Parar" : "Escolher áudio";
        _tape.Hearing += phrase => TapeText.Text = phrase;
        _tape.Heard += guesses => TapeText.Text = Dictation.Write("", guesses[0]);
    }

    // snippet:speech.custom.tape
    private async void OnChooseTape(object? sender, EventArgs e)
    {
        if (_tape.IsOn) { _tape.Cancel(); return; }
        try
        {
            if (await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Escolha um WAV" }) is not { } file) return;
            using var memory = new MemoryStream();
            await using (var stream = await file.OpenReadAsync()) await stream.CopyToAsync(memory);
            var recording = WavFile.Read(memory.ToArray());
            TapeStatus.IsVisible = true;
            TapeStatus.Text = recording is null ? "Este arquivo não é um WAV de 16 bits" : $"{file.FileName}, {recording.Length.TotalSeconds:0.0} s";
            if (recording is null) return;
            TapeText.Text = "Transcrevendo…";
            await _tape.StartAsync(new SystemEngine(recording: recording));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { TapeStatus.Text = "Não deu para abrir o arquivo"; }
    }
    // /snippet:speech.custom.tape

    private void ShowGuesses(IReadOnlyList<string> guesses)
    {
        Guesses.Children.Clear();
        foreach (var guess in guesses.Skip(1))
        {
            var button = new Button { Text = guess };
            button.SetDynamicResource(StyleProperty, "SecondaryButtonSmall");
            button.Clicked += (_, _) => { OrbText.Text = $"“{guess}”"; ShowGuesses([guess, .. guesses.Where(other => other != guess)]); };
            Guesses.Children.Add(new Grid { Padding = new Thickness(0, 0, 8, 8), Children = { button } });
        }

        GuessBlock.IsVisible = guesses.Count > 1;
    }

    private Label Slot(int column, string name)
    {
        var title = new Label { Text = name };
        title.SetDynamicResource(StyleProperty, "BodySmall");
        var value = new Label { FontFamily = "JakartaBold", FontSize = 19, LineBreakMode = LineBreakMode.TailTruncation };
        var box = new Border { StrokeThickness = 0, Padding = new Thickness(12, 10), StrokeShape = new RoundRectangle { CornerRadius = 14 }, Content = new VerticalStackLayout { Spacing = 2, Children = { title, value } } };
        box.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        Grid.SetColumn(box, column);
        Slots.Children.Add(box);
        return value;
    }

    private void ShowBooking()
    {
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        string?[] values = [_booking.People?.ToString(culture), _booking.Day?.ToString("ddd d", culture).Replace(".", ""), _booking.Time?.ToString("HH:mm", culture)];
        string[] missing = [.. new[] { "as pessoas", "o dia", "a hora" }.Where((_, i) => values[i] is null)];
        for (var i = 0; i < _slots.Length; i++)
        {
            var text = values[i] ?? "–";
            var isNew = _slots[i].Text is { } before && before != text && values[i] is not null;
            _slots[i].Text = text;
            _slots[i].SetThemeColor(Label.TextColorProperty, values[i] is null ? "InkTertiary" : "Ink");
            if (isNew && !ReducedMotion.IsOn) { _slots[i].Scale = 1.15; _ = _slots[i].ScaleToAsync(1, 260, Easing.CubicOut); }
        }

        TableButton.IsEnabled = missing.Length == 0;
        TableButton.Text = "Reservar";
        TableStatus.Text = missing.Length switch { 3 => TableIdle, 0 => "Confira e reserve", _ => $"Falta dizer {string.Join(" e ", missing)}" };
    }

    private void OnReserve(object? sender, EventArgs e)
    {
        Haptics.Confirm();
        _booking = new(null, null, null);
        ShowBooking();
        TableStatus.Text = "Mesa reservada";
    }

    private string Told(string name, bool on)
    {
        var tile = _tiles.First(tile => tile.Title == name);
        return $"{name} {(on ? tile.OnText : tile.OffText).ToLowerInvariant()}";
    }

    private void OnSliding(object? sender, double gone)
    {
        (ChatStatus.TranslationX, ChatStatus.Opacity) = (-24 * gone, 1 - 0.6 * gone);
        if (gone > 0.15 && _chat.IsOn) ChatStatus.Text = "Deslize para desistir";
    }

    private void AddMessage(string text, bool mine)
    {
        var label = new Label { Text = text, FontFamily = "JakartaRegular", FontSize = 16, LineHeight = 1.3 };
        label.SetThemeColor(Label.TextColorProperty, "Ink");
        var bubble = new Border
        {
            StrokeThickness = 0, Padding = new Thickness(14, 10), Content = label, HorizontalOptions = mine ? LayoutOptions.End : LayoutOptions.Start,
            Margin = mine ? new Thickness(48, 0, 0, 0) : new Thickness(0, 0, 48, 0),
            StrokeShape = new RoundRectangle { CornerRadius = mine ? new CornerRadius(14, 14, 14, 4) : new CornerRadius(14, 14, 4, 14) },
        };
        bubble.SetThemeColor(BackgroundColorProperty, mine ? "AccentTint" : "SurfaceAlt");
        // Guarda só as últimas: é uma amostra, não uma conversa.
        if (Chat.Children.Count >= 4) Chat.Children.RemoveAt(1);
        Chat.Children.Add(bubble);
        if (!mine || ReducedMotion.IsOn) return;
        (bubble.Opacity, bubble.TranslationY) = (0, 12);
        _ = bubble.FadeToAsync(1, 180);
        _ = bubble.TranslateToAsync(0, 0, 220, Easing.CubicOut);
    }
}

[ShowcasePreview("speech.toolkit")]
public partial class SpeechToolkitPreview : ContentView
{
    private static readonly string[] Cultures = ["pt-BR", "en-US", "es-ES"];
    private readonly List<string> _log = [];
    private ISpeechToText? _speech;
    private string _text = "";

    public SpeechToolkitPreview()
    {
        InitializeComponent();
        OnOptionChanged(this, 0);
        Unloaded += async (_, _) => await StopAsync();
    }

    // snippet:speech.toolkit.code
    private async void OnListen(object? sender, EventArgs e)
    {
        if (_speech is not null) { await StopAsync(); return; }

        var speech = Where.SelectedIndex == 0 ? SpeechToText.Default : OfflineSpeechToText.Default;
        if (!await speech.RequestPermissions()) { Notice.Show(EarTrouble.MicrophoneDenied); return; }

        Notice.Show(EarTrouble.None);
        _log.Clear();
        _text = "";
        Result.Text = EarState.Starting.Say("");
        Forget(speech); // de uma escuta anterior que ainda esperava o resultado
        speech.RecognitionResultUpdated += OnUpdated;
        speech.RecognitionResultCompleted += OnCompleted;
        speech.StateChanged += OnStateChanged;
        _speech = speech;
        ListenButton.Text = "Parar";

        var options = new SpeechToTextOptions
        {
            Culture = CultureInfo.GetCultureInfo(Cultures[Language.SelectedIndex]),
            ShouldReportPartialResults = Partials.IsToggled,
            AutoStopSilenceTimeout = Silence.SelectedIndex switch { 1 => TimeSpan.FromSeconds(2), 2 => TimeSpan.FromSeconds(5), _ => TimeSpan.MaxValue },
        };
        try
        {
            Write($"StartListenAsync({options.Culture.Name})");
            await speech.StartListenAsync(options, CancellationToken.None);
            if (_speech == speech && _text.Length == 0) Result.Text = EarState.Listening.Say("");
        }
        catch (Exception error)
        {
            Write(error.GetType().Name);
            Notice.Show(EarTroubles.From(error));
            await StopAsync();
        }
    }

    // Os avisos podem chegar fora da thread da tela.
    private void OnUpdated(object? sender, SpeechToTextRecognitionResultUpdatedEventArgs e) => Dispatcher.Dispatch(() =>
    {
        // No Android vem a frase inteira; no Windows, só o pedaço novo.
        Result.Text = _text = OperatingSystem.IsWindows() ? $"{_text} {e.RecognitionResult}".Trim() : e.RecognitionResult;
        Write($"Updated \"{e.RecognitionResult}\"");
    });

    private void OnCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e) => Dispatcher.Dispatch(async () =>
    {
        var result = e.RecognitionResult;
        Write(result.IsSuccessful ? $"Completed \"{result.Text}\"" : $"Completed: {result.Exception.Message}");
        if (result.IsSuccessful && result.Text.Length > 0 && !OperatingSystem.IsWindows()) _text = result.Text;
        if (_text.Length == 0) Notice.Show(EarTroubles.From(result.Exception));
        await StopAsync();
    });

    private void OnStateChanged(object? sender, SpeechToTextStateChangedEventArgs e) => Dispatcher.Dispatch(() =>
    {
        StateText.Text = $"CurrentState: {e.State}";
        Write($"State {e.State}");
    });

    private async Task StopAsync()
    {
        if (_speech is not { } speech) return;
        _speech = null;
        ListenButton.Text = "Ouvir";
        Result.Text = _text.Length > 0 ? _text : "O texto aparece aqui";
        await speech.StopListenAsync(CancellationToken.None);
        // O resultado ainda pode chegar depois de parar: só então os avisos são desligados.
        await Task.Delay(1500);
        if (_speech != speech) Forget(speech);
    }

    private void Forget(ISpeechToText speech)
    {
        speech.RecognitionResultUpdated -= OnUpdated;
        speech.RecognitionResultCompleted -= OnCompleted;
        speech.StateChanged -= OnStateChanged;
    }
    // /snippet:speech.toolkit.code

    private async void OnOptionChanged(object? sender, int index)
    {
        WhereHint.Text = Where.SelectedIndex == 0
            ? "SpeechToText: usa o serviço de fala do sistema, que pode enviar o áudio pela internet."
            : "OfflineSpeechToText: o áudio não sai do aparelho. No Android 14 ou mais novo, a primeira vez baixa o idioma; no Windows, ele já precisa estar instalado.";
        await StopAsync();
    }

    private void Write(string line)
    {
        _log.Add(line);
        Log.Text = string.Join('\n', _log.TakeLast(8));
    }
}
