using ZXing;

namespace ComponentVault.Lib.Showcase.CodeScanners;

/// <summary>Códigos inventados para experimentar o leitor: nenhuma conta, empresa ou pessoa é de verdade.</summary>
public static class CodeSamples
{
    public static string Link => "https://example.com/trilhas?origem=qr";

    public static string Wifi => CodeWriter.Wifi("Abrigo da Serra", "fogueira-2026");

    public static string Contact => CodeWriter.Contact("Nina Andrade", "+55 31 90000-0000", "nina@example.com", "Serra Azul Trilhas");

    public static string Pix => CodeWriter.Pix("doacao@example.com", "Serra Azul Trilhas", "Belo Horizonte", 25m, "Manutenção da trilha");

    /// <summary>Um boleto do banco 999, que não existe, com vencimento em dez dias.</summary>
    public static string Boleto
    {
        get
        {
            var factor = DateOnly.FromDateTime(DateTime.Today).AddDays(10).DayNumber - new DateOnly(2025, 2, 22).DayNumber + 1000;
            var bars = $"99990{factor:0000}00000149901234567890123456789012345";
            return bars[..4] + CodeDigits.BoletoDigit(bars) + bars[5..];
        }
    }

    // Começam com 2: a faixa que o padrão reserva para uso interno das lojas.
    public static IReadOnlyList<(string Code, string Name)> Products { get; } =
        [.. new[] { ("200000000101", "Cantil de alumínio 750 ml"), ("200000000202", "Lanterna de cabeça"), ("200000000303", "Barra de castanhas 40 g") }.Select(p => (p.Item1 + CodeDigits.Ean(p.Item1), p.Item2))];

    public static IReadOnlyList<(string Code, string Name)> Tickets { get; } =
        [("SERRA-0118", "Nina Andrade · Setor A"), ("SERRA-0119", "Caio Moura · Setor B")];

    /// <summary>Tudo numa folha só, para abrir noutra tela ou imprimir e apontar a câmera.</summary>
    public static IReadOnlyList<(string Name, string Text, BarcodeFormat Format)> Sheet =>
    [
        ("Link", Link, BarcodeFormat.QR_CODE), ("Wi-Fi", Wifi, BarcodeFormat.QR_CODE),
        ("Contato", Contact, BarcodeFormat.QR_CODE), ("Pix de exemplo", Pix, BarcodeFormat.QR_CODE),
        (Products[0].Name, Products[0].Code, BarcodeFormat.EAN_13), (Products[1].Name, Products[1].Code, BarcodeFormat.EAN_13),
        (Tickets[0].Name, Tickets[0].Code, BarcodeFormat.QR_CODE), ("Bilhete falso", "SERRA-9999", BarcodeFormat.QR_CODE),
        ("Boleto de exemplo", Boleto, BarcodeFormat.ITF), ("Lote (Data Matrix)", "LOTE-42", BarcodeFormat.DATA_MATRIX),
    ];
}
