using ComponentVault.Lib.Theming;
using MauiIcons.Core;
using MauiIcons.Fluent;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.CodeScanners;

// snippet:control.coderesult
/// <summary>
/// O que veio no código, em palavras: o tipo, o principal, os detalhes, um aviso quando há risco e o botão que
/// faz sentido para aquilo. Nada acontece sozinho: um QR não mostra para onde leva, e quem decide é a pessoa.
/// </summary>
public class CodeResultView : ContentView
{
    // Já nasce com um ícone: sem nenhum, o MauiIcon não carrega a fonte, e o que vier depois sai como um X.
    private readonly MauiIcon _icon = new() { Icon = FluentIcons.TextT24, IconSize = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Label _kind = Text("InkSecondary", 13, "JakartaMedium");
    private readonly Label _title = Text("Ink", 18, "JakartaSemiBold");
    private readonly VerticalStackLayout _fields = new() { Spacing = 10 };
    private readonly Border _warning;
    private readonly Label _warningText = Text("WarningText", 14, "JakartaMedium");
    private readonly Button _action = new();
    private readonly Button _copy = new() { Text = "Copiar" };
    private readonly Button _share = new() { Text = "Compartilhar", HorizontalOptions = LayoutOptions.Start };
    private readonly Label _status = Text("InkSecondary", 13, "JakartaRegular");
    private CodeContent? _content;

    public CodeResultView()
    {
        IsVisible = _status.IsVisible = false;
        var tile = new Border { WidthRequest = 46, HeightRequest = 46, Padding = 0, StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, VerticalOptions = LayoutOptions.Start, Content = _icon };
        tile.SetThemeColor(BackgroundColorProperty, "SurfaceAlt");
        _icon.SetThemeColor(MauiIcon.IconColorProperty, "AccentText");
        _title.LineBreakMode = LineBreakMode.CharacterWrap;
        var header = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14 };
        header.Add(tile);
        header.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { _kind, _title } }, 1);

        var alert = new MauiIcon { Icon = FluentIcons.Warning24, IconSize = 20, HeightRequest = 20, VerticalOptions = LayoutOptions.Start };
        alert.SetThemeColor(MauiIcon.IconColorProperty, "WarningText");
        var note = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 10 };
        note.Add(alert);
        note.Add(_warningText, 1);
        _warning = new Border { StrokeThickness = 0, StrokeShape = new RoundRectangle { CornerRadius = 12 }, Padding = 12, Content = note };
        _warning.SetThemeColor(BackgroundColorProperty, "WarningTint");

        Use(_action, "PrimaryButton");
        Use(_copy, "SecondaryButton");
        Use(_share, "TertiaryButton");
        _action.Clicked += async (_, _) => { if (_content is { } content) Say(await CodeActions.RunAsync(content)); };
        _copy.Clicked += async (_, _) =>
        {
            if (_content is not { } content) return;
            await Clipboard.Default.SetTextAsync(content.Copy ?? content.Raw);
            Say("Copiado");
        };
        _share.Clicked += async (_, _) => { if (_content is { } content) await Share.Default.RequestAsync(new ShareTextRequest(content.Raw, content.KindName)); };

        var buttons = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Star)], ColumnSpacing = 10 };
        buttons.Add(_action);
        buttons.Add(_copy, 1);
        var card = new Border { Padding = 18, Content = new VerticalStackLayout { Spacing = 16, Children = { header, _warning, _fields, buttons, _share, _status } } };
        card.Style = (Style)Application.Current!.Resources["Card"];
        Content = card;
    }

    public void Show(ScannedCode code)
    {
        var content = CodeContent.Read(code.Text, DateOnly.FromDateTime(DateTime.Today));
        _content = content;
        _icon.Icon = CodeActions.IconOf(content.Kind);
        _kind.Text = $"{content.KindName} · {code.FormatName}";
        _title.Text = content.Title;
        _warning.IsVisible = content.Warning is not null;
        _warningText.Text = content.Warning;
        _fields.Clear();
        foreach (var (name, value) in content.Fields)
        {
            var field = Text("Ink", 15, "JakartaMedium");
            field.Text = value;
            field.LineBreakMode = value.Contains(' ') ? LineBreakMode.WordWrap : LineBreakMode.CharacterWrap;
            var label = Text("InkSecondary", 13, "JakartaRegular");
            label.Text = name;
            _fields.Add(new VerticalStackLayout { Spacing = 1, Children = { label, field } });
        }
        _fields.IsVisible = _fields.Count > 0;
        var action = CodeActions.NameOf(content.Kind);
        _action.IsVisible = action is not null;
        _action.Text = action;
        _copy.Text = content.Kind switch { CodeKind.Wifi when content.Copy is not null => "Copiar senha", CodeKind.Boleto or CodeKind.Bill => "Copiar linha", _ => "Copiar" };
        // Quando copiar é tudo o que há para fazer (Pix e boleto se pagam no banco), ele vira o botão principal.
        Use(_copy, action is null ? "PrimaryButton" : "SecondaryButton");
        Grid.SetColumn(_copy, action is null ? 0 : 1);
        Grid.SetColumnSpan(_copy, action is null ? 2 : 1);
        Say(null);
        IsVisible = true;
        SemanticScreenReader.Announce($"{content.KindName}. {content.Title}. {content.Warning}");
    }

    private void Say(string? text)
    {
        _status.Text = text;
        _status.IsVisible = text is not null;
        if (text is not null) SemanticScreenReader.Announce(text);
    }

    private static void Use(Button button, string style) => button.Style = (Style)Application.Current!.Resources[style];

    private static Label Text(string color, double size, string family)
    {
        var label = new Label { FontSize = size, FontFamily = family, LineBreakMode = LineBreakMode.WordWrap };
        label.SetThemeColor(Label.TextColorProperty, color);
        return label;
    }
}
// /snippet:control.coderesult

