using ComponentVault.Core.Services.Storage;
using SQLite;

namespace ComponentVault.Core.Services.Preferences;

public interface IPreferenceStore
{
    Task<string?> GetAsync(string key);

    Task SetAsync(string key, string value);
}

/// <summary>Preferências chave-valor em SQLite (ADR-003).</summary>
public sealed class SqlitePreferenceStore(AppDatabase database) : IPreferenceStore
{
    public async Task<string?> GetAsync(string key)
    {
        var db = await database.ForAsync<PreferenceRow>().ConfigureAwait(false);
        var row = await db.FindAsync<PreferenceRow>(key).ConfigureAwait(false);
        return row?.Value;
    }

    public async Task SetAsync(string key, string value)
    {
        var db = await database.ForAsync<PreferenceRow>().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(new PreferenceRow { Key = key, Value = value }).ConfigureAwait(false);
    }

    [Table("preferences")]
    internal sealed class PreferenceRow
    {
        [PrimaryKey]
        [Column("key")]
        public string Key { get; set; } = string.Empty;

        [Column("value")]
        public string Value { get; set; } = string.Empty;
    }
}
