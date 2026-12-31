using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Hosting;
using ComponentVault.Lib.Showcase.Cameras;
using ComponentVault.Lib.Showcase.Popups;
using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using ZXing;

namespace ComponentVault.Lib.Showcase.CodeScanners;

[ShowcasePreview("barcode.base")]
public partial class BarcodeBasePreview : ContentView
{
    public BarcodeBasePreview() => InitializeComponent();

    // snippet:barcode.base.code
    private int _count;

    private void OnScanned(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CodeEntry.Text)) return;
        LastLabel.Text = $"Leitura {++_count}: {CodeEntry.Text.Trim()}";
        CodeEntry.Text = "";
        Dispatcher.Dispatch(() => CodeEntry.Focus()); // o próximo bipe cai no mesmo campo
    }

    private void OnNumberChanged(object? sender, TextChangedEventArgs e)
    {
        var digits = e.NewTextValue ?? "";
        NumberLabel.Text = digits.Length is 8 or 12 or 13 or 14
            ? CodeDigits.IsProduct(digits) ? "Confere" : "Não confere: há um número trocado"
            : "O último dígito confere os outros";
    }
    // /snippet:barcode.base.code
}

[ShowcasePreview("barcode.styled")]
public partial class BarcodeStyledPreview : ContentView
{
    private int _sample = -1;
    private bool _busy;

    public BarcodeStyledPreview()
    {
        InitializeComponent();
        OnNextSample(null, EventArgs.Empty);
    }

    // snippet:barcode.styled.code
    private async void OnPhotoClicked(object? sender, EventArgs e) => await PickAsync(async () => await MediaPicker.Default.CapturePhotoAsync());

    private async void OnPickClicked(object? sender, EventArgs e) =>
        await PickAsync(async () => (await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { SelectionLimit = 1 }))?.FirstOrDefault());

    private async Task PickAsync(Func<Task<FileResult?>> pick)
    {
        if (_busy) return;
        _busy = true;
        try
        {
            if (await pick() is not { } file) return; // desistiu
            await using var stream = await file.OpenReadAsync();
            using var copy = new MemoryStream();
            await stream.CopyToAsync(copy);
            await ReadAsync(copy.ToArray(), "Sua imagem");
        }
        catch (PermissionException) { StatusLabel.Text = "Sem permissão para a câmera. Escolha uma imagem."; }
        catch (FeatureNotSupportedException) { StatusLabel.Text = "Este aparelho não tem câmera. Escolha uma imagem."; }
        finally { _busy = false; }
    }

    private async Task ReadAsync(byte[] image, string name)
    {
        SampleImage.Source = ImageSource.FromStream(() => new MemoryStream(image));
        ImageLabel.Text = name;
        StatusLabel.Text = "Procurando…";
        try
        {
            var found = await CodeImage.ReadAsync(new MemoryStream(image));
            Result.IsVisible = false;
            StatusLabel.Text = found.Count switch { 0 => "Nenhum código nessa imagem. Tente mais de perto e sem reflexo.", 1 => "1 código encontrado", _ => $"{found.Count} códigos; este é o primeiro" };
            if (found.Count > 0) Result.Show(found[0]);
        }
        catch (InvalidDataException error) { StatusLabel.Text = error.Message; }
    }
    // /snippet:barcode.styled.code

    private async void OnNextSample(object? sender, EventArgs e)
    {
        (string Name, string Text, BarcodeFormat Format)[] samples =
        [
            ("Link", CodeSamples.Link, BarcodeFormat.QR_CODE), ("Rede Wi-Fi", CodeSamples.Wifi, BarcodeFormat.QR_CODE),
            ("Pix de exemplo", CodeSamples.Pix, BarcodeFormat.QR_CODE), ("Boleto de exemplo", CodeSamples.Boleto, BarcodeFormat.ITF),
            ("Contato", CodeSamples.Contact, BarcodeFormat.QR_CODE), ("Produto", CodeSamples.Products[0].Code, BarcodeFormat.EAN_13),
        ];
        _sample = (_sample + 1) % samples.Length;
        var (name, text, format) = samples[_sample];
        await ReadAsync(await Task.Run(() => CodeArt.Png(CodeWriter.Encode(text, format), CodeStyle.Plain, 900)), name);
    }

    // snippet:barcode.styled.boleto
    private void OnBoletoChanged(object? sender, TextChangedEventArgs e)
    {
        var digits = CodeDigits.Only(e.NewTextValue ?? "") ?? "";
        var bill = digits.StartsWith('8');
        var expected = bill ? 48 : 47; // conta de consumo tem um número a mais
        if (digits.Length < expected)
        {
            BoletoField.State = FieldState.Normal;
            BoletoField.Hint = digits.Length == 0 ? "Os números no alto do boleto" : $"{digits.Length} de {expected}";
            return;
        }
        var content = CodeContent.Read(digits, DateOnly.FromDateTime(DateTime.Today));
        var valid = content.Kind is CodeKind.Boleto or CodeKind.Bill;
        BoletoField.State = valid ? FieldState.Success : FieldState.Error;
        BoletoField.Hint = valid
            ? bill ? content.Title : $"{content.Title}, vence em {content.Fields.First(f => f.Name == "Vencimento").Value}"
            : "Algum número está trocado. Confira com o papel.";
    }
    // /snippet:barcode.styled.boleto

    private void OnFillBoleto(object? sender, EventArgs e) => BoletoField.Text = CodeDigits.TypedBoleto(CodeSamples.Boleto);
}