// snippet:control.codeactions
/// <summary>O que dá para fazer com cada tipo de código, sempre pelo app do sistema que já cuida daquilo.</summary>
public static class CodeActions
{
    public static FluentIcons IconOf(CodeKind kind) => kind switch
    {
        CodeKind.Link => FluentIcons.Link24,
        CodeKind.Wifi => FluentIcons.Wifi124,
        CodeKind.Contact => FluentIcons.Person24,
        CodeKind.Email => FluentIcons.Mail24,
        CodeKind.Phone => FluentIcons.Call24,
        CodeKind.Sms => FluentIcons.Chat24,
        CodeKind.Location => FluentIcons.Location24,
        CodeKind.Event => FluentIcons.CalendarAdd24,
        CodeKind.Pix => FluentIcons.Payment24,
        CodeKind.Boleto or CodeKind.Bill => FluentIcons.BuildingBank24,
        CodeKind.Invoice => FluentIcons.Receipt24,
        CodeKind.Product => FluentIcons.ShoppingBag24,
        CodeKind.Book => FluentIcons.Book24,
        _ => FluentIcons.TextT24,
    };

    /// <summary>O texto do botão. Nulo quando só resta copiar.</summary>
    public static string? NameOf(CodeKind kind) => kind switch
    {
        CodeKind.Link => "Abrir o site",
        CodeKind.Wifi when CanAddWifi => "Adicionar rede",
        CodeKind.Contact => "Salvar contato",
        CodeKind.Email => "Escrever",
        CodeKind.Phone => "Ligar",
        CodeKind.Sms => "Escrever",
        CodeKind.Location => "Ver no mapa",
        CodeKind.Event => "Pôr na agenda",
        CodeKind.Product or CodeKind.Book => "Pesquisar",
        _ => null,
    };

    private static bool CanAddWifi => OperatingSystem.IsAndroidVersionAtLeast(30);

