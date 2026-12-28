using System.Globalization;
using System.Text;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfstamp
/// <summary>O contorno do texto da marca, com a letra em tamanho 100, em comandos de desenho do PDF (Y cresce para cima).</summary>
public sealed record MarkOutline(string Path, double Width);

/// <param name="Red">De 0 a 1, como as outras cores.</param>
public readonly record struct MarkInk(double Red, double Green, double Blue, double Opacity);

/// <summary>
/// Põe a marca d'água por cima das páginas de um PDF sem refazê-las (PDFsharp 6.2.4, MIT). O texto, os links e as fotos
/// continuam como estavam. A marca é desenho, e não texto: não aparece na busca, na cópia nem na leitura em voz alta.
/// Ela é gravada uma vez no arquivo e só repetida nas páginas, e por isso quase não pesa.
/// </summary>
public static class PdfStamp
{
    private const string Name = "/MarcaDagua";

    /// <summary>Lança uma exceção se o arquivo não se deixa editar: com senha, com restrições ou com defeito.</summary>
    public static void Apply(string source, string target, MarkOutline outline, MarkInk ink, bool tiled)
    {
        using var document = PdfReader.Open(source, PdfDocumentOpenMode.Modify);
        var form = AddForm(document, outline, ink);
        foreach (var page in document.Pages) Stamp(document, page, form, outline, tiled);
        document.Save(target);
    }

    private static PdfDictionary AddForm(PdfDocument document, MarkOutline outline, MarkInk ink)
    {
        var look = new PdfDictionary(document);
        look.Elements.SetReal("/ca", ink.Opacity);
        var looks = new PdfDictionary(document);
        looks.Elements["/Tinta"] = look;
        var resources = new PdfDictionary(document);
        resources.Elements["/ExtGState"] = looks;

        var form = new PdfDictionary(document);
        form.Elements.SetName("/Type", "/XObject");
        form.Elements.SetName("/Subtype", "/Form");
        // Folga em volta: acento e perna de letra passam da altura 100.
        form.Elements["/BBox"] = new PdfArray(document, new PdfReal(-50), new PdfReal(-60), new PdfReal(outline.Width + 50), new PdfReal(140));
        form.Elements["/Resources"] = resources;
        form.CreateStream(Encoding.ASCII.GetBytes($"/Tinta gs {N(ink.Red)} {N(ink.Green)} {N(ink.Blue)} rg\n{outline.Path}f\n"));
        form.Stream.Zip();
        document.Internals.AddObject(form);
        return form;
    }

    private static void Stamp(PdfDocument document, PdfPage page, PdfDictionary form, MarkOutline outline, bool tiled)
    {
        var objects = page.Resources.Elements.GetDictionary("/XObject");
        if (objects is null) page.Resources.Elements["/XObject"] = objects = new PdfDictionary(document);
        var name = Register(objects, form);

        // A página pode começar fora do zero, ter um recorte e estar girada: a marca segue o que se vê.
        var media = page.MediaBox;
        var crop = page.Elements.ContainsKey("/CropBox") ? page.CropBox : media;
        var (left, bottom) = (Math.Max(media.X1, crop.X1), Math.Max(media.Y1, crop.Y1));
        var (width, height) = (Math.Min(media.X2, crop.X2) - left, Math.Min(media.Y2, crop.Y2) - bottom);
        var turn = ((page.Elements.GetInteger("/Rotate") % 360) + 360) % 360;
        var (seenWidth, seenHeight) = turn is 90 or 270 ? (height, width) : (width, height);
        var plan = PdfMarkPlan.For(seenWidth, seenHeight, outline.Width, tiled);

        // O que a página já tinha fica entre q e Q: o que ela mudou de escala ou de cor não chega à marca.
        page.Contents.PrependContent().CreateStream("q\n"u8.ToArray());
        var draw = new StringBuilder("\nQ\nq\n").Append(ViewMatrix(turn, left, bottom, width, height));
        var (sin, cos) = Math.SinCos(plan.Angle * Math.PI / 180);
        draw.Append($"{N(cos)} {N(sin)} {N(-sin)} {N(cos)} {N(seenWidth / 2)} {N(seenHeight / 2)} cm\n");
        foreach (var spot in plan.Spots) draw.Append($"q {N(plan.Size / 100)} 0 0 {N(plan.Size / 100)} {N(spot.X)} {N(-spot.Y)} cm {name} Do Q\n");
        page.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes(draw.Append("Q\n").ToString()));
    }

    // Um PDF que já foi marcado tem a marca dele com este nome: a nova ganha outro, senão tomaria o lugar da antiga.
    // O mesmo nome só se repete para a mesma marca, quando as páginas dividem os recursos.
    private static string Register(PdfDictionary objects, PdfDictionary form)
    {
        var name = Name;
        for (var next = 2; objects.Elements.ContainsKey(name) && !ReferenceEquals(objects.Elements[name], form.Reference); next++) name = $"{Name}{next}";
        objects.Elements[name] = form.Reference;
        return name;
    }

    /// <summary>Leva do canto de baixo, à esquerda, da página como ela é vista para as medidas do arquivo.</summary>
    private static string ViewMatrix(int turn, double left, double bottom, double width, double height) => turn switch
    {
        90 => $"0 1 -1 0 {N(left + width)} {N(bottom)} cm\n",
        180 => $"-1 0 0 -1 {N(left + width)} {N(bottom + height)} cm\n",
        270 => $"0 -1 1 0 {N(left)} {N(bottom + height)} cm\n",
        _ => $"1 0 0 1 {N(left)} {N(bottom)} cm\n",
    };

    private static string N(double value) => value.ToString("0.#####", CultureInfo.InvariantCulture);
}
// /snippet:control.pdfstamp