[ShowcasePreview("barcode.custom")]
public partial class BarcodeCustomPreview : ContentView
{
    private bool _opening;
    private byte[]? _sheet;

    // snippet:barcode.custom.code
    private static readonly (string Title, string Detail, FluentIcons Icon, Func<ScanOptions> Options)[] AllUses =
    [
        ("Qualquer código", "QR, barras, Data Matrix, Aztec e PDF417", FluentIcons.ScanQrCode24, () => new ScanOptions()),
        ("Pagar com Pix", "Só aceita Pix e diz por que recusou o resto", FluentIcons.Payment24, () => new ScanOptions
        {
            Formats = [BarcodeFormat.QR_CODE],
            Hint = "Aponte para o QR Code do Pix",
            Check = code => Kind(code) is CodeKind.Pix ? new(ScanVerdict.Accept, "Pix") : new(ScanVerdict.Reject, "Este código não é de Pix"),
        }),
        ("Boleto", "Guia comprida: vire o celular para as barras caberem", FluentIcons.BuildingBank24, () => new ScanOptions
        {
            Formats = [BarcodeFormat.ITF],
            Long = true,
            Hint = "Encaixe as barras do boleto na guia",
            Check = code => Kind(code) is CodeKind.Boleto or CodeKind.Bill ? new(ScanVerdict.Accept, "Boleto") : new(ScanVerdict.Reject, "Os números não conferem com um boleto"),
        }),
        ("Contagem de estoque", "Lê sem parar e soma; dá para corrigir na lista", FluentIcons.BoxMultiple24, () => new ScanOptions
        {
            Formats = CodeReader.Products,
            Continuous = true,
            Counting = true,
            Hint = "Passe um produto por vez",
            Check = code => !CodeDigits.IsProduct(code.Text)
                ? new(ScanVerdict.Reject, "O número não confere")
                : new(ScanVerdict.Accept, CodeSamples.Products.FirstOrDefault(p => p.Code == code.Text).Name ?? "Produto sem cadastro"),
        }),
        ("Entrada do evento", "Bilhete válido, já usado ou desconhecido", FluentIcons.TicketDiagonal24, Gate),
        ("Escolher entre vários", TapWord.Say("Marca todos na imagem, e você toca no certo"), FluentIcons.SelectObject24, () => new ScanOptions
        {
            Choose = true,
            Hint = "Enquadre os códigos e escolha um",
        }),
    ];

