using ComponentVault.Core.Abstractions;
using SQLite;

namespace ComponentVault.Core.Services.Storage;

/// <summary>
/// O banco do app: um arquivo e uma conexão só, para quem guarda uma coisa não esperar por quem guarda outra.
/// Abre na primeira leitura ou gravação, fora do caminho de abertura da tela (ADR-003), já na versão deste app.
/// </summary>
public sealed class AppDatabase : IAsyncDisposable
{
    public const string FileName = "componentvault.db3";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IAppPaths _paths;
    private readonly IReadOnlyList<Action<SQLiteConnection>> _steps;
    private SQLiteAsyncConnection? _connection;

    public AppDatabase(IAppPaths paths) : this(paths, DatabaseSteps.All)
    {
    }

    internal AppDatabase(IAppPaths paths, IReadOnlyList<Action<SQLiteConnection>> steps)
    {
        _paths = paths;
        _steps = steps;
    }

    /// <summary>A conexão, com as tabelas prontas.</summary>
    internal async Task<SQLiteAsyncConnection> ConnectAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return _connection ??= await OpenAsync(Path.Combine(_paths.AppDataDirectory, FileName)).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    // FullMutex é o que o sqlite-net recomenda para uma conexão só. Com o WAL, gravar não segura quem lê, e cada
    // gravação vai para o fim de um arquivo em vez de reescrever o banco: dispensa esperar o disco a cada estrela.
    private async Task<SQLiteAsyncConnection> OpenAsync(string path)
    {
        var connection = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex);
        try
        {
            await connection.EnableWriteAheadLoggingAsync().ConfigureAwait(false);
            await connection.ExecuteAsync("PRAGMA synchronous = NORMAL").ConfigureAwait(false);
            await UpgradeAsync(connection).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            // Fecha para a próxima tentativa começar do zero, e não com uma conexão pela metade.
            await connection.CloseAsync().ConfigureAwait(false);
            throw;
        }
    }

    // O SQLite guarda um número para o app usar como quiser: aqui, quantos passos o banco já deu. Se ele for maior
    // que os passos daqui, o banco é de um app mais novo (quem voltou a um zip antigo do Windows): fica como está.
    private async Task UpgradeAsync(SQLiteAsyncConnection connection)
    {
        var version = await connection.ExecuteScalarAsync<int>("PRAGMA user_version").ConfigureAwait(false);
        for (; version < _steps.Count; version++)
        {
            var (step, next) = (_steps[version], version + 1);
            // A mudança e o número novo entram juntos: se algo falhar no meio, o banco volta ao que era.
            await connection.RunInTransactionAsync(db =>
            {
                step(db);
                db.Execute($"PRAGMA user_version = {next}");
            }).ConfigureAwait(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.CloseAsync().ConfigureAwait(false);
        _gate.Dispose();
    }
}
