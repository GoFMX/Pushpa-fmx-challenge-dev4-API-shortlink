using UrlShortenerApi.Models;

namespace UrlShortenerApi.Services;

public interface IUrlShortenerService
{
    ShortUrlEntry Shorten(ShortenRequestDto request);

    /// <summary>Resolves a code to its entry, registering a click. Throws if missing/expired.</summary>
    ShortUrlEntry ResolveAndRegisterClick(string code);

    UrlStatsDto GetStats(string code);

    bool Delete(string code);
}
