using ZXing;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.scangate
/// <summary>
/// Decide quando uma leitura vale. A câmera vê o mesmo código muitas vezes por segundo: ele conta uma vez, e
/// só conta de novo depois de sair da imagem. Tipos sem dígito de conferência precisam de duas leituras iguais.
/// </summary>
public sealed class ScanGate(TimeSpan? absence = null)
{
    private static readonly BarcodeFormat[] Weak = [BarcodeFormat.ITF, BarcodeFormat.CODE_39, BarcodeFormat.CODABAR];

    /// <summary>Quadros seguidos sem o código para dizer que ele saiu: num aparelho lento, só o tempo enganaria.</summary>
    public const int MissedFrames = CodeReader.Attempts * 2;

    private readonly TimeSpan _absence = absence ?? TimeSpan.FromMilliseconds(1500);
    private readonly Dictionary<string, (int Times, TimeSpan Seen, long Frame, bool Passed)> _codes = [];

    /// <summary>
    /// Verdadeiro só na leitura que deve ser aceita. <paramref name="now"/> é um relógio que só anda para a
    /// frente, e <paramref name="frame"/>, a conta dos quadros já olhados, com ou sem código.
    /// </summary>
    public bool Pass(string text, BarcodeFormat format, TimeSpan now, long frame)
    {
        var known = _codes.TryGetValue(text, out var last) && (now - last.Seen < _absence || frame - last.Frame < MissedFrames) ? last : default;
        var times = known.Times + 1;
        var passes = !known.Passed && times >= (Weak.Contains(format) ? 2 : 1);
        _codes[text] = (times, now, frame, known.Passed || passes);
        return passes;
    }
}
// /snippet:control.scangate
