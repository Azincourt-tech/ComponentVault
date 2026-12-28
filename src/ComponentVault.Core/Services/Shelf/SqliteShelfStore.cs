using ComponentVault.Core.Services.Storage;
using SQLite;

namespace ComponentVault.Core.Services.Shelf;

/// <summary>O que se sabe de um componente: se é favorito e desde quando, e a última vez que foi visto.</summary>
public sealed record ShelfItem(string Id, DateTimeOffset? FavoritedAt = null, DateTimeOffset? SeenAt = null, string? VariantId = null)
{
    public bool IsEmpty => FavoritedAt is null && SeenAt is null;
}

public interface IShelfStore
{
    Task<IReadOnlyList<ShelfItem>> LoadAsync();

    /// <summary>Grava todos ou nenhum. Um item vazio sai do banco.</summary>
    Task SaveAsync(IReadOnlyCollection<ShelfItem> items);
}

public sealed class SqliteShelfStore(AppDatabase database) : IShelfStore
{
    public async Task<IReadOnlyList<ShelfItem>> LoadAsync()
    {
        var db = await database.ForAsync<ShelfRow>().ConfigureAwait(false);
        var rows = await db.Table<ShelfRow>().ToListAsync().ConfigureAwait(false);
        return [.. rows.Select(r => new ShelfItem(r.Id, Time(r.FavoritedAt), Time(r.SeenAt), r.VariantId))];

        static DateTimeOffset? Time(long? ms) => ms is { } value ? DateTimeOffset.FromUnixTimeMilliseconds(value) : null;
    }

    public async Task SaveAsync(IReadOnlyCollection<ShelfItem> items)
    {
        var db = await database.ForAsync<ShelfRow>().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var item in items)
            {
                if (item.IsEmpty) connection.Delete<ShelfRow>(item.Id);
                else connection.InsertOrReplace(new ShelfRow
                {
                    Id = item.Id,
                    FavoritedAt = item.FavoritedAt?.ToUnixTimeMilliseconds(),
                    SeenAt = item.SeenAt?.ToUnixTimeMilliseconds(),
                    VariantId = item.VariantId,
                });
            }
        }).ConfigureAwait(false);
    }

    [Table("shelf")]
    internal sealed class ShelfRow
    {
        [PrimaryKey]
        [Column("id")]
        public string Id { get; set; } = string.Empty;

        [Column("favorited_at")]
        public long? FavoritedAt { get; set; }

        [Column("seen_at")]
        public long? SeenAt { get; set; }

        [Column("variant")]
        public string? VariantId { get; set; }
    }
}
