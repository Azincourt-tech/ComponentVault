using ComponentVault.Lib.Showcase.Speeches;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

/// <summary>Fala para texto: o que fazer com a frase e como a escuta começa, espera e termina, tudo sem microfone.</summary>
public class SpeechTests
{
    private static readonly DateOnly Thursday = new(2026, 12, 24);
    private static readonly string[] Trails = ["Trilha da Pedra Alta", "Cachoeira do Poço Azul", "Mirante da Serra", "Praia do Farol"];
    private static readonly string[] Rooms = ["Sala", "Varanda", "Ventilador", "Portão"];

    // ---- Ditado ----

    [Theory]
    [InlineData("oi vírgula tudo bem ponto de interrogação", "Oi, tudo bem?")]
    [InlineData("cheguei ponto final já almocei", "Cheguei. Já almocei")]
    [InlineData("lista dois pontos nova linha pão nova linha leite", "Lista:\nPão\nLeite")]
    [InlineData("ela disse abre aspas volto já fecha aspas", "Ela disse “volto já”")]
    [InlineData("escreva a palavra vírgula aqui", "Escreva a palavra vírgula aqui")]
    [InlineData("Já veio, com pontuação.", "Já veio, com pontuação.")]
    public void PontuacaoFaladaViraPontuacao(string spoken, string written) => Assert.Equal(written, Dictation.Write("", spoken));

    [Fact]
    public void SegundaFalaContinuaAFraseESoGanhaMaiusculaDepoisDoPonto()
    {
        var text = new Dictation();
        text.Settle("comprar pão");
        text.Settle("e leite ponto final");
        text.Settle("depois passar no banco");
        Assert.Equal("Comprar pão e leite. Depois passar no banco", text.Text);
    }

    [Fact]
    public void ApagaIssoTiraSoAUltimaFala()
    {
        var text = new Dictation();
        text.Settle("primeira parte");
        text.Settle("segunda parte");
        Assert.False(text.Settle("Apaga isso."));
        Assert.Equal("Primeira parte", text.Text);
        Assert.False(text.Settle("apaga tudo"));
        Assert.True(text.IsEmpty);
    }

    [Fact]
    public void OQueNaoMudouDeUmaVezParaOutraFicaFirme()
    {
        var text = new Dictation();
        text.Hear("quero");
        Assert.Equal(("", "Quero"), (text.Firm, text.Tentative));
        text.Hear("quero ver a pedra auta");
        text.Hear("quero ver a pedra alta");
        Assert.Equal(("Quero ver a pedra", " alta"), (text.Firm, text.Tentative));
        text.Forget();
        Assert.Equal(("", ""), (text.Firm, text.Tentative));
    }

    [Fact]
    public void PontuacaoPelaMetadeNaoFicaFirme()
    {
        var text = new Dictation();
        text.Hear("você vem hoje ponto de");
        text.Hear("você vem hoje ponto de interrogação");
        Assert.Equal(("Você vem hoje", "?"), (text.Firm, text.Tentative));
    }

    [Fact]
    public void DitadoContinuaOQueFoiCorrigidoAMao()
    {
        var text = new Dictation();
        text.Settle("comprar pam");
        text.Continue("Comprar pão");
        text.Settle("e leite");
        Assert.Equal("Comprar pão e leite", text.Text);
        text.Undo();
        text.Undo();
        Assert.Equal(("Comprar pão", false), (text.Text, text.CanUndo)); // desfazer não apaga o que foi digitado
    }

    // ---- Busca ----

    [Theory]
    [InlineData("quero ver a Pedra Alta", "Pedra Alta")]
    [InlineData("Procurar por mirante.", "mirante")]
    [InlineData("quero ver", "quero ver")]
    public void BuscaTiraOPedidoDoComeco(string spoken, string query) => Assert.Equal(query, SpokenSearch.Clean(spoken));

    [Fact]
    public void ComMaisDeUmPalpiteGanhaOQueAchaAlgo()
    {
        var (query, items) = SpokenSearch.Find(["poço a sul", "poço azul"], Trails);
        Assert.Equal("poço azul", query);
        Assert.Equal(["Cachoeira do Poço Azul"], items);
    }

    [Theory]
    [InlineData("caxoeira", "Cachoeira do Poço Azul")]
    [InlineData("pedra auta", "Trilha da Pedra Alta")]
    [InlineData("farol", "Praia do Farol")]
    public void LetraTrocadaNaoAtrapalha(string spoken, string found) => Assert.Equal(found, SpokenSearch.Find([spoken], Trails).Items[0]);

