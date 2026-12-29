using ComponentVault.Core.Services.Preferences;
using ComponentVault.Core.Services.Shelf;
using ComponentVault.Core.Services.Storage;
using ComponentVault.Tests.Fakes;
using SQLite;

namespace ComponentVault.Tests.Services;

/// <summary>A versão do banco: quem atualiza o app não perde o que guardou.</summary>
public class DatabaseTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private string DbPath => Path.Combine(_temp.AppDataDirectory, AppDatabase.FileName);

    private T Read<T>(Func<SQLiteConnection, T> read)
    {
        using var db = new SQLiteConnection(DbPath);
        return read(db);
    }

    private int Version => Read(db => db.ExecuteScalar<int>("PRAGMA user_version"));

    [Fact]
    public async Task Banco_novo_nasce_na_ultima_versao_com_as_colunas_que_as_classes_leem()
    {
        await using (var database = new AppDatabase(_temp)) await database.ConnectAsync();

        Assert.Equal(DatabaseSteps.All.Count, Version);
        // Coluna nova numa classe sem um passo novo cai aqui.
        foreach (var row in new[] { typeof(SqlitePreferenceStore.PreferenceRow), typeof(SqliteShelfStore.ShelfRow) })
        {
            var (expected, actual) = Read(db =>
            {
                var map = db.GetMapping(row);
                return (map.Columns.Select(c => c.Name).Order().ToArray(), db.GetTableInfo(map.TableName).Select(c => c.Name).Order().ToArray());
            });
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public async Task Banco_de_antes_de_haver_versao_guarda_o_que_tinha()
    {
        // Como o app criava as tabelas até a 0.1.0: pelas classes, sem número de versão.
        Read(db =>
        {
            db.CreateTable<SqlitePreferenceStore.PreferenceRow>();
            db.CreateTable<SqliteShelfStore.ShelfRow>();
            db.Insert(new SqlitePreferenceStore.PreferenceRow { Key = "theme", Value = "Glass" });
            return db.Insert(new SqliteShelfStore.ShelfRow { Id = "button", FavoritedAt = 1, SeenAt = 2, VariantId = "button.custom" });
        });
        Assert.Equal(0, Version);

        await using (var database = new AppDatabase(_temp))
        {
            Assert.Equal("Glass", await new SqlitePreferenceStore(database).GetAsync("theme"));
            var item = Assert.Single(await new SqliteShelfStore(database).LoadAsync());
            Assert.Equal(("button", "button.custom", 1L, 2L), (item.Id, item.VariantId, item.FavoritedAt!.Value.ToUnixTimeMilliseconds(), item.SeenAt!.Value.ToUnixTimeMilliseconds()));
        }
        Assert.Equal(DatabaseSteps.All.Count, Version);
    }

    [Fact]
    public async Task So_os_passos_que_faltam_rodam_em_ordem_e_uma_vez()
    {
        var ran = new List<int>();
        Action<SQLiteConnection> Step(int n) => _ => ran.Add(n);

        await using (var old = new AppDatabase(_temp, [Step(1)])) await old.ConnectAsync();
        await using (var current = new AppDatabase(_temp, [Step(1), Step(2), Step(3)]))
        {
            await current.ConnectAsync();
            await current.ConnectAsync();
        }
        await using (var again = new AppDatabase(_temp, [Step(1), Step(2), Step(3)])) await again.ConnectAsync();

        Assert.Equal([1, 2, 3], ran);
        Assert.Equal(3, Version);
    }

    [Fact]
    public async Task Passo_que_falha_nao_deixa_o_banco_pela_metade_e_a_proxima_tentativa_vale()
    {
        await using (var database = new AppDatabase(_temp)) await new SqlitePreferenceStore(database).SetAsync("theme", "Dark");
        var broken = true;
        void Risky(SQLiteConnection db)
        {
            db.Execute("""update "preferences" set "value" = 'mexido'""");
            if (broken) throw new InvalidOperationException("no meio");
        }

        await using var next = new AppDatabase(_temp, [.. DatabaseSteps.All, Risky]);
        await Assert.ThrowsAsync<InvalidOperationException>(next.ConnectAsync);
        Assert.Equal(DatabaseSteps.All.Count, Version);
        Assert.Equal("Dark", Read(db => db.ExecuteScalar<string>("""select "value" from "preferences" """)));

        broken = false;
        Assert.Equal("mexido", await new SqlitePreferenceStore(next).GetAsync("theme"));
    }

    [Fact]
    public async Task Banco_de_um_app_mais_novo_fica_como_esta()
    {
        await using (var newer = new AppDatabase(_temp, [.. DatabaseSteps.All, db => db.Execute("""alter table "shelf" add column "note" varchar""")]))
            await new SqliteShelfStore(newer).SaveAsync([new ShelfItem("button", DateTimeOffset.UnixEpoch)]);
        var version = Version;

        await using (var older = new AppDatabase(_temp)) Assert.Equal("button", Assert.Single(await new SqliteShelfStore(older).LoadAsync()).Id);

        Assert.Equal(version, Version);
    }
}
