using ComponentVault.Core.Abstractions;
using SQLite;

namespace ComponentVault.Core.Services.Storage;

/// <summary>
/// O banco do app: um arquivo e uma conexão só, para quem guarda uma coisa não esperar por quem guarda outra.
/// Abre na primeira leitura ou gravação, fora do caminho de abertura da tela (ADR-003).
/// </summary>
public sealed class AppDatabase(IAppPaths paths) : IAsyncDisposable
{
    public const string FileName = "componentvault.db3";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HashSet<Type> _tables = [];
    private SQLiteAsyncConnection? _connection;

    /// <summary>A conexão, com a tabela de <typeparamref name="TRow"/> já criada.</summary>
    internal async Task<SQLiteAsyncConnection> ForAsync<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)] TRow>()
        where TRow : new()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _connection ??= await OpenAsync(Path.Combine(paths.AppDataDirectory, FileName)).ConfigureAwait(false);
            if (!_tables.Contains(typeof(TRow)))
            {
                await _connection.CreateTableAsync<TRow>().ConfigureAwait(false);
                _tables.Add(typeof(TRow));
            }
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    // FullMutex é o que o sqlite-net recomenda para uma conexão só. Com o WAL, gravar não segura quem lê, e cada
    // gravação vai para o fim de um arquivo em vez de reescrever o banco: dispensa esperar o disco a cada estrela.
    private static async Task<SQLiteAsyncConnection> OpenAsync(string path)
    {
        var connection = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
        await connection.EnableWriteAheadLoggingAsync().ConfigureAwait(false);
        await connection.ExecuteAsync("PRAGMA synchronous = NORMAL").ConfigureAwait(false);
        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.CloseAsync().ConfigureAwait(false);
        _gate.Dispose();
    }
}
