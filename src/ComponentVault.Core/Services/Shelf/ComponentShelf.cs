namespace ComponentVault.Core.Services.Shelf;

/// <summary>Um componente visto: em que nível e quando.</summary>
public sealed record SeenComponent(string Id, string VariantId, DateTimeOffset At);

/// <summary>A estante de quem usa o app: os componentes favoritos e os últimos vistos.</summary>
public interface IComponentShelf
{
    /// <summary>
    /// Mudou algo. Traz o id do componente, ou nulo quando mudou tudo (leitura inicial, histórico limpo).
    /// </summary>
    event EventHandler<string?>? Changed;

    /// <summary>O último marcado vem primeiro.</summary>
    IReadOnlyList<string> Favorites { get; }

    /// <summary>O mais recente vem primeiro, cada componente uma vez só.</summary>
    IReadOnlyList<SeenComponent> Seen { get; }

    bool IsFavorite(string id);

    /// <summary>Lê o que está salvo. Chamado uma vez, na subida do app.</summary>
    Task InitializeAsync();

    Task SetFavoriteAsync(string id, bool favorite);

    /// <summary>Anota que o componente foi aberto, e em que nível.</summary>
    Task MarkSeenAsync(string id, string variantId);

    /// <summary>Esquece os vistos. Os favoritos ficam.</summary>
    Task ClearSeenAsync();
}

/// <summary>
/// Guarda em memória e grava depois: a estrela acende no toque, sem esperar o disco. Se o disco falhar (cheio, por
/// exemplo), a escolha vale até o app fechar, em vez de derrubar a tela.
/// </summary>
public sealed class ComponentShelf(IShelfStore store, TimeProvider time) : IComponentShelf
{
    /// <summary>Quantos vistos ficam guardados.</summary>
    public const int MaxSeen = 30;

    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _writing = new(1, 1);
    private readonly Dictionary<string, ShelfItem> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _toggled = new(StringComparer.OrdinalIgnoreCase);
    private Task? _loading;
    private bool _loaded;
    private bool _clearedBeforeLoading;

    public event EventHandler<string?>? Changed;

    public IReadOnlyList<string> Favorites
    {
        get { lock (_lock) return [.. _items.Values.Where(i => i.FavoritedAt is not null).OrderByDescending(i => i.FavoritedAt).Select(i => i.Id)]; }
    }

    public IReadOnlyList<SeenComponent> Seen
    {
        get { lock (_lock) return [.. _items.Values.Where(i => i.SeenAt is not null).OrderByDescending(i => i.SeenAt).Select(i => new SeenComponent(i.Id, i.VariantId ?? string.Empty, i.SeenAt!.Value))]; }
    }

    public bool IsFavorite(string id)
    {
        lock (_lock) return _items.TryGetValue(id, out var item) && item.FavoritedAt is not null;
    }

    public Task InitializeAsync()
    {
        lock (_lock) return _loading ??= LoadAsync();
    }

    private async Task LoadAsync()
    {
        IReadOnlyList<ShelfItem> saved;
        try
        {
            saved = await Task.Run(store.LoadAsync); // nem o preparo da consulta fica na thread da tela
        }
        catch (Exception error)
        {
            Report(error);
            saved = [];
        }

        lock (_lock)
        {
            // O que a pessoa já fez nesta abertura vale mais que o que estava salvo.
            foreach (var old in saved)
            {
                var now = _items.GetValueOrDefault(old.Id);
                var merged = new ShelfItem(old.Id, _toggled.Contains(old.Id) ? now?.FavoritedAt : old.FavoritedAt, now?.SeenAt, now?.VariantId);
                if (merged.SeenAt is null && !_clearedBeforeLoading) merged = merged with { SeenAt = old.SeenAt, VariantId = old.VariantId };
                _items[old.Id] = merged;
            }
            _loaded = true;
        }
        Changed?.Invoke(this, null);
    }

    public Task SetFavoriteAsync(string id, bool favorite)
    {
        lock (_lock)
        {
            if (IsFavorite(id) == favorite) return Task.CompletedTask;
            if (!_loaded) _toggled.Add(id);
            _items[id] = (_items.GetValueOrDefault(id) ?? new ShelfItem(id)) with { FavoritedAt = favorite ? time.GetUtcNow() : null };
        }
        Changed?.Invoke(this, id);
        return WriteAsync([id]);
    }

    public Task MarkSeenAsync(string id, string variantId)
    {
        List<string> touched = [id];
        lock (_lock)
        {
            _items[id] = (_items.GetValueOrDefault(id) ?? new ShelfItem(id)) with { SeenAt = time.GetUtcNow(), VariantId = variantId };
            foreach (var old in _items.Values.Where(i => i.SeenAt is not null).OrderByDescending(i => i.SeenAt).Skip(MaxSeen).ToArray())
            {
                _items[old.Id] = old with { SeenAt = null, VariantId = null };
                touched.Add(old.Id);
            }
        }
        Changed?.Invoke(this, id);
        return WriteAsync(touched);
    }

    public Task ClearSeenAsync()
    {
        string[] touched;
        lock (_lock)
        {
            _clearedBeforeLoading = !_loaded;
            touched = [.. _items.Values.Where(i => i.SeenAt is not null).Select(i => i.Id)];
            foreach (var id in touched) _items[id] = _items[id] with { SeenAt = null, VariantId = null };
        }
        Changed?.Invoke(this, null);
        return WriteAsync(touched);
    }

    // Grava o estado de agora, e não o de quando foi pedido: dois toques seguidos na estrela terminam no último,
    // mesmo que as gravações se cruzem.
    private async Task WriteAsync(IReadOnlyCollection<string> ids)
    {
        if (ids.Count == 0) return;
        // Antes da leitura, a memória não sabe tudo o que está salvo: gravar já apagaria o resto da linha.
        await InitializeAsync().ConfigureAwait(false);
        await _writing.WaitAsync().ConfigureAwait(false);
        try
        {
            ShelfItem[] rows;
            lock (_lock) rows = [.. ids.Select(id => _items[id])];
            await store.SaveAsync(rows).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            Report(error);
        }
        finally
        {
            _writing.Release();
        }
    }

    private static void Report(Exception error) => System.Diagnostics.Debug.WriteLine($"[ComponentVault] Estante: {error.Message}");
}
