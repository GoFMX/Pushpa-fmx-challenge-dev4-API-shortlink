using System.Collections.Concurrent;
using UrlShortenerApi.Models;

namespace UrlShortenerApi.Repositories;

/// <summary>
/// In-memory store. Safe for concurrent reads/writes/redirect-click-increments.
/// Durability across restarts is handled separately by PersistenceHostedService,
/// which snapshots/reloads this repository's contents to/from disk.
/// </summary>
public sealed class InMemoryUrlRepository : IUrlRepository
{
    private readonly ConcurrentDictionary<string, ShortUrlEntry> _store = new();

    public bool TryAdd(ShortUrlEntry entry) => _store.TryAdd(entry.Code, entry);

    public bool TryGet(string code, out ShortUrlEntry? entry) => _store.TryGetValue(code, out entry);

    public bool ContainsCode(string code) => _store.ContainsKey(code);

    public bool Remove(string code) => _store.TryRemove(code, out _);

    public IReadOnlyCollection<ShortUrlEntry> GetAll() => _store.Values.ToArray();

    /// <summary>Used only by the persistence layer to rehydrate state at startup.</summary>
    internal void Restore(IEnumerable<ShortUrlEntry> entries)
    {
        foreach (var entry in entries)
        {
            _store.TryAdd(entry.Code, entry);
        }
    }
}
