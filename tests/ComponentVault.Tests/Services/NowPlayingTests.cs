using ComponentVault.Lib.Showcase.Audios;

namespace ComponentVault.Tests.Services;

/// <summary>Player "Tocando agora": a fila, o lugar de cada peça e o que cada gesto quer dizer, tudo sem som nem tela.</summary>
public class NowPlayingTests
{
    private static PlayQueue Queue() => new(
    [
        new("Um", "A", "1.wav", "#000", "#111"), new("Dois", "B", "2.wav", "#000", "#111"), new("Três", "C", "3.wav", "#000", "#111"),
    ]);

    // ---- Fila ----

    [Fact]
    public void Queue_walks_to_the_end_and_stops_there()
    {
        var queue = Queue();
        Assert.Null(queue.Current);
        Assert.Null(queue.Upcoming);
        Assert.False(queue.Next());

        queue.Start(1);
        Assert.Equal("Três", queue.Upcoming?.Title);
        Assert.True(queue.Next());
        Assert.Null(queue.Upcoming);
        Assert.False(queue.Next());
        Assert.Equal("Três", queue.Current?.Title);

        queue.Loops = true;
        Assert.Equal("Um", queue.Upcoming?.Title);
        Assert.True(queue.Next());
        Assert.Equal(0, queue.Index);

        queue.Stop();
        Assert.Null(queue.Current);
    }

    [Theory]
    [InlineData(1, 1, false, true, 0)]   // logo no começo: a faixa anterior
    [InlineData(1, 5, false, false, 1)]  // no meio: recomeça a mesma
    [InlineData(0, 1, false, false, 0)]  // não há anterior
    [InlineData(0, 1, true, true, 2)]    // repetindo, dá a volta
    public void Previous_depends_on_how_far_it_is(int start, int seconds, bool loops, bool moves, int index)
    {
        var queue = Queue();
        queue.Loops = loops;
        queue.Start(start);
        Assert.Equal(moves, queue.Previous(TimeSpan.FromSeconds(seconds)));
        Assert.Equal(index, queue.Index);
    }

    // ---- Intenção ----

    [Fact]
    public void Button_follows_the_intent_while_a_track_loads()
    {
        var intent = new PlayIntent();
        intent.Play();
        Assert.False(intent.Report(plays: false, isPaused: false)); // carregando
        Assert.False(intent.Report(plays: false, isPaused: true));  // em pausa, antes de começar
        Assert.True(intent.IsPlaying);
        Assert.False(intent.Report(plays: true, isPaused: false));
        Assert.True(intent.IsPlaying);
    }

    [Fact]
    public void A_pause_from_outside_reaches_the_button()
    {
        var intent = new PlayIntent();
        intent.Play();
        intent.Report(plays: true, isPaused: false);
        Assert.True(intent.Report(plays: false, isPaused: true)); // tecla de mídia
        Assert.False(intent.IsPlaying);
        Assert.False(intent.Report(plays: false, isPaused: true));
        Assert.True(intent.Report(plays: true, isPaused: false));
        Assert.True(intent.IsPlaying);

        intent.Pause();
        Assert.False(intent.Report(plays: false, isPaused: true)); // a pausa pedida aqui não é novidade
    }

    // ---- Lugar das peças ----

    public static TheoryData<double, double, double> Frames => new() { { 314, 540, 1 }, { 314, 540, 1.3 }, { 880, 540, 1 }, { 411, 860, 1 }, { 280, 480, 1 } };

