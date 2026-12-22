namespace ComponentVault.Lib.Showcase.PdfViewers;

// snippet:control.pdfprinter
/// <summary>
/// Imprime um PDF pela tela de impressão do Android (impressora, cópias, páginas ou "salvar como PDF").
/// O arquivo já é o que a impressora quer, então basta entregá-lo. No Windows, quem imprime é o leitor
/// instalado: use "Abrir em outro app".
/// </summary>
public static class PdfPrinter
{
#if ANDROID
    public static bool IsSupported => true;

    public static void Print(string path, string title, int pageCount)
    {
        if (Platform.CurrentActivity is not { } activity) return;
        if (activity.GetSystemService(Android.Content.Context.PrintService) is not Android.Print.PrintManager manager) return;
        manager.Print(title, new FileAdapter(path, title, pageCount), null);
    }

    private sealed class FileAdapter(string path, string title, int pageCount) : Android.Print.PrintDocumentAdapter
    {
        public override void OnLayout(Android.Print.PrintAttributes? oldAttributes, Android.Print.PrintAttributes? newAttributes,
            Android.OS.CancellationSignal? cancel, LayoutResultCallback? callback, Android.OS.Bundle? extras)
        {
            if (cancel?.IsCanceled == true) { callback?.OnLayoutCancelled(); return; }
            var info = new Android.Print.PrintDocumentInfo.Builder($"{title}.pdf")
                .SetContentType(Android.Print.PrintContentType.Document)!.SetPageCount(pageCount)!.Build();
            callback?.OnLayoutFinished(info, !Equals(oldAttributes, newAttributes));
        }

        public override void OnWrite(Android.Print.PageRange[]? pages, Android.OS.ParcelFileDescriptor? destination,
            Android.OS.CancellationSignal? cancel, WriteResultCallback? callback)
        {
            try
            {
                using var source = File.OpenRead(path);
                using var target = new Java.IO.FileOutputStream(destination!.FileDescriptor);
                var buffer = new byte[64 * 1024];
                for (int read; (read = source.Read(buffer)) > 0;) target.Write(buffer, 0, read);
                callback?.OnWriteFinished([Android.Print.PageRange.AllPages!]);
            }
            catch (Exception error)
            {
                callback?.OnWriteFailed(error.Message);
            }
        }
    }
#else
    public static bool IsSupported => false;

    public static void Print(string path, string title, int pageCount) { }
#endif
}
// /snippet:control.pdfprinter
