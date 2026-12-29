using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ComponentVault.Lib.Showcase.ScreenStates;

// snippet:screenstate.nuget
/// <param name="Downloads">Total, somando todas as versões.</param>
public sealed record Package(string Name, string Version, string Description, long Downloads)
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public string DownloadsText => Downloads switch
    {
        >= 1_000_000_000 => string.Create(Brazil, $"{Downloads / 1e9:0.#} bi de downloads"),
        >= 1_000_000 => string.Create(Brazil, $"{Downloads / 1e6:0.#} mi de downloads"),
        >= 1_000 => string.Create(Brazil, $"{Downloads / 1e3:0} mil downloads"),
        1 => "1 download",
        _ => $"{Downloads} downloads",
    };
}

/// <summary>
/// A busca de pacotes do NuGet: uma API de verdade, pública e sem chave. O endereço da busca vem do índice, como o
/// NuGet pede, porque pode mudar.
/// </summary>
public sealed class NugetSearch(HttpClient http)
{
    public const string Index = "https://api.nuget.org/v3/index.json";
    public const int Count = 6;

    private string? _address;

    public async Task<IReadOnlyList<Package>> FindAsync(string words, CancellationToken token)
    {
        if (_address is null)
        {
            using var index = await ReadAsync(Index, token);
            _address = index.RootElement.GetProperty("resources").EnumerateArray()
                .First(r => r.GetProperty("@type").GetString() == "SearchQueryService").GetProperty("@id").GetString();
        }

        using var answer = await ReadAsync($"{_address}?q={Uri.EscapeDataString(words)}&take={Count}", token);
        return [.. answer.RootElement.GetProperty("data").EnumerateArray().Select(Read)];
    }

    // Sem o EnsureSuccessStatusCode, um erro 500 viraria um erro de leitura. Com ele, a tela sabe que o servidor respondeu.
    private async Task<JsonDocument> ReadAsync(string address, CancellationToken token)
    {
        using var response = await http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        return await JsonDocument.ParseAsync(stream, cancellationToken: token);
    }

    // Lido campo a campo: a resposta traz dezenas deles, e nenhum além do nome e da versão é certo.
    private static Package Read(JsonElement item) => new(
        item.GetProperty("id").GetString()!,
        item.GetProperty("version").GetString()!,
        item.TryGetProperty("description", out var text) ? string.Join(' ', (text.GetString() ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) : "",
        item.TryGetProperty("totalDownloads", out var total) ? total.GetInt64() : 0);
}

/// <summary>Busca enquanto se digita: espera a pessoa parar, e cada busca nova cancela a anterior.</summary>
public partial class PackageScreen : ScreenLoader<Package>
{
    public const int MinLetters = 2;

    /// <summary>Pausa na digitação que vale como "terminei".</summary>
    public static readonly TimeSpan Pause = TimeSpan.FromSeconds(0.4);

    private readonly Request _request;
    private readonly TimeProvider _clock;
    private CancellationTokenSource? _typing;

    public PackageScreen(Func<string, CancellationToken, Task<IReadOnlyList<Package>>> find, TimeProvider clock) : this(new Request(find), clock) { }

    private PackageScreen(Request request, TimeProvider clock) : base(request.RunAsync, clock) => (_request, _clock) = (request, clock);

    [ObservableProperty]
    public partial string Words { get; set; } = "";

    partial void OnWordsChanged(string value)
    {
        _typing?.Cancel();
        var words = value.Trim();
        if (words.Length < MinLetters)
        {
            Reset();
            return;
        }

        _typing = new CancellationTokenSource();
        _ = SearchSoonAsync(words, _typing.Token);
    }

    private async Task SearchSoonAsync(string words, CancellationToken token)
    {
        try
        {
            await Task.Delay(Pause, _clock, token);
        }
        catch (OperationCanceledException)
        {
            return; // veio outra letra
        }

        if (words == _request.Words && State == ScreenState.Ready) return; // apagou e escreveu o mesmo: já está na tela
        _request.Words = words;
        await LoadAsync();
    }

    private sealed class Request(Func<string, CancellationToken, Task<IReadOnlyList<Package>>> find)
    {
        public string Words { get; set; } = "";

        public Task<IReadOnlyList<Package>> RunAsync(CancellationToken token) => find(Words, token);
    }
}
// /snippet:screenstate.nuget
