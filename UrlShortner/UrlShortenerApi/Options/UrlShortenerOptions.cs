namespace UrlShortenerApi.Options;

public sealed class UrlShortenerOptions
{
    public const string SectionName = "UrlShortener";

    /// <summary>Public base URL used to build the full short link, e.g. https://short.example.com</summary>
    public string BaseUrl { get; set; } = "https://localhost:5001";

    /// <summary>Length of auto-generated codes (not custom aliases).</summary>
    public int CodeLength { get; set; } = 7;

    /// <summary>How many times to retry generation on a collision before giving up.</summary>
    public int MaxGenerationAttempts { get; set; } = 5;

    /// <summary>Path to the JSON snapshot file used for durability across restarts.</summary>
    public string PersistenceFilePath { get; set; } = "data/urls.json";

    /// <summary>How often the background service flushes state to disk.</summary>
    public int PersistIntervalSeconds { get; set; } = 15;
}
