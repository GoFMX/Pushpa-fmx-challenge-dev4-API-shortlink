using System.ComponentModel.DataAnnotations;

namespace UrlShortenerApi.Models;

// Note: these DataAnnotations document intent but are NOT automatically enforced -
// minimal APIs in .NET 8 don't run DataAnnotations validation out of the box.
// The real, authoritative validation happens in UrlShortenerService (URL well-formedness,
// alias format/uniqueness, expiry range), which is what actually protects the API.
public sealed class ShortenRequestDto
{
    [Required]
    public string Url { get; init; } = string.Empty;

    /// <summary>Optional caller-supplied alias, e.g. "my-brand". 3-32 chars, [a-zA-Z0-9-_].</summary>
    public string? CustomAlias { get; init; }

    /// <summary>Optional TTL in days. Null = never expires.</summary>
    [Range(1, 3650)]
    public int? ExpiresInDays { get; init; }
}

public sealed record ShortenResponseDto(
    string Code,
    string ShortUrl,
    string OriginalUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt);

public sealed record UrlStatsDto(
    string Code,
    string OriginalUrl,
    long Clicks,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsExpired);

public sealed record ApiErrorDto(string Error, string Detail);