    [Theory]
    [MemberData(nameof(Frames))]
    public void Small_player_fits_the_bar_and_nothing_overlaps(double width, double height, double text)
    {
        var sheet = new PlayerSheet(width, height, text);
        var cover = sheet.CoverAt(0);
        Assert.Equal(PlayerSheet.MiniCover, sheet.Cover * cover.Scale, 3);
        Assert.InRange(cover.Y + PlayerSheet.MiniCover, 0, PlayerSheet.Bar);
        Assert.True(sheet.TitleAt(0).X >= cover.X + PlayerSheet.MiniCover);
        Assert.InRange(sheet.TitleAt(0).Y, 0, sheet.ArtistAt(0).Y);
        Assert.True(sheet.TitleAt(0).X + (sheet.MiniTextWidth * sheet.TitleAt(0).Scale) <= sheet.PlayAt(0).X);
        Assert.True(sheet.PlayAt(0).X + 44 <= sheet.NextAt(0).X);
        Assert.True(sheet.NextAt(0).X + 44 <= width - PlayerSheet.Margin);
    }

    [Theory]
    [MemberData(nameof(Frames))]
    public void Open_player_stacks_from_top_to_bottom_inside_the_frame(double width, double height, double text)
    {
        var sheet = new PlayerSheet(width, height, text);
        double[] tops = [56, sheet.CoverAt(1).Y, sheet.CoverAt(1).Y + sheet.Cover, sheet.TitleAt(1).Y, sheet.ArtistAt(1).Y, sheet.WaveAt.Y, sheet.TimesAt.Y, sheet.PlayAt(1).Y, height - PlayerSheet.PlaySize];
        for (var i = 1; i < tops.Length; i++) Assert.True(tops[i] >= tops[i - 1] - 0.01, $"peça {i}: {tops[i]:0} depois de {tops[i - 1]:0}");
        Assert.True(sheet.PreviousAt.X >= 0 && sheet.NextAt(1).X + PlayerSheet.SideSize <= width);
        Assert.Equal(width / 2, sheet.PlayAt(1).X + (PlayerSheet.PlaySize / 2), 3);
        Assert.Equal(1, sheet.CoverAt(1).Scale);
    }

    [Fact]
    public void Pieces_travel_in_a_straight_line()
    {
        var sheet = new PlayerSheet(314, 540);
        var (a, m, b) = (sheet.CoverAt(0), sheet.CoverAt(0.5), sheet.CoverAt(1));
        Assert.Equal((a.X + b.X) / 2, m.X, 6);
        Assert.Equal((a.Y + b.Y) / 2, m.Y, 6);
        Assert.Equal(0, PlayerSheet.Fade(0.2, 0.5, 1));
        Assert.Equal(0.5, PlayerSheet.Fade(0.75, 0.5, 1), 6);
        Assert.Equal(1, PlayerSheet.Fade(1.2, 0.5, 1));
    }

    // ---- Gestos ----

    [Theory]
    [InlineData(true, false, 0, -120, 0, SheetAction.Next)]        // arrastou um terço para a esquerda
    [InlineData(true, false, 0, 120, 0, SheetAction.Previous)]
    [InlineData(true, false, 0, -40, 0, SheetAction.None)]         // pouco: volta ao lugar
    [InlineData(true, true, 1, -40, -900, SheetAction.Next)]       // curto e rápido vale
    [InlineData(true, false, 0, -120, 900, SheetAction.None)]      // voltou no fim: desistiu
    [InlineData(false, false, 0.6, -300, 0, SheetAction.Open)]
    [InlineData(false, false, 0.1, -40, -900, SheetAction.Open)]
    [InlineData(false, false, 0.2, -90, 0, SheetAction.None)]
    [InlineData(false, false, 0, 40, 0, SheetAction.Dismiss)]      // pequeno, para baixo: fecha
    [InlineData(false, false, 0, 10, 0, SheetAction.None)]
    [InlineData(false, false, 0, 10, 900, SheetAction.Dismiss)]
    [InlineData(false, true, 0.3, 330, 0, SheetAction.Close)]      // aberto, para baixo: só recolhe
    [InlineData(false, true, 0.9, 40, 900, SheetAction.Close)]
    [InlineData(false, true, 0.8, 90, 0, SheetAction.None)]
    public void Each_gesture_means_one_thing(bool sideways, bool isOpen, double open, double moved, double velocity, SheetAction expected) =>
        Assert.Equal(expected, new PlayerSheet(314, 540).Release(sideways, isOpen, open, moved, velocity));
}
