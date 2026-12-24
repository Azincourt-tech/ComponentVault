using ComponentVault.Lib.Showcase.Touches;

namespace ComponentVault.Tests.Services;

/// <summary>Toque: o nome de cada gesto, o ritmo de segurar e as contas da inclinação, tudo sem tela.</summary>
public class TouchTests
{
    private readonly TouchReader _reader = new();

    private TouchReading Tap(long at, double x = 50, double y = 50)
    {
        _reader.Down(x, y, at);
        return _reader.Up(x, y, at + 60);
    }

    [Fact]
    public void ToqueCurtoEParadoEToque() => Assert.Equal(new TouchReading(TouchKind.Tap, Milliseconds: 60), Tap(0));

    [Theory]
    [InlineData(200, 50, TouchKind.DoubleTap)]
    [InlineData(361, 50, TouchKind.Tap)] // 301 ms depois de soltar o primeiro
    [InlineData(200, 95, TouchKind.Tap)] // longe do primeiro
    public void SegundoToquePrecisaSerRapidoEPerto(long at, double x, TouchKind expected)
    {
        Tap(0);
        Assert.Equal(expected, Tap(at, x).Kind);
    }

    [Fact]
    public void TerceiroToqueRapidoComecaDeNovo()
    {
        Tap(0);
        Assert.Equal(TouchKind.DoubleTap, Tap(150).Kind);
        Assert.Equal(TouchKind.Tap, Tap(300).Kind);
    }

    [Fact]
    public void ToqueLongoAvisaUmaVezEValeAoSoltar()
    {
        _reader.Down(10, 10, 0);
        Assert.False(_reader.Tick(499));
        Assert.True(_reader.Tick(500));
        Assert.False(_reader.Tick(900));
        Assert.Equal(new TouchReading(TouchKind.LongPress, Milliseconds: 1000), _reader.Up(10, 10, 1000));
    }

    [Fact]
    public void ToqueLongoValeMesmoSemNinguemPerguntarNoMeio()
    {
        _reader.Down(10, 10, 0);
        Assert.Equal(TouchKind.LongPress, _reader.Up(12, 12, 700).Kind);
    }

    [Fact]
    public void DedoQueTremeDentroDaFolgaAindaEToque()
    {
        _reader.Down(50, 50, 0);
        _reader.Move(56, 55, 30);
        Assert.Equal(TouchKind.Tap, _reader.Up(50, 50, 60).Kind);
    }

    [Fact]
    public void QuemAndouNaoViraToqueLongo()
    {
        _reader.Down(50, 50, 0);
        _reader.Move(80, 50, 100);
        Assert.False(_reader.Tick(800));
        Assert.Equal(TouchKind.Drag, _reader.Current);
    }

    [Theory]
    [InlineData(-120, 10, TouchDirection.Left)]
    [InlineData(120, -10, TouchDirection.Right)]
    [InlineData(10, -120, TouchDirection.Up)]
    [InlineData(-10, 120, TouchDirection.Down)]
    public void SoltarAndandoDepressaEDeslizar(double dx, double dy, TouchDirection direction)
    {
        _reader.Down(200, 200, 0);
        for (var i = 1; i <= 4; i++) _reader.Move(200 + dx * i / 5, 200 + dy * i / 5, i * 30);
        var reading = _reader.Up(200 + dx, 200 + dy, 150);
        Assert.Equal((TouchKind.Swipe, direction), (reading.Kind, reading.Direction));
        Assert.Equal(120.4, reading.Distance, 1);
    }

    [Fact]
    public void PararAntesDeSoltarEArrastar()
    {
        _reader.Down(0, 0, 0);
        _reader.Move(150, 0, 100);
        _reader.Move(150, 0, 400);
        Assert.Equal(TouchKind.Drag, _reader.Up(150, 0, 450).Kind);
    }

    [Fact]
    public void ArrastarDevagarESoltarNumTrancoEDeslizar()
    {
        _reader.Down(0, 0, 0);
        for (var i = 1; i <= 10; i++) _reader.Move(i * 5, 0, i * 100);
        _reader.Move(80, 0, 1040);
        Assert.Equal(TouchKind.Swipe, _reader.Up(120, 0, 1080).Kind);
    }

    [Fact]
    public void SegundoDedoViraPinca()
    {
        _reader.Down(0, 0, 0);
        _reader.SecondFinger();
        _reader.Move(60, 0, 50);
        Assert.False(_reader.Tick(900));
        Assert.Equal(TouchKind.Pinch, _reader.Up(90, 0, 950).Kind);
    }

    [Fact]
    public void GestoTomadoPelaRolagemNaoContaComoToque()
    {
        Tap(0);
        _reader.Down(50, 50, 150);
        _reader.Cancel();
        Assert.Equal(TouchKind.None, _reader.Current);
        Assert.Equal(default, _reader.Up(50, 50, 200));
        Assert.Equal(TouchKind.Tap, Tap(250).Kind); // o toque de antes não conta mais
    }

    [Fact]
    public void SemEncostarNaoHaGesto()
    {
        _reader.Move(10, 10, 5);
        _reader.SecondFinger();
        Assert.False(_reader.Tick(5000));
        Assert.Equal(TouchKind.None, _reader.Current);
    }

    [Theory]
    [InlineData(50, 25, 0, 0)] // no meio, reto
    [InlineData(0, 0, 10, -10)] // canto de cima à esquerda
    [InlineData(100, 50, -10, 10)]
    [InlineData(500, 25, 0, 10)] // fora: vale a borda
    public void CartaoInclinaParaOCantoTocado(double x, double y, double rotationX, double rotationY) =>
        Assert.Equal((rotationX, rotationY), TouchMath.Tilt(x, y, 100, 50, 10));

    [Fact]
    public void CartaoSemTamanhoFicaReto() => Assert.Equal((0, 0), TouchMath.Tilt(5, 5, 0, 0, 10));

    [Theory]
    [InlineData(0, 0, 50)] // do canto, a diagonal inteira
    [InlineData(15, 20, 25)] // do meio, metade
    public void OndaCobreOCantoMaisLonge(double x, double y, double radius) => Assert.Equal(radius, TouchMath.Reach(x, y, 30, 40), 6);

    [Fact]
    public void SegurarEsperaEDepoisAcelera()
    {
        var waits = Enumerable.Range(0, 40).Select(HoldPace.Wait).ToArray();
        Assert.Equal(HoldPace.FirstWait, waits[0]);
        Assert.Equal(180, waits[1]);
        for (var i = 1; i < waits.Length; i++) Assert.True(waits[i] <= waits[i - 1]);
        Assert.Equal(45, waits[^1]);
    }

    [Theory]
    [InlineData(5, 0, 1)]
    [InlineData(25, 3, 1)] // espera o número redondo
    [InlineData(25, 15, 5)]
    [InlineData(45, 13, 1)]
    [InlineData(45, 15, 5)] // chega em 20 e daí anda de 10 em 10
    [InlineData(45, 20, 10)]
    public void PassoCresceSoEmNumeroRedondo(int repeat, int value, int step) => Assert.Equal(step, HoldPace.Step(repeat, value));
}
