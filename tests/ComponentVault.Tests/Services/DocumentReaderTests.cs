using ComponentVault.Lib.Showcase.Documents;

namespace ComponentVault.Tests.Services;

public class DocumentReaderTests
{
    private static string Raw(string file)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "global.json"))) folder = folder.Parent;
        return Path.Combine(folder!.FullName, "src", "ComponentVault.App", "Resources", "Raw", file);
    }

    [Theory]
    [InlineData("**forte**", "forte", DocStyle.Bold)]
    [InlineData("*leve*", "leve", DocStyle.Italic)]
    [InlineData("_leve_", "leve", DocStyle.Italic)]
    [InlineData("***os dois***", "os dois", DocStyle.Bold | DocStyle.Italic)]
    [InlineData("~~fora~~", "fora", DocStyle.Strike)]
    [InlineData("`a * b`", "a * b", DocStyle.Code)]
    public void Estilo_no_meio_do_texto(string markdown, string text, DocStyle style)
    {
        var run = Assert.Single(MarkdownReader.Inline(markdown));
        Assert.Equal(new DocRun(text, style), run);
    }

    [Theory]
    [InlineData("2 * 3 * 4")]
    [InlineData("nome_de_arquivo_longo")]
    [InlineData("custa ~10 e ~20")]
    [InlineData("sobra ** aqui")]
    [InlineData("a [b] c")]
    public void Sinal_solto_continua_texto(string text) =>
        Assert.Equal(text, Assert.Single(MarkdownReader.Inline(text)).Text);

    [Fact]
    public void Estilo_dentro_de_estilo_e_de_link()
    {
        Assert.Equal(
            [new DocRun("a ", DocStyle.Bold), new DocRun("b", DocStyle.Bold | DocStyle.Italic)],
            MarkdownReader.Inline("**a *b***"));
        Assert.Equal(
            [new DocRun("ver ", DocStyle.None, "https://a.b/c"), new DocRun("isto", DocStyle.Bold, "https://a.b/c")],
            MarkdownReader.Inline("[ver **isto**](https://a.b/c)"));
        Assert.Equal(
            [new DocRun("em "), new DocRun("https://a.b/c", DocStyle.None, "https://a.b/c"), new DocRun(".")],
            MarkdownReader.Inline("em https://a.b/c."));
        Assert.Equal("*não*", Assert.Single(MarkdownReader.Inline(@"\*não\*")).Text);
    }

    [Fact]
    public void Listas_dentro_de_listas_e_tarefas()
    {
        var items = MarkdownReader.Read("1. um\n   - dentro\n     continua\n2) dois\n- [x] feito\n- [ ] falta").Cast<DocItem>().ToArray();
        Assert.Equal([(0, "1."), (1, "•"), (0, "2."), (0, "•"), (0, "•")], items.Select(i => (i.Depth, i.Marker)));
        Assert.Equal("dentro continua", DocText.Plain(items[1].Runs));
        Assert.Equal([null, null, null, true, false], items.Select(i => i.Checked));
    }

    [Fact]
    public void Tabela_com_alinhamento_barra_e_celula_faltando()
    {
        var table = Assert.IsType<DocTable>(Assert.Single(MarkdownReader.Read("| a | b | c |\n|:--|:-:|--:|\n| 1 \\| 2 | `x|y` |")));
        Assert.Equal([DocAlign.Start, DocAlign.Center, DocAlign.End], table.Columns);
        Assert.Equal(["1 | 2", "x|y", ""], table.Rows[1].Select(DocText.Plain));
    }

    [Fact]
    public void Notas_numeradas_na_ordem_do_texto()
    {
        var blocks = MarkdownReader.Read("[^b]: segunda\n[^a]: primeira\num[^a] e dois[^b]");
        Assert.Equal("um¹ e dois²", DocText.Plain(Assert.IsType<DocParagraph>(blocks[0]).Runs));
        Assert.Equal(["1. primeira", "2. segunda"], blocks.OfType<DocItem>().Select(i => $"{i.Marker} {DocText.Plain(i.Runs)}"));
    }

    [Fact]
    public void Codigo_nao_e_interpretado_e_pode_ficar_sem_fechar()
    {
        var blocks = MarkdownReader.Read("```cs\n# não é título\n[^1]: nem nota\n```\ntexto\n~~~\naberto");
        Assert.Equal(new DocCode("cs", "# não é título\n[^1]: nem nota"), blocks[0]);
        Assert.IsType<DocParagraph>(blocks[1]);
        Assert.Equal(new DocCode("", "aberto"), blocks[2]);
    }

    [Fact]
    public void Aviso_quebra_de_linha_e_titulo_sublinhado()
    {
        var blocks = MarkdownReader.Read("Título\n===\n> [!TIP]\n> **oi**\n\numa  \ndois\ntrês");
        Assert.Equal(1, Assert.IsType<DocHeading>(blocks[0]).Level);
        var quote = Assert.IsType<DocQuote>(blocks[1]);
        Assert.Equal("TIP", quote.Kind);
        Assert.Single(quote.Blocks);
        Assert.Equal("uma\ndois três", DocText.Plain(Assert.IsType<DocParagraph>(blocks[2]).Runs));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("> [!NOTE]")]
    [InlineData(">")]
    [InlineData("|")]
    [InlineData("- ")]
    [InlineData("```")]
    [InlineData("[^1]:")]
    [InlineData("****")]
    [InlineData("`")]
    [InlineData("\\")]
    [InlineData("[](")]
    [InlineData("https://")]
    public void Markdown_incompleto_nao_quebra(string? markdown) => MarkdownReader.Read(markdown);

    [Fact]
    public void Roteiro_de_exemplo_usa_todos_os_blocos()
    {
        var blocks = MarkdownReader.Read(File.ReadAllText(Raw("roteiro_de_trilha.md")));
        foreach (var type in new[] { typeof(DocHeading), typeof(DocParagraph), typeof(DocItem), typeof(DocQuote), typeof(DocCode), typeof(DocTable), typeof(DocImage), typeof(DocRule) })
            Assert.Contains(blocks, b => b.GetType() == type);
        Assert.Equal("1.", Assert.IsType<DocItem>(blocks[^1]).Marker);
    }

    [Fact]
    public void Word_traz_titulos_listas_tabela_link_e_imagem()
    {
        using var file = File.OpenRead(Raw("ata_da_reuniao.docx"));
        var blocks = WordReader.Read(file);
        Assert.Equal([1, 2, 2, 3], blocks.OfType<DocHeading>().Select(h => h.Level));
        Assert.Equal([(0, "1."), (0, "2."), (0, "3."), (1, "•")], blocks.OfType<DocItem>().Select(i => (i.Depth, i.Marker)));
        var table = Assert.Single(blocks.OfType<DocTable>());
        Assert.Equal([DocAlign.Start, DocAlign.Start, DocAlign.End], table.Columns);
        Assert.Equal(4, table.Rows.Count);
        Assert.Contains(blocks.OfType<DocParagraph>().SelectMany(p => p.Runs), r => r.Link == "https://www.gov.br/icmbio");
        Assert.Contains(blocks.OfType<DocParagraph>().SelectMany(p => p.Runs), r => r.Style == DocStyle.Strike);
        Assert.True(Assert.Single(blocks.OfType<DocImage>()).Data!.Length > 1000);
    }

    [Fact]
    public void Csv_descobre_o_separador_e_respeita_aspas()
    {
        var rows = CsvReader.Read(File.ReadAllText(Raw("gastos_da_viagem.csv")));
        Assert.All(rows, r => Assert.Equal(4, r.Count));
        Assert.Equal("Cartucho de gás; 230 g", rows[4][0]);
        Assert.Equal(["a \"b\"", "c\nd"], CsvReader.Read("x,y\n\"a \"\"b\"\"\",\"c\nd\"")[1]);
    }

    [Theory]
    [InlineData("json", "{ \"a\": \"b\", \"c\": 1.5, \"d\": true }", CodeKind.Attribute, "\"a\"")]
    [InlineData("py", "x = 1  # nota", CodeKind.Comment, "# nota")]
    [InlineData("cs", "var url = \"http://a\"; // fim", CodeKind.String, "\"http://a\"")]
    [InlineData("xml", "<a b=\"c\"/>", CodeKind.Attribute, "b")]
    [InlineData("log", "2026-11-13 06:45:00 ERROR sem rede", CodeKind.Element, "ERROR")]
    public void Cores_do_codigo(string language, string code, CodeKind kind, string text)
    {
        var parts = CodeColors.Split(code, language);
        Assert.Contains((text, kind), parts);
        Assert.Equal(code, string.Concat(parts.Select(p => p.Text)));
    }

    [Fact]
    public void Diferenca_reconstroi_os_dois_lados()
    {
        const string before = "a\nb\nc\nd", after = "a\nx\nc\nd\ne";
        var diff = TextDiff.Lines(before, after);
        Assert.Equal(before, string.Join('\n', diff.Where(l => l.Kind != DiffKind.Added).Select(l => l.Text)));
        Assert.Equal(after, string.Join('\n', diff.Where(l => l.Kind != DiffKind.Removed).Select(l => l.Text)));
        Assert.Equal(3, diff.Count(l => l.Kind != DiffKind.Same));
    }

    // A busca e a voz olham os blocos, e não a tela: os trechos precisam sair na ordem em que são desenhados.
    [Fact]
    public void Trechos_do_bloco_na_ordem_da_tela()
    {
        var blocks = MarkdownReader.Read("> um\n>\n> - dois\n\n| a | b |\n|---|---|\n| c | d |");
        Assert.Equal(["um", "dois"], DocText.Pieces(blocks[0]));
        Assert.Equal(["a", "b", "c", "d"], DocText.Pieces(blocks[1]));
        Assert.Empty(DocText.Pieces(new DocRule()));
    }

    [Fact]
    public void Codigo_longo_vira_trechos_sem_perder_linhas()
    {
        var code = string.Join("\r\n", Enumerable.Range(1, 95).Select(n => $"\tlinha {n}")) + "\r\n\r\n";
        var pieces = DocText.Pieces(new DocCode("txt", code)).ToList();
        Assert.Equal([40, 40, 15], pieces.Select(p => p.Split((char)10).Length));
        Assert.StartsWith("    linha 41", pieces[1]);
        Assert.EndsWith("linha 95", pieces[2]);
    }

    [Fact]
    public void Titulos_e_tarefas_dentro_de_citacao_tambem_contam()
    {
        var blocks = MarkdownReader.Read("# Um\n\ntexto\n\n> ## Dois\n>\n> - [x] feita\n\n- [ ] falta\n- comum");
        Assert.Equal([("Um", 0), ("Dois", 2)], DocText.Headings(blocks).Select(h => (DocText.Plain(h.Heading.Runs), h.Block)));
        Assert.Equal([true, false], DocText.Tasks(blocks).Select(t => t.Checked!.Value));
    }

    [Theory]
    [InlineData("A trilha, a TRILHA e a trílha", "trilha", new[] { 2, 12, 23 })]
    [InlineData("coração", "CORACAO", new[] { 0 })]
    [InlineData("coracao", "coração", new[] { 0 })]
    [InlineData("aaaa", "aa", new[] { 0, 2 })]
    [InlineData("nada aqui", "tudo", new int[0])]
    public void Busca_ignora_maiusculas_e_acentos(string text, string term, int[] starts) =>
        Assert.Equal(starts, DocText.Find(text, term).Select(f => f.Start));

    [Fact]
    public void Busca_acha_acento_escrito_a_parte() =>
        Assert.Equal((2, 8), Assert.Single(DocText.Find("o corac\u0327ao", "coração")));
}