    private static CodeKind Kind(ScannedCode code) => CodeContent.Read(code.Text, DateOnly.FromDateTime(DateTime.Today)).Kind;

    // A regra é do app: aqui, uma lista na memória; de verdade, uma consulta ao servidor.
    private static ScanOptions Gate()
    {
        var used = new HashSet<string>();
        return new ScanOptions
        {
            Continuous = true,
            Hint = "Mostre o bilhete",
            Check = code => CodeSamples.Tickets.FirstOrDefault(t => t.Code == code.Text).Name is not { } guest
                ? new(ScanVerdict.Reject, "Bilhete desconhecido")
                : used.Add(code.Text) ? new(ScanVerdict.Accept, guest) : new(ScanVerdict.Repeat, $"Já entrou: {guest}"),
        };
    }

    private async Task OpenAsync(string title, ScanOptions options)
    {
        if (_opening || PageLocator.FindPage(this) is not { } page) return;
        _opening = true;
        try
        {
            var entries = await CodeScannerPage.OpenAsync(page.Navigation, options);
            if (entries.Count == 0) return; // desistiu
            Result.IsVisible = !options.Continuous;
            ListCard.IsVisible = options.Continuous;
            if (options.Continuous) ShowList(title, entries, options.Counting);
            else Result.Show(entries[0].Code);
            await ScrollToTopAsync();
        }
        finally
        {
            _opening = false;
        }
    }

    // Quem abriu um uso do fim da lista voltaria sem ver o resultado, que fica no alto.
    private async Task ScrollToTopAsync()
    {
        await Task.Delay(120); // o cartão precisa entrar no layout antes
        double y = 0;
        for (Element? at = this; at is VisualElement element; at = at.Parent)
        {
            if (element is ScrollView { Orientation: not ScrollOrientation.Horizontal } scroll)
            {
                await scroll.ScrollToAsync(0, Math.Max(0, y - scroll.Padding.Top - 16), !ReducedMotion.IsOn);
                return;
            }
            y += element.Y;
        }
    }
    // /snippet:barcode.custom.code

    public BarcodeCustomPreview()
    {
        InitializeComponent();
        for (var i = 0; i < AllUses.Length; i++)
        {
            if (i > 0) Uses.Add(new BoxView { Style = (Style)Application.Current!.Resources["Divider"], Margin = new Thickness(78, 0, 0, 0) });
            Uses.Add(UseRow(AllUses[i]));
        }
        LoadSheet();
        BuildMaker();
    }