    [Fact]
    public void SemNadaParecidoAListaVemVazia() => Assert.Empty(SpokenSearch.Find(["submarino"], Trails).Items);

    // ---- Reserva ----

    [Theory]
    [InlineData("mesa para quatro sexta às oito da noite", 4, "2026-12-25", "20:00")]
    [InlineData("quero uma mesa pra dois amanhã às sete e meia", 2, "2026-12-25", "19:30")]
    [InlineData("somos seis pessoas, sábado, às 20h30", 6, "2026-12-26", "20:30")]
    [InlineData("três lugares hoje ao meio-dia", 3, "2026-12-24", "12:00")]
    [InlineData("dia 2 às 13 horas", null, "2027-01-02", "13:00")]
    [InlineData("quinta-feira", null, "2026-12-31", null)]
    [InlineData("depois de amanhã para vinte e cinco pessoas", 25, "2026-12-26", null)]
    [InlineData("às 20:15", null, null, "20:15")]
    [InlineData("mesa para quatro sexta às 8:00 da noite", 4, "2026-12-25", "20:00")] // como o Android escreve
    [InlineData("mesa para 4 sexta às 8 da noite", 4, "2026-12-25", "20:00")]
    [InlineData("bom dia", null, null, null)]
    public void ReservaSaiDaFrase(string spoken, int? people, string? day, string? time)
    {
        var booking = SpokenBooking.Read(spoken, Thursday);
        Assert.Equal(people, booking.People);
        Assert.Equal(day is null ? null : DateOnly.Parse(day), booking.Day);
        Assert.Equal(time is null ? null : TimeOnly.Parse(time), booking.Time);
    }

    [Fact]
    public void FraseNovaSoTrocaOQueElaMenciona()
    {
        var first = SpokenBooking.Read("mesa para quatro amanhã às oito", Thursday);
        Assert.Equal(first with { Time = new TimeOnly(21, 0) }, SpokenBooking.Read("às nove", Thursday).Over(first));
    }

    // ---- Ordens ----

    [Fact]
    public void UmVerboValeParaTudoOQueVemDepois() =>
        Assert.Equal([("Sala", true), ("Varanda", true), ("Ventilador", false)], SpokenCommands.Read("Acende a sala e a varanda e desliga o ventilador", Rooms));

    [Fact]
    public void TudoPegaACasaInteira() => Assert.Equal(Rooms.Select(room => (room, false)), SpokenCommands.Read("apaga tudo", Rooms));

    [Theory]
    [InlineData("abre o portao", "Portão", true)]
    [InlineData("feche o portão", "Portão", false)]
    public void PortaoAbreEFecha(string spoken, string name, bool on) => Assert.Equal([(name, on)], SpokenCommands.Read(spoken, Rooms));

    [Fact]
    public void SemVerboNaoHaOrdem() => Assert.Empty(SpokenCommands.Read("a sala está bonita", Rooms));

    // ---- Motivos ----

    [Theory]
    [InlineData("Failure in speech engine - NoMatch", EarTrouble.NotUnderstood)]
    [InlineData("Failure in speech engine - SpeechTimeout", EarTrouble.NothingHeard)]
    [InlineData("Failure in speech engine - NetworkTimeout", EarTrouble.NoNetwork)]
    [InlineData("Failure in speech engine - LanguageUnavailable", EarTrouble.LanguageMissing)]
    [InlineData("Failure in speech engine - RecognizerBusy", EarTrouble.Busy)]
    [InlineData("Online Speech Recognition Disabled in Privacy Settings", EarTrouble.OnlineSpeechOff)]
    [InlineData("alguma coisa nova", EarTrouble.Unknown)]
    public void ErroDoMotorViraUmMotivo(string message, EarTrouble expected) => Assert.Equal(expected, EarTroubles.From(new Exception(message)));

    [Fact]
    public void TodoMotivoTemFraseEQuemTemBotaoTemSaida()
    {
        foreach (var trouble in Enum.GetValues<EarTrouble>().Where(t => t != EarTrouble.None))
        {
            var advice = EarTroubles.Explain(trouble)!;
            Assert.NotEmpty(advice.Text);
            Assert.Equal(advice.Button is null, advice.Remedy == EarRemedy.None);
        }
    }

    // ---- Gravação ----

