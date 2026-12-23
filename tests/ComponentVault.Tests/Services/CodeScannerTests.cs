using ComponentVault.Lib.Showcase.Cameras;
using ComponentVault.Lib.Showcase.CodeScanners;
using ZXing;

namespace ComponentVault.Tests.Services;

/// <summary>Leitura, geração e interpretação de códigos: tudo em C# puro, sem câmera.</summary>
public class CodeScannerTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    // Banco fictício 999, R$ 149,90, vencimento em 10/01/2027.
    private static string Boleto(int cents = 14990, int? factor = null)
    {
        factor ??= new DateOnly(2027, 1, 10).DayNumber - new DateOnly(2025, 2, 22).DayNumber + 1000;
        var bars = $"9999{0}{factor:0000}{cents:0000000000}1234567890123456789012345";
        return bars[..4] + CodeDigits.BoletoDigit(bars) + bars[5..];
    }

    private static string Invoice()
    {
        var body = "3126121122233300018155001000012345112345678"; // MG, 12/2026, NF-e nº 12.345
        return body + CodeDigits.InvoiceDigit(body);
    }

    private static CodeContent Read(string text) => CodeContent.Read(text, Today);

    private static string Field(CodeContent content, string name) => content.Fields.Single(f => f.Name == name).Value;

    /// <summary>Desenha o código numa imagem maior, com margem branca, como se tivesse sido fotografado de frente.</summary>
    private static LumaFrame Photo(string text, BarcodeFormat format, int width = 640, int height = 480, int left = 0, int top = 0, LumaFrame? over = null)
    {
        var matrix = CodeWriter.Encode(text, format);
        var cell = CodeWriter.IsSquare(format) ? 4 : 2;
        var tall = matrix.Rows == 1 ? 90 : matrix.Rows * cell;
        var pixels = over?.Pixels ?? [.. Enumerable.Repeat((byte)235, width * height)];
        (left, top) = left > 0 ? (left, top) : ((width - matrix.Columns * cell) / 2, (height - tall) / 2);
        for (var y = 0; y < tall; y++)
            for (var x = 0; x < matrix.Columns * cell; x++)
                if (matrix.Dark[x / cell, matrix.Rows == 1 ? 0 : y / cell]) pixels[(top + y) * width + left + x] = 20;
        return new(pixels, width, height);
    }

    [Theory]
    [InlineData("https://example.com/trilha", BarcodeFormat.QR_CODE)]
    [InlineData("Olá, trilha às 7h", BarcodeFormat.QR_CODE)]
    [InlineData("LOTE-42", BarcodeFormat.DATA_MATRIX)]
    [InlineData("Bilhete 118", BarcodeFormat.AZTEC)]
    [InlineData("Documento 2026", BarcodeFormat.PDF_417)]
    [InlineData("7891234567895", BarcodeFormat.EAN_13)]
    [InlineData("PED-00981", BarcodeFormat.CODE_128)]
    [InlineData("SALA 12", BarcodeFormat.CODE_39)]
    public void Le_o_codigo_que_gerou_em_pe_e_de_lado(string text, BarcodeFormat format)
    {
        var photo = Photo(text, format);
        var reader = new CodeReader();

        var upright = Assert.Single(reader.Read(photo));
        Assert.Equal((text, format), (upright.Text, upright.Format));
        Assert.InRange(upright.Box.X + upright.Box.Width / 2, 0.42, 0.58);
        Assert.InRange(upright.Box.Y + upright.Box.Height / 2, 0.38, 0.62);

        Assert.Equal(text, Assert.Single(reader.Read(photo.Rotate(90))).Text);
    }

    [Fact]
    public void Acha_varios_codigos_na_mesma_imagem()
    {
        var photo = Photo("https://example.com/a", BarcodeFormat.QR_CODE, 900, 700, 80, 80);
        photo = Photo("https://example.com/b", BarcodeFormat.QR_CODE, 900, 700, 600, 420, photo);

        var codes = new CodeReader([BarcodeFormat.QR_CODE]).Read(photo, all: true);

        Assert.Equal(["https://example.com/a", "https://example.com/b"], codes.Select(c => c.Text).Order());
        Assert.True(codes.Single(c => c.Text.EndsWith('a')).Box.X < 0.2);
    }

    [Fact]
    public void Acha_tipos_diferentes_na_mesma_imagem_ao_vivo_e_na_foto()
    {
        var photo = Photo("https://example.com", BarcodeFormat.QR_CODE, 700, 560, 40, 40);
        photo = Photo("SERRA-0119", BarcodeFormat.QR_CODE, 700, 560, 420, 50, photo);
        photo = Photo("LOTE-42", BarcodeFormat.DATA_MATRIX, 700, 560, 60, 360, photo);
        photo = Photo("7891234567895", BarcodeFormat.EAN_13, 700, 560, 380, 380, photo);
        string[] expected = ["7891234567895", "LOTE-42", "SERRA-0119", "https://example.com"];

        Assert.Equal(expected, new CodeReader().Read(photo, all: true).Select(c => c.Text).Order(StringComparer.Ordinal));
        var live = new CodeReader();
        Assert.Equal(expected, Enumerable.Range(0, CodeReader.Attempts).SelectMany(_ => live.ReadLive(photo, all: true)).Select(c => c.Text).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_caixa_das_barras_tem_a_altura_delas()
    {
        var code = Assert.Single(new CodeReader().Read(Photo("7891234567895", BarcodeFormat.EAN_13, 640, 480, 200, 100)));
        Assert.InRange(code.Box.Y * 480, 96, 104);
        Assert.InRange((code.Box.Y + code.Box.Height) * 480, 186, 194); // 90 pontos de altura
    }

    // Fotografa de lado: o canto de baixo, à direita, fica mais perto do centro.
    private static LumaFrame Tilt(LumaFrame photo, float inset)
    {
        float w = photo.Width, h = photo.Height;
        var back = ZXing.Common.PerspectiveTransform.quadrilateralToQuadrilateral(0, 0, w, 0, w - inset, h - inset, 0, h, 0, 0, w, 0, w, h, 0, h);
        var pixels = new byte[photo.Pixels.Length];
        for (var y = 0; y < photo.Height; y++)
        {
            for (var x = 0; x < photo.Width; x++)
            {
                float[] point = [x, y];
                back.transformPoints(point);
                int fromX = (int)point[0], fromY = (int)point[1];
                pixels[y * photo.Width + x] = fromX >= 0 && fromY >= 0 && fromX < photo.Width && fromY < photo.Height ? photo.Pixels[fromY * photo.Width + fromX] : (byte)235;
            }
        }
        return photo with { Pixels = pixels };
    }

    [Theory]
    [InlineData(0)]
    [InlineData(60)]
    [InlineData(110)]
    public void QR_pequeno_visto_de_lado_tambem_e_lido(float inset)
    {
        var photo = Tilt(Photo("SERRA-0118", BarcodeFormat.QR_CODE, 200, 200), inset * 200 / 480);
        Assert.Equal("SERRA-0118", Assert.Single(new CodeReader().Read(photo)).Text);
    }

    [Theory]
    [InlineData("SERRA-0118", BarcodeFormat.QR_CODE, 0, false)]
    [InlineData("7891234567895", BarcodeFormat.EAN_13, 0, false)]
    [InlineData("7891234567895", BarcodeFormat.EAN_13, 90, false)]
    [InlineData("LOTE-42", BarcodeFormat.DATA_MATRIX, 0, false)]
    [InlineData("https://example.com", BarcodeFormat.QR_CODE, 0, true)]
    public void Ao_vivo_le_em_uma_volta_das_tentativas(string text, BarcodeFormat format, int turn, bool inverted)
    {
        var frame = Photo(text, format).Rotate(turn);
        if (inverted) frame = frame.Invert();
        var reader = new CodeReader();
        Assert.Contains(text, Enumerable.Range(0, CodeReader.Attempts).SelectMany(_ => reader.ReadLive(frame)).Select(c => c.Text));
        Assert.Equal(text, Assert.Single(reader.ReadLive(frame)).Text); // a que acertou continua valendo
    }

    [Fact]
    public void Imagem_sem_codigo_nao_inventa_nada()
    {
        var noise = new byte[320 * 240];
        new Random(7).NextBytes(noise);
        var reader = new CodeReader();
        Assert.Empty(reader.Read(new LumaFrame(noise, 320, 240)));
        for (var i = 0; i < CodeReader.Attempts; i++) Assert.Empty(reader.ReadLive(new LumaFrame(noise, 320, 240)));
    }

    [Fact]
    public void Virar_quatro_vezes_volta_ao_comeco_e_cortar_pega_o_pedaco_certo()
    {
        var frame = new LumaFrame([1, 2, 3, 4, 5, 6], 3, 2);
        Assert.Equal([4, 1, 5, 2, 6, 3], frame.Rotate(90).Pixels);
        Assert.Equal([6, 5, 4, 3, 2, 1], frame.Rotate(180).Pixels);
        Assert.Equal(frame.Pixels, frame.Rotate(90).Rotate(270).Pixels);
        Assert.Equal([5, 6], frame.Crop(new PhotoBox(0.34, 0.5, 0.67, 0.5)).Pixels);
    }

    [Fact]
    public void Wifi_com_sinais_na_senha_vai_e_volta()
    {
        var wifi = Read(CodeWriter.Wifi("Café; da Serra", "a:b;c\\d", hidden: true));
        Assert.Equal(CodeKind.Wifi, wifi.Kind);
        Assert.Equal("Café; da Serra", wifi.Title);
        Assert.Equal("a:b;c\\d", wifi.Copy);
        Assert.Equal("Rede oculta", Field(wifi, "Visibilidade"));
        Assert.Null(wifi.Warning);
        Assert.NotNull(Read(CodeWriter.Wifi("Praça", "")).Warning);
    }

    [Fact]
    public void Contato_e_evento_vao_e_voltam()
    {
        var contact = Read(CodeWriter.Contact("Nina Andrade", "+55 31 90000-0000", "nina@example.com", "Serra Azul, Trilhas"));
        Assert.Equal((CodeKind.Contact, "Nina Andrade"), (contact.Kind, contact.Title));
        Assert.Equal("Serra Azul, Trilhas", Field(contact, "Empresa"));
        Assert.Equal("Silva Ana", string.Join(' ', Read("MECARD:N:Silva,Ana;TEL:123;;").Title.Split(' ').Reverse()));

        var trip = Read(CodeWriter.Event("Travessia", new DateTime(2027, 1, 16, 7, 0, 0), new DateTime(2027, 1, 16, 12, 30, 0), "Portaria norte"));
        Assert.Equal((CodeKind.Event, "Travessia"), (trip.Kind, trip.Title));
        Assert.Equal("16 de janeiro de 2027, 07:00", Field(trip, "Começa"));
    }

    [Fact]
    public void Pix_vai_e_volta_e_percebe_alteracao()
    {
        var text = CodeWriter.Pix("doacao@example.com", "Associação Trilhas da Serra Azul", "São João del-Rei", 25.5m, "Doação");
        var pix = Read(text);
        Assert.Equal(CodeKind.Pix, pix.Kind);
        Assert.Equal("Associacao Trilhas da Ser", pix.Title);
        Assert.Equal("R$ 25,50", Field(pix, "Valor").Replace('\u00A0', ' '));
        Assert.Equal("doacao@example.com", Field(pix, "Chave"));
        Assert.DoesNotContain("não bate", pix.Warning);
        Assert.Contains("não bate", Read(text.Replace("25.50", "95.50")).Warning);
        Assert.Equal("Quem paga escolhe", Field(Read(CodeWriter.Pix("doacao@example.com", "Nina", "BH")), "Valor"));
    }

    [Fact]
    public void Crc_do_pix_segue_o_valor_de_referencia() => Assert.Equal("29B1", CodeDigits.Crc16("123456789"));

    [Fact]
    public void Boleto_mostra_valor_vencimento_e_linha_digitavel()
    {
        var bars = Boleto();
        var boleto = Read(bars);
        Assert.Equal(CodeKind.Boleto, boleto.Kind);
        Assert.Equal("R$ 149,90", boleto.Title.Replace('\u00A0', ' '));
        Assert.Equal("10 de janeiro de 2027", Field(boleto, "Vencimento"));
        Assert.Null(boleto.Warning);

        // Da linha digitável, com a pontuação, chega-se ao mesmo boleto.
        Assert.Equal(bars, CodeDigits.FromTyped(CodeDigits.Only(boleto.Copy!)!));
        Assert.Equal(boleto.Title, Read(boleto.Copy!).Title);
        Assert.Equal(CodeKind.Text, Read(string.Concat(bars[..20], (char)(bars[20] == '9' ? '0' : bars[20] + 1), bars[21..])).Kind);
    }

    [Theory]
    [InlineData(1000, "2025-02-22")] // o primeiro dia da nova contagem
    [InlineData(9999, "2025-02-21")] // o último da antiga
    [InlineData(1672, "2026-12-26")]
    [InlineData(0, null)]
    public void Vencimento_respeita_a_virada_da_contagem(int factor, string? expected) =>
        Assert.Equal(expected is null ? null : DateOnly.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), CodeDigits.DueDate(factor, Today));

    [Theory]
    [InlineData('6')] // módulo 10
    [InlineData('8')] // módulo 11
    public void Conta_de_consumo_vai_da_barra_a_linha_e_volta(char rule)
    {
        var rest = "00000008712" + "00441234567890123456789012345"; // R$ 87,12
        var bars = $"83{rule}{CodeDigits.BillDigit(rule, $"83{rule}{rest}")}{rest}";
        var bill = Read(bars);
        Assert.Equal((CodeKind.Bill, "R$ 87,12"), (bill.Kind, bill.Title.Replace('\u00A0', ' ')));
        Assert.Equal(bars, CodeDigits.FromTyped(CodeDigits.Only(bill.Copy!)!));
    }

    [Fact]
    public void Chave_da_nota_fiscal_nao_se_confunde_com_boleto()
    {
        var invoice = Read(Invoice());
        Assert.Equal((CodeKind.Invoice, "Nota nº 12.345"), (invoice.Kind, invoice.Title));
        Assert.Equal("12/2026, MG", Field(invoice, "Emitida em"));
        Assert.Equal("11.222.333/0001-81", Field(invoice, "CNPJ"));
    }

    [Theory]
    [InlineData("7891234567895", CodeKind.Product, "Brasil")]
    [InlineData("4006381333931", CodeKind.Product, "Outro país")]
    [InlineData("96385074", CodeKind.Product, null)]
    [InlineData("7891234567890", CodeKind.Text, null)] // dígito errado
    public void Produto_confere_o_digito(string digits, CodeKind kind, string? origin)
    {
        var product = Read(digits);
        Assert.Equal(kind, product.Kind);
        if (origin is not null) Assert.Equal(origin, Field(product, "Registro"));
    }

    [Theory]
    [InlineData("https://example.com/guia", "example.com", null)]
    [InlineData("http://example.com", "example.com", "sem conexão segura")]
    [InlineData("https://banco.com.br@golpe.example/entrar", "golpe.example", "esconde o site")]
    [InlineData("https://192.168.0.10/x", "192.168.0.10", "só um número")]
    [InlineData("https://bit.ly/abc", "bit.ly", "encurtado")]
    [InlineData("https://xn--exmple-cua.com", "xn--exmple-cua.com", "imitam outras")]
    public void Link_mostra_o_site_e_avisa_do_que_e_estranho(string text, string site, string? warning)
    {
        var link = Read(text);
        Assert.Equal((CodeKind.Link, site), (link.Kind, link.Title));
        if (warning is null) Assert.Null(link.Warning);
        else Assert.Contains(warning, link.Warning);
    }

    [Theory]
    [InlineData("tel:+5531900000000", CodeKind.Phone, "+5531900000000")]
    [InlineData("mailto:oi@example.com?subject=Trilha%20de%20s%C3%A1bado", CodeKind.Email, "oi@example.com")]
    [InlineData("SMSTO:31900000000:Quero ir", CodeKind.Sms, "31900000000")]
    [InlineData("geo:-20.0934,-43.4889", CodeKind.Location, "-20,0934; -43,4889")]
    [InlineData("geo:999,0", CodeKind.Text, "geo:999,0")]
    [InlineData("Mesa 7", CodeKind.Text, "Mesa 7")]
    [InlineData("000201 texto qualquer", CodeKind.Text, "000201 texto qualquer")]
    public void Reconhece_os_outros_tipos(string text, CodeKind kind, string title)
    {
        var content = Read(text);
        Assert.Equal((kind, title), (content.Kind, content.Title));
    }

    [Fact]
    public void O_mesmo_codigo_conta_uma_vez_ate_sair_da_imagem()
    {
        var gate = new ScanGate(TimeSpan.FromSeconds(1));
        bool Pass(double second) => gate.Pass("789", BarcodeFormat.EAN_13, TimeSpan.FromSeconds(second), (long)(second * 30));
        Assert.Equal([true, false, false, false, true], new[] { 0, 0.4, 0.9, 1.8, 3.0 }.Select(Pass));
        Assert.True(gate.Pass("790", BarcodeFormat.EAN_13, TimeSpan.FromSeconds(3.1), 93)); // outro código não espera
    }

    [Fact]
    public void Num_aparelho_lento_o_codigo_parado_nao_conta_de_novo()
    {
        var gate = new ScanGate(TimeSpan.FromSeconds(1));
        Assert.True(gate.Pass("789", BarcodeFormat.EAN_13, TimeSpan.Zero, 1));
        Assert.False(gate.Pass("789", BarcodeFormat.EAN_13, TimeSpan.FromSeconds(3), 4)); // 3 s, mas só 3 quadros
        Assert.True(gate.Pass("789", BarcodeFormat.EAN_13, TimeSpan.FromSeconds(6), 4 + ScanGate.MissedFrames));
    }

    [Fact]
    public void Tipo_sem_conferencia_precisa_de_duas_leituras_iguais()
    {
        var gate = new ScanGate();
        Assert.False(gate.Pass("12345678", BarcodeFormat.ITF, TimeSpan.Zero, 1));
        Assert.True(gate.Pass("12345678", BarcodeFormat.ITF, TimeSpan.FromMilliseconds(100), 2));
        Assert.False(gate.Pass("12345678", BarcodeFormat.ITF, TimeSpan.FromMilliseconds(200), 3));
    }

    [Fact]
    public void Todos_os_codigos_da_folha_de_teste_sao_lidos_e_entendidos()
    {
        CodeKind[] expected = [CodeKind.Link, CodeKind.Wifi, CodeKind.Contact, CodeKind.Pix, CodeKind.Product, CodeKind.Product, CodeKind.Text, CodeKind.Text, CodeKind.Boleto, CodeKind.Text];
        var reader = new CodeReader();
        var read = CodeSamples.Sheet.Select(s => (s.Text, Found: Assert.Single(reader.Read(Photo(s.Text, s.Format, 1000, 500))).Text)).ToArray();
        Assert.All(read, r => Assert.Equal(r.Text, r.Found));
        Assert.Equal(expected, read.Select(r => CodeContent.Read(r.Found, DateOnly.FromDateTime(DateTime.Today)).Kind));
    }

    [Fact]
    public void Texto_que_nao_cabe_avisa_em_vez_de_cair()
    {
        Assert.Throws<ArgumentException>(() => CodeWriter.Encode("abc", BarcodeFormat.EAN_13));
        Assert.Throws<ArgumentException>(() => CodeWriter.Encode(new string('x', 8000)));
        Assert.Throws<ArgumentException>(() => CodeWriter.Encode(""));
    }
}