    private Grid UseRow((string Title, string Detail, FluentIcons Icon, Func<ScanOptions> Options) use)
    {
        var icon = new MauiIcon { Icon = use.Icon, IconSize = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        var tile = new Border { WidthRequest = 46, HeightRequest = 46, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 10 }, VerticalOptions = LayoutOptions.Center, Content = icon };
        tile.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        var arrow = new MauiIcon { Icon = FluentIcons.ChevronRight20, IconSize = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center };
        arrow.SetThemeColor(MauiIcon.IconColorProperty, "InkSecondary");
        var row = new Grid { Padding = new Thickness(16, 13), ColumnSpacing = 16, ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)], BackgroundColor = Colors.Transparent };
        row.Add(tile);
        row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { Text(use.Title, "Ink", 16, "JakartaSemiBold"), Text(use.Detail, "InkSecondary", 13, "JakartaRegular") } }, 1);
        row.Add(arrow, 2);
        Motion.SetPress(row, true);
        SemanticProperties.SetDescription(row, $"{use.Title}. {use.Detail}");
        row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => _ = OpenAsync(use.Title, use.Options())) });
        return row;
    }

    private void ShowList(string title, IReadOnlyList<ScanEntry> entries, bool counting)
    {
        ListTitle.Text = counting ? $"{title}: {entries.Sum(e => e.Count)} unidades" : $"{title}: {entries.Count}";
        List.Clear();
        foreach (var entry in entries)
        {
            var row = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = 12 };
            row.Add(new VerticalStackLayout { Spacing = 1, Children = { Text(entry.Name, "Ink", 15, "JakartaSemiBold"), Text(entry.Code.Text, "InkSecondary", 13, "JetBrainsMono") } });
            if (counting) row.Add(Text($"{entry.Count}×", "Ink", 17, "JakartaBold"), 1);
            List.Add(row);
        }
    }

    private static Label Text(string text, string color, double size, string family)
    {
        var label = new Label { Text = text, FontFamily = family, FontSize = size, VerticalOptions = LayoutOptions.Center };
        label.SetThemeColor(Label.TextColorProperty, color);
        return label;
    }

    private async void LoadSheet()
    {
        _sheet = await Task.Run(() => CodeArt.Sheet(CodeSamples.Sheet, VaultHostingExtensions.Typeface));
        SheetImage.Source = ImageSource.FromStream(() => new MemoryStream(_sheet));
    }

    private async void OnShareSheet(object? sender, EventArgs e)
    {
        if (_sheet is null) return;
        var path = CameraShot.NewPath("codigos_para_testar", ".png");
        await File.WriteAllBytesAsync(path, _sheet);
        await Share.Default.RequestAsync(new ShareFileRequest("Códigos para testar", new ShareFile(path)));
    }

    // ----- O gerador -----

    private sealed record CodeRecipe(string Name, FluentIcons Icon, (string Label, string Text, Keyboard Keyboard)[] Fields, Func<string[], string> Write, BarcodeFormat Format = BarcodeFormat.QR_CODE);

    // snippet:barcode.custom.kinds
    private static readonly CodeRecipe[] AllKinds =
    [
        new("Link", FluentIcons.Link24, [("Endereço", CodeSamples.Link, Keyboard.Url)], f => f[0].Trim()),
        new("Wi-Fi", FluentIcons.Wifi124, [("Nome da rede", "Abrigo da Serra", Keyboard.Text), ("Senha", "fogueira-2026", Keyboard.Plain)], f => CodeWriter.Wifi(f[0], f[1])),
        new("Contato", FluentIcons.Person24, [("Nome", "Nina Andrade", Keyboard.Text), ("Telefone", "+55 31 90000-0000", Keyboard.Telephone), ("E-mail", "nina@example.com", Keyboard.Email)], f => CodeWriter.Contact(f[0], f[1], f[2])),
        new("Pix", FluentIcons.Payment24, [("Chave", "doacao@example.com", Keyboard.Text), ("Nome de quem recebe", "Serra Azul Trilhas", Keyboard.Text), ("Valor, se quiser fixar", "25,00", Keyboard.Numeric)],
            f => CodeWriter.Pix(f[0], f[1], "Belo Horizonte", decimal.TryParse(f[2], System.Globalization.CultureInfo.GetCultureInfo("pt-BR"), out var value) ? value : null)),
        new("Evento", FluentIcons.CalendarAdd24, [("Nome", "Travessia da Serra", Keyboard.Text), ("Local", "Portaria norte", Keyboard.Text)],
            f => CodeWriter.Event(f[0], DateTime.Today.AddDays(7).AddHours(7), DateTime.Today.AddDays(7).AddHours(12), f[1])),
        new("Produto", FluentIcons.ShoppingBag24, [("Os 12 primeiros números", "200000000101", Keyboard.Numeric)],
            f => f[0].Length == 12 && f[0].All(char.IsAsciiDigit) ? f[0] + CodeDigits.Ean(f[0]) : throw new ArgumentException("O EAN-13 pede 12 números; o último é calculado."), BarcodeFormat.EAN_13),
    ];

    private static readonly (string Name, SKColor From, SKColor? To)[] Inks =
    [
        ("Preto", SKColor.Parse("#03071E"), null),
        ("Vinho", SKColor.Parse("#6A040F"), null),
        ("Pôr do sol", SKColor.Parse("#C22A02"), SKColor.Parse("#6A040F")),
        ("Verde", SKColor.Parse("#0B5D50"), null),
        ("Claro demais", SKColor.Parse("#FAA307"), null),
    ];
    // /snippet:barcode.custom.kinds

    private CodeRecipe _kind = AllKinds[0];
    private int _color;
    private CodeMatrix? _matrix;
    private string _text = "";
    private int _checks;

    private void BuildMaker()
    {
        DotsPicker.Items = ["Retos", "Suaves", "Redondos"];
        DotsPicker.SelectedIndex = 1;
        DotsPicker.SelectionChanged += (_, _) => Remake();
        for (var i = 0; i < AllKinds.Length; i++) Kinds.Add(KindTile(AllKinds[i]), i % 3, i / 3);
        for (var i = 0; i < Inks.Length; i++) Swatches.Add(Swatch(i));
        MarkSwitch.IsToggled = true;
        SelectKind(AllKinds[0]);
        SelectColor(0);
    }

    private Border KindTile(CodeRecipe kind)
    {
        var icon = new MauiIcon { Icon = kind.Icon, IconSize = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center };
        icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        var name = Text(kind.Name, "Ink", 14, "JakartaMedium");
        name.HorizontalOptions = LayoutOptions.Center;
        var tile = new Border { BindingContext = kind, StrokeThickness = 2, StrokeShape = new RoundRectangle { CornerRadius = 14 }, Padding = new Thickness(6, 12), Content = new VerticalStackLayout { Spacing = 6, Children = { icon, name } } };
        tile.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        Motion.SetPress(tile, true);
        SemanticProperties.SetDescription(tile, kind.Name);
        Accessible.SetRole(tile, TouchRole.Choice);
        tile.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => SelectKind(kind)) });
        return tile;
    }

    private void SelectKind(CodeRecipe kind)
    {
        _kind = kind;
        foreach (var tile in Kinds.Children.OfType<Border>())
        {
            var on = ReferenceEquals(tile.BindingContext, kind);
            tile.SetThemeBrush(Border.StrokeProperty, on ? "AccentText" : "Hairline");
            Accessible.SetIsOn(tile, on);
        }
        Fields.Clear();
        foreach (var (label, text, keyboard) in kind.Fields)
        {
            var field = new VaultTextField { Label = label, Text = text, Keyboard = keyboard };
            field.TextChanged += (_, _) => Remake();
            Fields.Add(field);
        }
        LookPanel.IsVisible = MarkRow.IsVisible = kind.Format == BarcodeFormat.QR_CODE;
        Remake();
    }

    private Border Swatch(int index)
    {
        var (name, from, to) = Inks[index];
        var fill = new LinearGradientBrush([new GradientStop(from.ToMauiColor(), 0), new GradientStop((to ?? from).ToMauiColor(), 1)], new Point(0, 0), new Point(1, 1));
        var dot = new Border { WidthRequest = 34, HeightRequest = 34, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 17 }, Background = fill, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var ring = new Border { WidthRequest = 46, HeightRequest = 46, Padding = 0, StrokeThickness = 2, StrokeShape = new RoundRectangle { CornerRadius = 23 }, BackgroundColor = Colors.Transparent, Content = dot };
        SemanticProperties.SetDescription(ring, name);
        Accessible.SetRole(ring, TouchRole.Choice);
        ring.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { SelectColor(index); Remake(); }) });
        return ring;
    }

    private void SelectColor(int index)
    {
        _color = index;
        for (var i = 0; i < Swatches.Children.Count; i++)
        {
            var ring = (Border)Swatches.Children[i];
            if (i == index) ring.SetThemeBrush(Border.StrokeProperty, "AccentText");
            else ring.Stroke = Colors.Transparent;
            Accessible.SetIsOn(ring, i == index);
        }
    }

    private void OnLookChanged(object? sender, ToggledEventArgs e) => Remake();

    // snippet:barcode.custom.check
    private CodeStyle Look => new(Inks[_color].From, SKColors.White, (CodeDots)Math.Max(0, DotsPicker.SelectedIndex), Inks[_color].To,
        _kind.Format == BarcodeFormat.QR_CODE && MarkSwitch.IsToggled ? "SA" : null);

    private string? Caption => _kind.Format == BarcodeFormat.EAN_13 ? _text : null;

    private async void Remake()
    {
        if (Fields.Count < _kind.Fields.Length) return; // ainda montando os campos
        var turn = ++_checks;
        try
        {
            _text = _kind.Write([.. Fields.Children.OfType<VaultTextField>().Select(f => f.Text ?? "")]);
            _matrix = CodeWriter.Encode(_text, _kind.Format, strong: Look.Mark is not null);
        }
        catch (ArgumentException error)
        {
            _matrix = null;
            CheckLabel.Text = error.Message;
        }
        SaveButton.IsEnabled = ShareButton.IsEnabled = _matrix is not null;
        OnCodeSizeChanged(null, EventArgs.Empty);
        Canvas.InvalidateSurface();
        if (_matrix is not { } matrix) return;

        // A prova é ler o desenho pronto. Espera a pessoa parar de digitar.
        var (look, text, format) = (Look, _text, _kind.Format);
        await Task.Delay(350);
        if (turn != _checks) return;
        var found = await Task.Run(() => CodeImage.ReadAsync(new MemoryStream(CodeArt.Png(matrix, look, 600)), [format]));
        if (turn != _checks) return;
        CheckLabel.Text =
            found.All(f => f.Text != text) ? "O leitor não reconheceu este desenho. Mude a cor ou os pontos." :
            CodeArt.Contrast(look) < 4 ? "Lido aqui, mas o contraste é baixo: muitos celulares não vão conseguir." :
            $"Conferido: dá para ler. {text.Length} letras em {matrix.Columns}{(matrix.Rows > 1 ? $" × {matrix.Rows} pontos" : " barras")}.";
    }
    // /snippet:barcode.custom.check

    private void OnCodeSizeChanged(object? sender, EventArgs e)
    {
        if (CodeFrame.Width <= 0) return;
        var square = _kind.Format == BarcodeFormat.QR_CODE;
        var height = Math.Round(Math.Min(square ? CodeFrame.Width : CodeFrame.Width / 2.1, 340));
        if (Math.Abs(CodeFrame.HeightRequest - height) > 1) CodeFrame.HeightRequest = height;
    }

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        e.Surface.Canvas.Clear(SKColors.White);
        if (_matrix is { } matrix) CodeArt.Draw(e.Surface.Canvas, Fit(e.Info, CodeArt.Ratio(matrix)), matrix, Look, Caption, VaultHostingExtensions.Typeface);
    }

    private static SKRect Fit(SKImageInfo area, float ratio)
    {
        var (width, height) = PhotoFrames.Fit(area.Width, area.Height, ratio);
        return SKRect.Create((float)(area.Width - width) / 2, (float)(area.Height - height) / 2, (float)width, (float)height);
    }

    private async Task<CameraShot?> WritePngAsync()
    {
        if (_matrix is not { } matrix) return null;
        var path = CameraShot.NewPath("codigo", ".png");
        await File.WriteAllBytesAsync(path, CodeArt.Png(matrix, Look, 1200, Caption, VaultHostingExtensions.Typeface));
        return new CameraShot(path, false);
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            if (await WritePngAsync() is { } file) Say(await file.SaveToGalleryAsync() ? "Salvo na galeria." : "Nada foi salvo.");
        }
        catch (Exception error) { Say($"Não deu para salvar: {error.Message}"); }
    }

    private void Say(string text)
    {
        MakerStatus.Text = text;
        MakerStatus.IsVisible = true;
        SemanticScreenReader.Announce(text);
    }

    private async void OnShareClicked(object? sender, EventArgs e)
    {
        if (await WritePngAsync() is { } file) await Share.Default.RequestAsync(new ShareFileRequest("Código", new ShareFile(file.Path)));
    }
}