    private static byte[] Wav(short bits = 16, bool title = false, int declared = 8)
    {
        using var file = new MemoryStream();
        using var write = new BinaryWriter(file);
        write.Write("RIFF"u8); write.Write(0); write.Write("WAVEfmt "u8);
        write.Write(16); write.Write((short)1); write.Write((short)1); write.Write(16000); write.Write(32000); write.Write((short)2); write.Write(bits);
        if (title) { write.Write("LIST"u8); write.Write(3); write.Write("abc\0"u8); } // tamanho ímpar leva um byte de sobra
        write.Write("data"u8); write.Write(declared); write.Write(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
        return file.ToArray();
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 8)]
    [InlineData(false, 9000)] // gravação interrompida
    public void WavEntregaSoOSom(bool title, int declared)
    {
        var wav = WavFile.Read(Wav(title: title, declared: declared))!;
        Assert.Equal((16000, 1, 0.00025), (wav.Rate, wav.Channels, wav.Length.TotalSeconds));
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8], wav.Samples);
    }

    [Fact]
    public void OutroFormatoNaoPassa()
    {
        Assert.Null(WavFile.Read(Wav(bits: 24)));
        Assert.Null(WavFile.Read("isto não é um áudio"u8.ToArray()));
        Assert.Null(WavFile.Read([]));
    }

    // ---- Escuta ----

    private sealed class FakeEngine : ISpeechEngine
    {
        public event Action<string>? Partial;
        public event Action<IReadOnlyList<string>>? Final;
        public event Action<double>? Level;
        public event Action<EarTrouble>? Failed;
        public Exception? FailsToStart;
        public bool Stopped;
        public Task StartAsync(CancellationToken cancel) => FailsToStart is null ? Task.CompletedTask : Task.FromException(FailsToStart);
        public Task StopAsync() { Stopped = true; return Task.CompletedTask; }
        public void Say(string text) => Partial?.Invoke(text);
        public void Finish(params string[] guesses) => Final?.Invoke(guesses);
        public void Fail(EarTrouble trouble) => Failed?.Invoke(trouble);
        public void Loud(double level) => Level?.Invoke(level);
    }

    private readonly FakeTimeProvider _clock = new();
    private readonly List<FakeEngine> _engines = [];
    private readonly List<string> _heard = [];
    private bool _allowed = true;

    private VoiceEar NewEar()
    {
        var ear = new VoiceEar(() => { _engines.Add(new FakeEngine()); return _engines[^1]; }, () => Task.FromResult(_allowed), action => action(), _clock);
        ear.Heard += guesses => _heard.Add(string.Join('|', guesses));
        return ear;
    }

    [Fact]
    public async Task EscutaVaiDoToqueAFrasePronta()
    {
        var ear = NewEar();
        var states = new List<EarState>();
        ear.Changed += () => states.Add(ear.State);
        await ear.ToggleAsync();
        _engines[0].Say("pedra");
        _engines[0].Say("pedra alta");
        _engines[0].Finish("pedra alta", "pedra auta", "pedra alta");
        Assert.Equal([EarState.Starting, EarState.Listening, EarState.Hearing, EarState.Idle], states);
        Assert.Equal(["pedra alta|pedra auta"], _heard);
        Assert.True(_engines[0].Stopped);
    }

    [Fact]
    public async Task SemPermissaoNaoLigaOMicrofone()
    {
        _allowed = false;
        var ear = NewEar();
        await ear.StartAsync();
        Assert.Equal((EarState.Idle, EarTrouble.MicrophoneDenied), (ear.State, ear.Trouble));
        Assert.Empty(_engines);
    }

    [Fact]
    public async Task NinguemFalouAvisaDepoisDoPrazo()
    {
        var ear = NewEar();
        await ear.StartAsync();
        _clock.Advance(VoiceEar.PatienceForVoice);
        Assert.Equal((EarState.Idle, EarTrouble.NothingHeard), (ear.State, ear.Trouble));
    }

    [Fact]
    public async Task SeAFraseProntaNaoVemFicaComOQueOuviu()
    {
        var ear = NewEar();
        await ear.StartAsync();
        _engines[0].Say("mirante da");
        await ear.StopAsync();
        Assert.Equal(EarState.Finishing, ear.State);
        _clock.Advance(VoiceEar.PatienceForResult);
        Assert.Equal((EarState.Idle, EarTrouble.None), (ear.State, ear.Trouble));
        Assert.Equal(["mirante da"], _heard);
    }

    [Fact]
    public async Task ErroComTextoJaOuvidoNaoPerdeAFrase()
    {
        var ear = NewEar();
        await ear.StartAsync();
        _engines[0].Say("praia");
        _engines[0].Fail(EarTrouble.NoNetwork);
        Assert.Equal(EarTrouble.None, ear.Trouble);
        Assert.Equal(["praia"], _heard);
    }

    [Fact]
    public async Task CancelarDescartaEIgnoraOQueChegaDepois()
    {
        var ear = NewEar();
        await ear.StartAsync();
        _engines[0].Say("não era isso");
        ear.Cancel();
        _engines[0].Finish("não era isso");
        Assert.Empty(_heard);
        Assert.Equal((EarState.Idle, ""), (ear.State, ear.Phrase));
    }

    [Fact]
    public async Task FalhaAoLigarViraMotivo()
    {
        var ear = new VoiceEar(() => new FakeEngine { FailsToStart = new NotSupportedException("Culture") }, () => Task.FromResult(true), action => action(), _clock);
        await ear.StartAsync();
        Assert.Equal((EarState.Idle, EarTrouble.LanguageMissing), (ear.State, ear.Trouble));
    }

    [Fact]
    public async Task DitadoOuveAProximaFraseAtePararem()
    {
        var ear = NewEar();
        ear.KeepsListening = true;
        await ear.StartAsync();
        _engines[0].Finish("primeira");
        Assert.Equal((EarState.Listening, 2), (ear.State, _engines.Count));
        _engines[0].Finish("eco da primeira"); // aviso atrasado do motor antigo
        _engines[1].Say("segunda");
        await ear.StopAsync();
        _engines[1].Finish("segunda");
        Assert.Equal(["primeira", "segunda"], _heard);
        Assert.Equal((EarState.Idle, 2), (ear.State, _engines.Count));
    }

    [Fact]
    public async Task FraseDeExemploNoDitadoNaoLigaOMicrofoneDepois()
    {
        var ear = NewEar();
        ear.KeepsListening = true;
        var sample = new FakeEngine();
        await ear.StartAsync(sample);
        sample.Finish("oi vírgula");
        Assert.Equal((EarState.Idle, 0), (ear.State, _engines.Count));
        Assert.Equal(["oi vírgula"], _heard);
    }

    [Fact]
    public async Task SilencioDepoisDaUltimaFraseDoDitadoNaoEErro()
    {
        var ear = NewEar();
        ear.KeepsListening = true;
        await ear.StartAsync();
        _engines[0].Finish("primeira");
        _engines[1].Fail(EarTrouble.NothingHeard);
        Assert.Equal((EarState.Idle, EarTrouble.None), (ear.State, ear.Trouble));
    }

    [Fact]
    public async Task SoltarSemFalarDizQueNaoOuviu()
    {
        var ear = NewEar();
        await ear.StartAsync();
        await ear.StopAsync();
        _engines[0].Fail(EarTrouble.NotUnderstood);
        Assert.Equal(EarTrouble.NothingHeard, ear.Trouble);
    }

    [Fact]
    public async Task OuvirNumLugarEncerraOOutro()
    {
        var (first, second) = (NewEar(), NewEar());
        await first.StartAsync();
        await second.StartAsync();
        Assert.Equal((EarState.Idle, EarState.Listening), (first.State, second.State));
        second.Cancel();
    }

    [Fact]
    public async Task VolumeSoPassaEnquantoOuve()
    {
        var ear = NewEar();
        var levels = new List<double>();
        ear.Level += levels.Add;
        await ear.StartAsync();
        _engines[0].Loud(3);
        await ear.StopAsync();
        _engines[0].Loud(0.5);
        Assert.Equal([1.0], levels);
        ear.Cancel();
    }

    [Fact]
    public async Task FraseDeExemploPassaPeloMesmoCaminhoSemPedirMicrofone()
    {
        _allowed = false;
        var ear = NewEar();
        var partials = new List<string>();
        ear.Hearing += partials.Add;
        await ear.StartAsync(new SampleEngine("pedra alta", _clock, "pedra auta"));
        for (var i = 0; i < 40 && ear.IsOn; i++) { _clock.Advance(TimeSpan.FromMilliseconds(100)); await Task.Yield(); }
        Assert.Equal(["pedra", "pedra alta"], partials);
        Assert.Equal(["pedra alta|pedra auta"], _heard);
    }
}
