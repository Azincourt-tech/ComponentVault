using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ComponentVault.Lib.Showcase.PdfViewers;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace ComponentVault.Tests.Services;

/// <summary>Marca d'água no PDF: onde ela vai e o que não pode mudar no arquivo.</summary>
public sealed class PdfMarkTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("marca").FullName;
    private static readonly MarkOutline Square = new("0 0 m 300 0 l 300 70 l 0 70 l h\n", 300);
    private static readonly MarkInk Red = new(0.6, 0, 0, 0.2);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // ---- Onde a marca vai ----

    [Theory]
    [InlineData(300)]
    [InlineData(4000)] // texto comprido encolhe
    public void Single_mark_is_centered_and_fits_the_diagonal(double textWidth)
    {
        var plan = PdfMarkPlan.For(595, 842, textWidth, tiled: false);
        var spot = Assert.Single(plan.Spots);
        var length = textWidth * plan.Size / 100;
        Assert.Equal(-length / 2, spot.X, 6);
        Assert.True(length <= Math.Sqrt((595 * 595) + (842 * 842)) * 0.72 + 0.01);
        Assert.True(plan.Size <= 595 * 0.16);
        Assert.InRange(plan.Angle, 54, 55); // de canto a canto numa A4 em pé
    }

    [Fact]
    public void The_same_plan_serves_the_screen_and_the_file()
    {
        var file = PdfMarkPlan.For(595, 842, 700, tiled: true);
        var screen = PdfMarkPlan.For(1190, 1684, 700, tiled: true);
        Assert.Equal(file.Spots.Count, screen.Spots.Count);
        Assert.Equal(file.Size * 2, screen.Size, 6);
        Assert.All(file.Spots.Zip(screen.Spots), pair => Assert.Equal(pair.First.X * 2, pair.Second.X, 6));
    }

    [Theory]
    [InlineData(595, 842)]
    [InlineData(842, 595)]
    public void Tiled_marks_cover_the_page_and_nothing_far_from_it(double width, double height)
    {
        var plan = PdfMarkPlan.For(width, height, 500, tiled: true);
        var length = 500 * plan.Size / 100;
        var (sin, cos) = Math.SinCos(plan.Angle * Math.PI / 180);
        var middles = plan.Spots.Select(s => (X: ((s.X + (length / 2)) * cos) + (s.Y * sin), Y: (s.Y * cos) - ((s.X + (length / 2)) * sin))).ToList();
        Assert.All(middles, m => Assert.True(Math.Abs(m.X) <= (width / 2) + length && Math.Abs(m.Y) <= (height / 2) + length));
        foreach (var x in new[] { -1, 1 })
            foreach (var y in new[] { -1, 1 })
                Assert.Contains(middles, m => m.X * x > 0 && m.Y * y > 0); // há marca nos quatro cantos
    }

    // ---- O arquivo ----

    private string Make(string name, int rotate = 0, double[]? media = null, double[]? crop = null, int pages = 1)
    {
        using var document = new PdfDocument();
        for (var i = 0; i < pages; i++)
        {
            var page = document.AddPage();
            media ??= [0, 0, 600, 800];
            page.MediaBox = new PdfRectangle(new PdfSharp.Drawing.XPoint(media[0], media[1]), new PdfSharp.Drawing.XPoint(media[2], media[3]));
            if (crop is not null) page.Elements["/CropBox"] = new PdfRectangle(new PdfSharp.Drawing.XPoint(crop[0], crop[1]), new PdfSharp.Drawing.XPoint(crop[2], crop[3]));
            if (rotate != 0) page.Elements.SetInteger("/Rotate", rotate);
            // Muda a escala e não devolve: a marca não pode herdar isso.
            page.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes($"3 0 0 3 10 10 cm BT /F1 12 Tf 20 20 Td (Pagina {i + 1}) Tj ET"));
        }
        var path = Path.Combine(_folder, name);
        document.Save(path);
        return path;
    }

    private static string Content(PdfPage page) =>
        string.Join("\n", page.Contents.Elements.Select(item => Encoding.ASCII.GetString(((PdfDictionary)((PdfSharp.Pdf.Advanced.PdfReference)item).Value).Stream.UnfilteredValue)));

    [Fact]
    public void Text_stays_text_and_the_mark_is_only_drawing()
    {
        var source = Make("texto.pdf", pages: 3);
        var target = Path.Combine(_folder, "marcado.pdf");
        PdfStamp.Apply(source, target, Square, Red, tiled: true);

        using var copy = PdfReader.Open(target, PdfDocumentOpenMode.Import);
        Assert.Equal(3, copy.PageCount);
        for (var i = 0; i < 3; i++)
        {
            var content = Content(copy.Pages[i]);
            Assert.Contains($"(Pagina {i + 1}) Tj", content);
            Assert.Single(Regex.Matches(content, "Tj")); // a marca não acrescentou texto
            Assert.True(Regex.Matches(content, "/MarcaDagua Do").Count > 10);
            Assert.StartsWith("q", content.TrimStart());
        }

        // Uma marca só no arquivo, repetida nas páginas.
        var forms = copy.Pages.Cast<PdfPage>().Select(page => page.Resources.Elements.GetDictionary("/XObject")!.Elements.GetReference("/MarcaDagua")!.ObjectID).Distinct();
        Assert.Single(forms);
    }

    [Fact]
    public void Marking_a_marked_file_again_keeps_the_first_mark()
    {
        var triangle = new MarkOutline("0 0 m 200 0 l 100 70 l h\n", 200);
        var (once, twice) = (Path.Combine(_folder, "uma.pdf"), Path.Combine(_folder, "duas.pdf"));
        PdfStamp.Apply(Make("limpo.pdf", pages: 2), once, Square, Red, tiled: false);
        PdfStamp.Apply(once, twice, triangle, Red, tiled: false);

        using var copy = PdfReader.Open(twice, PdfDocumentOpenMode.Import);
        foreach (var page in copy.Pages.Cast<PdfPage>())
        {
            var used = Regex.Matches(Content(page), @"(/MarcaDagua\d*) Do").Select(m => m.Groups[1].Value).ToList();
            Assert.Equal(2, used.Count);
            Assert.Contains(Square.Path, Drawing(page, used[0]));
            Assert.Contains(triangle.Path, Drawing(page, used[1]));
        }
    }

    [Fact]
    public void Pages_that_share_resources_share_the_mark_too()
    {
        var source = Path.Combine(_folder, "dividido.pdf");
        using (var document = new PdfDocument())
        {
            var shared = new PdfDictionary(document);
            document.Internals.AddObject(shared);
            for (var i = 0; i < 3; i++) document.AddPage().Elements["/Resources"] = shared.Reference;
            document.Save(source);
        }
        var target = Path.Combine(_folder, "dividido_marcado.pdf");
        PdfStamp.Apply(source, target, Square, Red, tiled: false);

        using var copy = PdfReader.Open(target, PdfDocumentOpenMode.Import);
        Assert.All(copy.Pages.Cast<PdfPage>(), page =>
        {
            Assert.Single(page.Resources.Elements.GetDictionary("/XObject")!.Elements.Keys);
            Assert.Single(Regex.Matches(Content(page), "/MarcaDagua Do"));
        });
    }

    private static string Drawing(PdfPage page, string name) =>
        Encoding.ASCII.GetString(page.Resources.Elements.GetDictionary("/XObject")!.Elements.GetDictionary(name)!.Stream.UnfilteredValue);

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    [InlineData(-90)]
    public void Mark_is_centered_on_what_is_seen_and_upright(int rotate)
    {
        var source = Make($"giro{rotate}.pdf", rotate, media: [100, 50, 700, 850], crop: [150, 100, 650, 800]);
        var target = Path.Combine(_folder, "giro_marcado.pdf");
        PdfStamp.Apply(source, target, Square, Red, tiled: false);

        using var copy = PdfReader.Open(target, PdfDocumentOpenMode.Import);
        var own = Content(copy.Pages[0]);
        var steps = Regex.Matches(own[own.LastIndexOf("Q\nq\n", StringComparison.Ordinal)..], @"([-\d. ]+) cm").Take(2)
            .Select(m => m.Groups[1].Value.Trim().Split(' ').Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray()).ToArray();
        var (view, mark) = (steps[0], steps[1]);

        // O meio da marca cai no meio do recorte.
        var (x, y) = ((view[0] * mark[4]) + (view[2] * mark[5]) + view[4], (view[1] * mark[4]) + (view[3] * mark[5]) + view[5]);
        Assert.Equal(400, x, 3);
        Assert.Equal(450, y, 3);

        // Girada pelo leitor, a letra fica em pé: o "para a direita" da marca, girado no sentido do relógio, volta a ser para a direita.
        var turn = -rotate * Math.PI / 180;
        var right = (X: (view[0] * Math.Cos(turn)) - (view[1] * Math.Sin(turn)), Y: (view[0] * Math.Sin(turn)) + (view[1] * Math.Cos(turn)));
        Assert.Equal(1, right.X, 3);
        Assert.Equal(0, right.Y, 3);
    }

    [Fact]
    public void A_file_that_cannot_be_edited_says_so()
    {
        var broken = Path.Combine(_folder, "quebrado.pdf");
        File.WriteAllText(broken, "isto não é um PDF");
        Assert.ThrowsAny<Exception>(() => PdfStamp.Apply(broken, Path.Combine(_folder, "nada.pdf"), Square, Red, tiled: false));

        var locked = Path.Combine(_folder, "senha.pdf");
        using (var document = PdfReader.Open(Make("aberto.pdf"), PdfDocumentOpenMode.Modify))
        {
            document.SecuritySettings.UserPassword = "1234";
            document.Save(locked);
        }
        Assert.ThrowsAny<Exception>(() => PdfStamp.Apply(locked, Path.Combine(_folder, "nada.pdf"), Square, Red, tiled: false));
    }
}
