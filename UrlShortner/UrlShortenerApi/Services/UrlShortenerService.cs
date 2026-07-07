using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using UrlShortenerApi.Models;
using UrlShortenerApi.Options;
using UrlShortenerApi.Repositories;

namespace UrlShortenerApi.Services;

public sealed partial class UrlShortenerService(
    IUrlRepository repository,
    IShortCodeGenerator codeGenerator,
    IOptions<UrlShortenerOptions> options,
    ILogger<UrlShortenerService> logger) : IUrlShortenerService
{
    // Routes that would otherwise collide with a short code of the same name.
    private static readonly HashSet<string> ReservedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "api", "health", "healthz", "swagger", "favicon.ico"
    };

    [GeneratedRegex("^[a-zA-Z0-9_-]{3,32}$")]
    private static partial Regex AliasPattern();

    private readonly UrlShortenerOptions _options = options.Value;

    public ShortUrlEntry Shorten(ShortenRequestDto request)
    {
        var originalUrl = ValidateAndNormalizeUrl(request.Url);

        string code;
        var isCustomAlias = !string.IsNullOrWhiteSpace(request.CustomAlias);

        if (isCustomAlias)
        {
            code = ValidateAlias(request.CustomAlias!);
            if (repository.ContainsCode(code))
            {
                throw new AliasConflictException(code);
            }
        }
        else
        {
            code = GenerateUniqueCode();
        }

        var now = DateTimeOffset.UtcNow;
        var entry = new ShortUrlEntry
        {
            Code = code,
            OriginalUrl = originalUrl,
            CreatedAt = now,
            ExpiresAt = request.ExpiresInDays is { } days ? now.AddDays(days) : null,
            IsCustomAlias = isCustomAlias
        };

        // TryAdd guards against a last-instant race on a custom alias between the
        // ContainsCode check above and this insert (two requests for the same alias
        // arriving concurrently). Auto-generated codes retry instead of failing here.
        if (!repository.TryAdd(entry))
        {
            if (isCustomAlias)
            {
                throw new AliasConflictException(code);
            }

            throw new CodeGenerationFailedException();
        }

        logger.LogInformation("Shortened {OriginalUrl} to code {Code}", originalUrl, code);
        return entry;
    }

    public ShortUrlEntry ResolveAndRegisterClick(string code)
    {
        var entry = GetOrThrow(code);

        if (entry.IsExpired)
        {
            throw new ShortUrlExpiredException(code);
        }

        entry.RegisterClick();
        return entry;
    }

    public UrlStatsDto GetStats(string code)
    {
        var entry = GetOrThrow(code);
        return new UrlStatsDto(entry.Code, entry.OriginalUrl, entry.Clicks, entry.CreatedAt, entry.ExpiresAt, entry.IsExpired);
    }

    public bool Delete(string code) => repository.Remove(code);

    private ShortUrlEntry GetOrThrow(string code)
    {
        if (!repository.TryGet(code, out var entry) || entry is null)
        {
            throw new ShortUrlNotFoundException(code);
        }

        return entry;
    }

    private string GenerateUniqueCode()
    {
        for (var attempt = 0; attempt < _options.MaxGenerationAttempts; attempt++)
        {
            var candidate = codeGenerator.Generate(_options.CodeLength);
            if (!ReservedCodes.Contains(candidate) && !repository.ContainsCode(candidate))
            {
                return candidate;
            }
        }

        throw new CodeGenerationFailedException();
    }

    private static string ValidateAndNormalizeUrl(string rawUrl)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            throw new InvalidUrlException("URL must not be empty.");
        }

        if (!Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var uri))
        {
            throw new InvalidUrlException("URL must be a well-formed absolute URI.");
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidUrlException("Only http and https URLs are supported.");
        }

        return uri.ToString();
    }

    private static string ValidateAlias(string alias)
    {
        var trimmed = alias.Trim();

        if (!AliasPattern().IsMatch(trimmed))
        {
            throw new InvalidAliasException(
                "Custom alias must be 3-32 characters and contain only letters, digits, hyphens, or underscores.");
        }

        if (ReservedCodes.Contains(trimmed))
        {
            throw new InvalidAliasException($"'{trimmed}' is a reserved word and cannot be used as an alias.");
        }

        return trimmed;
    }
}
