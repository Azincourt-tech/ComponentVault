using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Showcase.Cameras;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace ComponentVault.Lib.Showcase.CodeScanners;

[ShowcasePreview("barcode.zxing")]
public partial class BarcodeZXingPreview : ContentView
{
    private static readonly (string Name, BarcodeFormat Formats)[] Groups = [("Todos", BarcodeFormats.All), ("Barras", BarcodeFormats.OneDimensional), ("Quadrados", BarcodeFormats.TwoDimensional)];
    private static readonly (string Name, BarcodeFormat Format, string Sample)[] Kinds =
        [("QR", BarcodeFormat.QrCode, "https://example.com"), ("Barras", BarcodeFormat.Code128, "PED-00981"), ("EAN-13", BarcodeFormat.Ean13, "2000000001012"), ("Matrix", BarcodeFormat.DataMatrix, "LOTE-42")];
    private static readonly (string Name, string Color)[] Inks = [("Preto", "#03071E"), ("Vinho", "#6A040F"), ("Verde", "#0B5D50")];

    private CameraBarcodeReaderView? _reader;
    private int _group;
    private int _kind;

    public BarcodeZXingPreview()
    {
        InitializeComponent();
        FormatsPicker.Items = [.. Groups.Select(g => g.Name)];
        FormatsPicker.SelectionChanged += (_, i) => { _group = i; ApplyOptions(); };
        GeneratorPicker.Items = [.. Kinds.Select(k => k.Name)];
        GeneratorPicker.SelectionChanged += (_, i) => SelectKind(i);
        ColorPicker.Items = [.. Inks.Select(c => c.Name)];
        ColorPicker.SelectionChanged += (_, i) => Generator.ForegroundColor = Color.FromArgb(Inks[i].Color);
        Unloaded += (_, _) => TurnOff();
    }

    private void OnFrameSizeChanged(object? sender, EventArgs e)
    {
        var height = Math.Round(Math.Min(LiveFrame.Width, 380));
        if (LiveFrame.Width > 0 && Math.Abs(LiveFrame.HeightRequest - height) > 1) LiveFrame.HeightRequest = height;
    }

    // snippet:barcode.zxing.code
    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (_reader is not null) return;
        if (!BarcodeScanning.IsSupported) { StatusLabel.Text = "Este aparelho não tem câmera."; return; }
        if (!await CameraDevice.RequestAsync()) { StatusLabel.Text = "Sem permissão para a câmera. Ela pode ser liberada nos ajustes do aparelho."; return; }
        try
        {
            _reader = (CameraBarcodeReaderView)((DataTemplate)Resources["LiveReader"]).CreateContent();
            ApplyOptions();
            Live.Content = _reader; // é aqui que a câmera liga
            StartButton.IsVisible = false;
            Panel.IsVisible = true;
            StatusLabel.Text = "Aponte para um código.";
        }
        catch (Exception error)
        {
            TurnOff();
            StatusLabel.Text = $"A câmera não abriu: {error.Message}";
        }
    }

    // As opções são um objeto só: mudar uma delas é trocar o objeto.
    private void ApplyOptions()
    {
        if (_reader is null) return;
        _reader.IsDetecting = DetectingSwitch.IsToggled;
        _reader.Options = new BarcodeReaderOptions
        {
            Formats = Groups[_group].Formats,
            Multiple = MultipleSwitch.IsToggled,
            TryHarder = HarderSwitch.IsToggled,
            TryInverted = InvertedSwitch.IsToggled,
            AutoRotate = RotateSwitch.IsToggled,
            DelayBetweenContinuousScans = 1000, // o mesmo código não chega dez vezes por segundo
        };
    }

    // O evento chega fora da thread da tela.
    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e) => Dispatcher.Dispatch(() =>
    {
        if (_reader is null || e.Results.Length == 0) return;
        StatusLabel.Text = string.Join('\n', e.Results.Select(r => $"{r.Format}: {r.Value}"));
        SemanticScreenReader.Announce("Código lido");
    });

    private void TurnOff()
    {
        if (_reader is not { } reader) return;
        _reader = null;
        reader.IsDetecting = false;
        reader.IsTorchOn = false;
        Live.Content = null;
        reader.Handler?.DisconnectHandler(); // sem isto, a câmera continua ligada
        Panel.IsVisible = false;
        StartButton.IsVisible = true;
        StatusLabel.Text = "Desligado.";
    }
    // /snippet:barcode.zxing.code

    private void OnOptionChanged(object? sender, ToggledEventArgs e) => ApplyOptions();

    private void OnTorchToggled(object? sender, ToggledEventArgs e) { if (_reader is not null) _reader.IsTorchOn = e.Value; }

    private void OnZoomChanged(object? sender, ValueChangedEventArgs e)
    {
        ZoomLabel.Text = $"ZoomFactor: {e.NewValue:0.0}×";
        if (_reader is not null) _reader.ZoomFactor = (float)e.NewValue;
    }

    private void OnFocusClicked(object? sender, EventArgs e) => _reader?.AutoFocus();

    private void OnCameraClicked(object? sender, EventArgs e)
    {
        if (_reader is not null) _reader.CameraLocation = _reader.CameraLocation == CameraLocation.Rear ? CameraLocation.Front : CameraLocation.Rear;
    }

    private void OnStopClicked(object? sender, EventArgs e) => TurnOff();

    // snippet:barcode.zxing.maker
    private void SelectKind(int index)
    {
        _kind = index;
        ValueField.Text = Kinds[index].Sample;
        Generator.Value = ""; // o valor antigo pode não servir para o tipo novo
        Generator.Format = Kinds[index].Format;
        Generator.HeightRequest = Kinds[index].Format is BarcodeFormat.QrCode or BarcodeFormat.DataMatrix ? 200 : 120;
        Generator.Value = Kinds[index].Sample;
    }

    // Texto que não serve para o tipo lança exceção lá dentro: confira antes de passar adiante.
    private void OnValueChanged(object? sender, TextChangedEventArgs e)
    {
        var text = e.NewTextValue ?? "";
        var fits = text.Length > 0 && (Kinds[_kind].Format != BarcodeFormat.Ean13 || CodeDigits.IsProduct(text) && text.Length == 13);
        ValueField.State = fits ? FieldState.Normal : FieldState.Error;
        ValueField.Hint = fits ? "" : text.Length == 0 ? "Escreva alguma coisa" : "O EAN-13 pede 13 números, e o último confere os outros";
        if (fits) Generator.Value = text;
    }

    private async void OnRoundTripClicked(object? sender, EventArgs e)
    {
        try
        {
            var path = CameraShot.NewPath("zxing", ".png");
            await BarcodeGenerator.WriteToFileAsync(Generator.Value ?? "", path, new BarcodeGeneratorOptions { Format = Kinds[_kind].Format, Width = 600, Height = 600, Margin = 2 }, new BarcodeImageOptions { Format = BarcodeImageFormat.Png }, CancellationToken.None);
            var results = await BarcodeReader.DecodeFromFileAsync(path, new BarcodeReaderOptions { Formats = BarcodeFormats.All, TryHarder = true }, CancellationToken.None);
            FileLabel.Text = results is [var first, ..] ? $"{CameraShot.Size(new FileInfo(path).Length)} em PNG. Lido de volta: {first.Value}" : "O arquivo foi gravado, mas não foi lido de volta.";
        }
        catch (Exception error) { FileLabel.Text = $"Não deu certo: {error.Message}"; }
    }
    // /snippet:barcode.zxing.maker
}
