namespace UrlShortenerApi.Models;

/// <summary>
/// Domain entity for a shortened URL. Mutable click counter is updated
/// atomically so concurrent redirects don't lose increments.
/// </summary>
public sealed class ShortUrlEntry
{
    private long _clicks;

    public required string Code { get; init; }
    public required string OriginalUrl { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public bool IsCustomAlias { get; init; }

    public long Clicks => Interlocked.Read(ref _clicks);

    public bool IsExpired => ExpiresAt is not null && ExpiresAt.Value <= DateTimeOffset.UtcNow;

    public void RegisterClick() => Interlocked.Increment(ref _clicks);

    /// <summary>
    /// Sets the click count directly. Intended only for rehydrating state from
    /// persisted storage at startup, before the entry is visible to other threads.
    /// </summary>
    internal void RestoreClicks(long clicks) => Interlocked.Exchange(ref _clicks, clicks);
}
