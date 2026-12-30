using System.Net;
using System.Text.Json;

namespace ComponentVault.Core.Services.Updates;

public enum UpdateTrouble
{
    None,

    /// <summary>O pedido não chegou ao GitHub, ou a conexão caiu no meio.</summary>
    Offline,

    /// <summary>O GitHub aceita 60 consultas por hora de cada rede, e esta já usou as suas.</summary>
    Limited,

    /// <summary>O GitHub respondeu, mas não com o que se esperava.</summary>
    Server,

    /// <summary>O arquivo não bate com o SHA-256 publicado.</summary>
    Damaged,

    /// <summary>Sem espaço, ou sem permissão para gravar.</summary>
    Disk,

    /// <summary>O sistema não abriu a instalação.</summary>
    NotOpened,

    /// <summary>O aparelho não tem com que abrir a página do Release.</summary>
    NoBrowser,
}

public sealed class UpdateException(UpdateTrouble trouble, Exception? cause = null) : Exception(trouble.ToString(), cause)
{
    public UpdateTrouble Trouble => trouble;
}

/// <summary>
/// Fala com a API pública de Releases do GitHub, sem chave. Não manda nada além do que todo pedido leva: o endereço IP
/// e o nome do app no User-Agent, que o GitHub exige.
/// </summary>
public sealed class UpdateFeed(HttpClient http, Uri address)
{
    /// <summary>Só o último Release publicado: rascunho e versão de teste ficam de fora.</summary>
    public const string Latest = "https://api.github.com/repos/Azincourt-tech/ComponentVault/releases/latest";

    /// <summary>Quanto esperar a resposta. A consulta automática acontece em silêncio, e ninguém percebe a espera.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(15);

    /// <summary>A resposta como veio, para guardar. Nula enquanto não há nenhum Release.</summary>
    public async Task<string?> ReadLatestAsync(CancellationToken token)
    {
        try
        {
            using var response = await SendAsync(address, "application/vnd.github+json", token).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            Check(response);
            return await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
        }
        catch (Exception error) when (Understand(error, token) is { } trouble)
        {
            throw new UpdateException(trouble, error);
        }
    }

    /// <summary>O SHA-256 que o Release publica para o arquivo.</summary>
    public async Task<string> ReadSumAsync(AppRelease release, ReleaseFile file, CancellationToken token)
    {
        if (release.Find(AppRelease.SumsName) is not { } sums) throw new UpdateException(UpdateTrouble.Server);
        try
        {
            using var response = await SendAsync(sums.Address, null, token).ConfigureAwait(false);
            Check(response);
            var text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            // Uma linha por arquivo: "<sha256>  <nome>". O sha256sum põe um asterisco no nome em modo binário.
            foreach (var line in text.Split('\n'))
            {
                if (line.Trim().Split(' ', 2) is [{ Length: 64 } sum, var name] && name.TrimStart(' ', '*') == file.Name) return sum;
            }
            throw new UpdateException(UpdateTrouble.Server);
        }
        catch (Exception error) when (Understand(error, token) is { } trouble)
        {
            throw new UpdateException(trouble, error);
        }
    }

    /// <summary>Só os cabeçalhos: o corpo é lido aos poucos por quem baixa.</summary>
    internal async Task<HttpResponseMessage> OpenAsync(ReleaseFile file, CancellationToken token)
    {
        HttpResponseMessage? response = null;
        try
        {
            response = await SendAsync(file.Address, null, token).ConfigureAwait(false);
            Check(response);
            return response;
        }
        catch (Exception error)
        {
            response?.Dispose();
            if (Understand(error, token) is { } trouble) throw new UpdateException(trouble, error);
            throw;
        }
    }

    // Sem o cabeçalho de versão da API, de propósito: o app fica anos instalado, e uma versão aposentada seria recusada.
    private async Task<HttpResponseMessage> SendAsync(Uri target, string? accept, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, target);
        request.Headers.TryAddWithoutValidation("User-Agent", "ComponentGallery");
        if (accept is not null) request.Headers.TryAddWithoutValidation("Accept", accept);
        return await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
    }

    private static void Check(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests) throw new UpdateException(UpdateTrouble.Limited);
        if (!response.IsSuccessStatusCode) throw new UpdateException(UpdateTrouble.Server);
    }

    /// <summary>Só para o que veio de uma chamada de rede. Nulo quando já se sabe o motivo, ou quando quem cancelou foi a pessoa.</summary>
    internal static UpdateTrouble? Understand(Exception error, CancellationToken token) => error switch
    {
        UpdateException => null,
        OperationCanceledException when token.IsCancellationRequested => null,
        OperationCanceledException or TimeoutException => UpdateTrouble.Offline, // demorou demais
        JsonException => UpdateTrouble.Server, // a página de entrada de um Wi-Fi público, por exemplo
        // A falta de rede vem com um tipo em cada sistema: HttpRequestException, WebException, IOException ou um do Java.
        _ => UpdateTrouble.Offline,
    };
}
