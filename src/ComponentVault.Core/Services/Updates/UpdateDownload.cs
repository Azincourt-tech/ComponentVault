using System.Security.Cryptography;

namespace ComponentVault.Core.Services.Updates;

/// <summary>
/// Baixa um arquivo do Release aos poucos. Ele se chama ".part" até o SHA-256 bater com o publicado: um arquivo com o
/// nome final está sempre inteiro e conferido.
/// </summary>
public sealed class UpdateDownload : IAsyncDisposable
{
    /// <summary>De quanto em quanto tempo a tela fica sabendo.</summary>
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(100);

    /// <summary>Sem nenhum byte por este tempo, a conexão caiu.</summary>
    public static readonly TimeSpan Stall = TimeSpan.FromSeconds(30);

    private readonly ReleaseFile _file;
    private readonly string _path;
    private readonly string _sum;
    private readonly TimeProvider _clock;
    private readonly HttpResponseMessage _response;
    private readonly Stream _source;
    private readonly FileStream _target;
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private readonly byte[] _buffer = new byte[128 * 1024];

    private UpdateDownload(ReleaseFile file, string path, string sum, TimeProvider clock, HttpResponseMessage response, Stream source, FileStream target) =>
        (_file, _path, _sum, _clock, _response, _source, _target) = (file, path, sum, clock, response, source, target);

    public long Received { get; private set; }

    public static async Task<UpdateDownload> StartAsync(UpdateFeed feed, AppRelease release, ReleaseFile file, string path, TimeProvider clock, CancellationToken token)
    {
        var sum = await feed.ReadSumAsync(release, file, token).ConfigureAwait(false);
        var response = await feed.OpenAsync(file, token).ConfigureAwait(false);
        try
        {
            var source = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            return new UpdateDownload(file, path, sum, clock, response, source, Create(path));
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>Baixa por um instante e volta, para a tela mostrar quanto já veio. Falso quando acabou.</summary>
    public async Task<bool> ContinueAsync(CancellationToken token)
    {
        var start = _clock.GetTimestamp();
        do
        {
            var count = await ReadAsync(token).ConfigureAwait(false);
            if (count == 0) return false;
            Received += count;
            if (Received > _file.Size) throw new UpdateException(UpdateTrouble.Damaged);
            _hash.AppendData(_buffer, 0, count);
            await WriteAsync(count, token).ConfigureAwait(false);
        }
        while (_clock.GetElapsedTime(start) < Step);
        return true;
    }

    /// <summary>Confere e dá o nome final.</summary>
    public async Task FinishAsync()
    {
        if (Received < _file.Size) throw new UpdateException(UpdateTrouble.Offline);
        if (!string.Equals(Convert.ToHexString(_hash.GetHashAndReset()), _sum, StringComparison.OrdinalIgnoreCase)) throw new UpdateException(UpdateTrouble.Damaged);
        try
        {
            await _target.DisposeAsync().ConfigureAwait(false);
            File.Move(_target.Name, _path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException(UpdateTrouble.Disk, error);
        }
    }

    /// <summary>O que ficou pela metade não serve: o próximo download começa do zero.</summary>
    public async ValueTask DisposeAsync()
    {
        _hash.Dispose();
        await _source.DisposeAsync().ConfigureAwait(false);
        _response.Dispose();
        try
        {
            await _target.DisposeAsync().ConfigureAwait(false); // com o disco cheio, fechar também falha
            File.Delete(_target.Name);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"[ComponentVault] Atualização, sobra: {error.Message}");
        }
    }

    private async Task<int> ReadAsync(CancellationToken token)
    {
        using var stall = new CancellationTokenSource(Stall, _clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(token, stall.Token);
        try
        {
            return await _source.ReadAsync(_buffer, either.Token).ConfigureAwait(false);
        }
        catch (Exception error) when (UpdateFeed.Understand(error, token) is { } trouble)
        {
            throw new UpdateException(trouble, error);
        }
    }

    private async Task WriteAsync(int count, CancellationToken token)
    {
        try
        {
            await _target.WriteAsync(_buffer.AsMemory(0, count), token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException(UpdateTrouble.Disk, error);
        }
    }

    private static FileStream Create(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            return new FileStream(path + ".part", FileMode.Create, FileAccess.Write, FileShare.None, 1, useAsync: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException(UpdateTrouble.Disk, error);
        }
    }
}
