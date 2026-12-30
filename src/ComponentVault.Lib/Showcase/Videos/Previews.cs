using System.Text.RegularExpressions;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Theming;
using Microsoft.Maui.Controls.Shapes;

namespace ComponentVault.Lib.Showcase.Videos;

/// <summary>Moldura em 16:9 pela largura, para os três previews de vídeo.</summary>
internal static class VideoFrames
{
    public static void Fit(Border frame)
    {
        var height = Math.Round(frame.Width * 9 / 16);
        if (frame.Width > 0 && Math.Abs(frame.HeightRequest - height) > 1) frame.HeightRequest = height;
    }
}

[ShowcasePreview("video.base")]
public partial class VideoBasePreview : ContentView
{
    public VideoBasePreview()
    {
        InitializeComponent();
        SoundOff.WhenAway(this, Player.Pause); // saiu da tela (ou uma modal cobriu) ou do app: pausa e guarda a posição
    }

    private void OnFrameSizeChanged(object? sender, EventArgs e) => VideoFrames.Fit(VideoFrame);
}

[ShowcasePreview("video.styled")]
public partial class VideoStyledPreview : ContentView
{
    public VideoStyledPreview()
    {
        InitializeComponent();
        SoundOff.WhenAway(this, Player.Pause);
    }

    private void OnFrameSizeChanged(object? sender, EventArgs e) => VideoFrames.Fit(VideoFrame);
}

// snippet:video.custom.link
/// <summary>O que um link é: vídeo direto (toca no MediaElement) ou página do YouTube/Vimeo (player embutido).</summary>
public sealed record VideoLink(VideoLinkKind Kind, string Address)
{
    private static readonly Regex YouTube = new(
        @"(?:youtu\.be/|youtube\.com/(?:watch\?(?:.*&)?v=|shorts/|embed/|live/))([A-Za-z0-9_-]{11})", RegexOptions.IgnoreCase);

    private static readonly Regex Vimeo = new(@"vimeo\.com/(?:video/)?(\d+)", RegexOptions.IgnoreCase);

    public static VideoLink? Parse(string? text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (!text.Contains("://")) text = $"https://{text}"; // "youtu.be/..." também vale
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;

        // Só o identificador do vídeo: parâmetros de rastreio do compartilhamento (?si=...) ficam de fora.
        if (YouTube.Match(uri.ToString()) is { Success: true } yt)
            return new(VideoLinkKind.Embedded, $"https://www.youtube-nocookie.com/embed/{yt.Groups[1].Value}?playsinline=1&rel=0");
        if (Vimeo.Match(uri.ToString()) is { Success: true } vm)
            return new(VideoLinkKind.Embedded, $"https://player.vimeo.com/video/{vm.Groups[1].Value}?dnt=1");

        var extension = System.IO.Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
        return extension is ".mp4" or ".m4v" or ".mov" or ".webm" or ".m3u8" or ".mpd"
            ? new(VideoLinkKind.Direct, uri.ToString())
            : null;
    }
}

public enum VideoLinkKind { Direct, Embedded }
// /snippet:video.custom.link

[ShowcasePreview("video.custom")]
public partial class VideoCustomPreview : ContentView
{
    private const string Credit = "Big Buck Bunny © Blender Foundation · CC BY 3.0";
    private readonly List<(Border Chip, Label Text, string Key)> _chips = [];
    private WebViewSource? _embedded;
    private int _upload; // envio em curso: trocar de origem invalida o anterior

    public VideoCustomPreview()
    {
        InitializeComponent();
        LinkEntry.Text = "youtu.be/UqdOZmMQfSk";
        foreach (var (key, title) in new[] { ("app", "Do app"), ("device", "Do aparelho"), ("link", "Link") }) AddChip(key, title);
        SoundOff.WhenAway(this, Player.Pause);
        // Saiu da tela: descarrega o player embutido (senão o YouTube seguia tocando); na volta, o link aberto carrega
        // de novo. Fora do app, ele se cala sozinho.
        Unloaded += (_, _) =>
        {
            _embedded = Embed.Source;
            if (Embed.IsVisible) Embed.Source = null;
        };
        Loaded += (_, _) =>
        {
            if (Embed.IsVisible && Embed.Source is null && _embedded is not null) Embed.Source = _embedded;
        };
        Choose("app");
    }

    private void OnFrameSizeChanged(object? sender, EventArgs e) => VideoFrames.Fit(VideoFrame);

