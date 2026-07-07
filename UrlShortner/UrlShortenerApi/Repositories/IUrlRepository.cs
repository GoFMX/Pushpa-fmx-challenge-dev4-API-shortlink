using UrlShortenerApi.Models;

namespace UrlShortenerApi.Repositories;

public interface IUrlRepository
{
    /// <summary>Attempts to insert a new entry. Returns false if the code already exists.</summary>
    bool TryAdd(ShortUrlEntry entry);

    bool TryGet(string code, out ShortUrlEntry? entry);

    bool ContainsCode(string code);

    bool Remove(string code);

    IReadOnlyCollection<ShortUrlEntry> GetAll();
}