    /// <summary>Executa. Devolve um recado quando não deu certo.</summary>
    public static async Task<string?> RunAsync(CodeContent content)
    {
        try
        {
            switch (content.Kind)
            {
                case CodeKind.Link:
                    await Browser.Default.OpenAsync(content.Raw.Contains("://") ? content.Raw : "https://" + content.Raw, BrowserLaunchMode.SystemPreferred);
                    break;
                case CodeKind.Product or CodeKind.Book:
                    await Browser.Default.OpenAsync("https://www.google.com/search?q=" + Uri.EscapeDataString(content.Copy ?? content.Raw), BrowserLaunchMode.SystemPreferred);
                    break;
                case CodeKind.Email:
                    await Launcher.Default.OpenAsync(content.Raw);
                    break;
                case CodeKind.Phone: // abre o discador com o número: quem liga é a pessoa
                    await Launcher.Default.OpenAsync("tel:" + content.Title);
                    break;
                case CodeKind.Sms:
                    var message = content.Fields.FirstOrDefault(f => f.Name == "Mensagem").Value;
                    await Launcher.Default.OpenAsync($"sms:{content.Title}{(message is null ? "" : "?body=" + Uri.EscapeDataString(message))}");
                    break;
                case CodeKind.Location:
                    var point = content.Raw[4..].Split('?', ';')[0].Split(',').Select(p => double.Parse(p, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    await Map.Default.OpenAsync(point[0], point[1], new MapLaunchOptions { Name = "Local do código" });
                    break;
                case CodeKind.Contact:
                    await OpenFileAsync("contato.vcf", "text/x-vcard", Card(content));
                    break;
                case CodeKind.Event:
                    await OpenFileAsync("evento.ics", "text/calendar", Calendar(content.Raw));
                    break;
                case CodeKind.Wifi:
                    AddWifi(content);
                    break;
            }
            return null;
        }
        catch (Exception)
        {
            return "Este aparelho não tem um app para isso. Copie ou compartilhe o conteúdo.";
        }
    }

    // O app de contatos e o de agenda sabem abrir estes arquivos e perguntam antes de salvar.
    private static async Task OpenFileAsync(string name, string type, string text)
    {
        var path = System.IO.Path.Combine(FileSystem.CacheDirectory, name);
        await File.WriteAllTextAsync(path, text.Replace("\r\n", "\n").Replace("\n", "\r\n"));
        await Launcher.Default.OpenAsync(new OpenFileRequest(name, new ReadOnlyFile(path, type)));
    }

    private static string Card(CodeContent content)
    {
        if (content.Raw.StartsWith("BEGIN:VCARD", StringComparison.OrdinalIgnoreCase)) return content.Raw;
        string? Field(string name) => content.Fields.FirstOrDefault(f => f.Name == name).Value;
        return CodeWriter.Contact(content.Title, Field("Telefone"), Field("E-mail"), Field("Empresa"));
    }

    private static string Calendar(string text) => text.StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase)
        ? text
        : $"BEGIN:VCALENDAR\nVERSION:2.0\nPRODID:-//Component Gallery//PT\n{text.Trim().Replace("BEGIN:VEVENT", $"BEGIN:VEVENT\nUID:{Guid.NewGuid()}\nDTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}")}\nEND:VCALENDAR";

    private static void AddWifi(CodeContent content)
    {
#if ANDROID
        if (OperatingSystem.IsAndroidVersionAtLeast(30)) OpenWifi(content);
#endif
    }

#if ANDROID
    // A tela do próprio Android mostra a rede e pergunta se pode salvar. O app não precisa de permissão.
    [System.Runtime.Versioning.SupportedOSPlatform("android30.0")]
    private static void OpenWifi(CodeContent content)
    {
        var network = new Android.Net.Wifi.WifiNetworkSuggestion.Builder().SetSsid(content.Title);
        if (content.Copy is { } password)
        {
            if (content.Fields.Any(f => f is { Name: "Segurança", Value: "SAE" })) network.SetWpa3Passphrase(password);
            else network.SetWpa2Passphrase(password);
        }
        if (content.Fields.Any(f => f.Name == "Visibilidade")) network.SetIsHiddenSsid(true);
        var intent = new Android.Content.Intent(Android.Provider.Settings.ActionWifiAddNetworks);
        intent.PutParcelableArrayListExtra(Android.Provider.Settings.ExtraWifiNetworkList, [network.Build()]);
        Platform.CurrentActivity!.StartActivity(intent);
    }
#endif
}
// /snippet:control.codeactions