    private void AddChip(string key, string title)
    {
        var text = new Label { Text = title, FontFamily = "JakartaMedium", FontSize = 14, VerticalOptions = LayoutOptions.Center };
        var chip = new Border { Style = (Style)Resources["SourceChip"], Content = text };
        chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Choose(key)) });
        Motion.SetPress(chip, true);
        SemanticProperties.SetDescription(chip, $"Origem: {title}");
        Accessible.SetRole(chip, TouchRole.Choice);
        _chips.Add((chip, text, key));
        Sources.Add(chip);
    }

    // snippet:video.custom.code
    private void Choose(string key)
    {
        foreach (var (chip, text, chipKey) in _chips)
        {
            var on = chipKey == key;
            chip.SetThemeColor(BackgroundColorProperty, on ? "Accent" : "SurfaceAlt");
            Accessible.SetIsOn(chip, on);
            text.SetThemeColor(Label.TextColorProperty, on ? "OnAccent" : "Ink");
        }

        Player.Stop();
        _upload++;
        Uploading.IsVisible = false;
        LinkRow.IsVisible = key == "link";
        PickPrompt.IsVisible = key == "device";
        switch (key)
        {
            case "app":
                ShowPlayer(MediaSource.FromResource("clipe_big_buck_bunny.mp4"), Credit);
                break;
            case "device":
                ShowNothing("Escolha um vídeo do aparelho para enviar e assistir.");
                break;
            case "link":
                OnOpenLink(this, EventArgs.Empty);
                break;
        }
    }

    // Do aparelho: escolhe, "envia" (o anel enche) e toca o próprio arquivo escolhido.
    private async void OnPickVideo(object? sender, EventArgs e)
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Vídeo para enviar", FileTypes = FilePickerFileType.Videos });
        if (file is null) return;

        var upload = ++_upload;
        PickPrompt.IsVisible = false;
        Uploading.IsVisible = true;
        for (var p = 0; p <= 100; p += 4)
        {
            if (upload != _upload) return; // trocou de origem no meio: o envio para
            UploadRing.Progress = p / 100.0;
            UploadLabel.Text = $"Enviando {file.FileName} · {p}%";
            await Task.Delay(45);
        }
        if (upload != _upload) return;
        Uploading.IsVisible = false;
        ShowPlayer(MediaSource.FromFile(file.FullPath), $"{file.FileName} · enviado e pronto para assistir");
        Player.Play();
    }

    // Link: vídeo direto toca aqui; YouTube e Vimeo abrem o player oficial embutido.
    private void OnOpenLink(object? sender, EventArgs e)
    {
        switch (VideoLink.Parse(LinkEntry.Text))
        {
            case { Kind: VideoLinkKind.Direct } link:
                ShowPlayer(MediaSource.FromUri(link.Address), "Vídeo do link, com os controles do design system");
                break;
            case { Kind: VideoLinkKind.Embedded } link:
                ShowEmbed(link.Address);
                break;
            default:
                LinkEntry.State = FieldState.Error;
                ShowNothing("Esse link não é um vídeo: use YouTube, Vimeo ou um endereço que termine em .mp4.");
                break;
        }
    }

    private void OnLinkChanged(object? sender, TextChangedEventArgs e) => LinkEntry.State = FieldState.Normal;

    private void ShowPlayer(MediaSource source, string status)
    {
        Embed.IsVisible = false;
        Embed.Source = null;
        Player.IsVisible = PlayerControls.IsVisible = true;
        Player.Source = source;
        StatusLabel.Text = status;
    }

    // O player embutido vem numa página com endereço de origem próprio: sem origem, o YouTube recusa
    // tocar fora do site (erro de configuração do player).
    private void ShowEmbed(string address)
    {
        Player.IsVisible = PlayerControls.IsVisible = false;
        Player.Source = null;
        Embed.IsVisible = true;
        Embed.Source = new HtmlWebViewSource
        {
            BaseUrl = "https://componentvault.app/",
            Html = $$"""
                <!DOCTYPE html><html><head><meta name="viewport" content="width=device-width,initial-scale=1">
                <style>html,body{margin:0;height:100%;background:#000}iframe{border:0;width:100%;height:100%}</style></head>
                <body><iframe src="{{address}}" allow="autoplay; encrypted-media; picture-in-picture; fullscreen"
                referrerpolicy="strict-origin-when-cross-origin" allowfullscreen></iframe></body></html>
                """,
        };
        StatusLabel.Text = address.Contains("vimeo") ? "Player oficial do Vimeo, embutido" : "Player oficial do YouTube, embutido (modo de privacidade)";
    }

    private void ShowNothing(string status)
    {
        Embed.IsVisible = false;
        Embed.Source = null;
        Player.Source = null;
        Player.IsVisible = PlayerControls.IsVisible = false;
        StatusLabel.Text = status;
    }

    private void OnMediaFailed(object? sender, MediaFailedEventArgs e) =>
        Dispatcher.Dispatch(() => StatusLabel.Text = $"Não deu para tocar este vídeo: {e.ErrorMessage}");
    // /snippet:video.custom.code
}
