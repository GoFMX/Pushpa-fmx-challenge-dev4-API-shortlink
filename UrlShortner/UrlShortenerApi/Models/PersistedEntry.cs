namespace UrlShortenerApi.Models;

/// <summary>
/// Plain serializable shape for disk persistence. ShortUrlEntry itself is kept
/// immutable-by-design (init-only + private click counter), so we map to/from
/// this record rather than serializing the domain type directly.
/// </summary>
public sealed record PersistedEntry(
    string Code,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsCustomAlias,
    long Clicks);
