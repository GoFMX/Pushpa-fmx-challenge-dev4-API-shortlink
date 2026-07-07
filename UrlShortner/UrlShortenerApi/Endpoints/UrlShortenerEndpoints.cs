using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using UrlShortenerApi.Models;
using UrlShortenerApi.Options;
using UrlShortenerApi.Services;

namespace UrlShortenerApi.Endpoints;

public static class UrlShortenerEndpoints
{
    public static void MapUrlShortenerEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("/api/v1").WithTags("UrlShortener");

        api.MapPost("/shorten", (
                [FromBody] ShortenRequestDto request,
                IUrlShortenerService service,
                IOptions<UrlShortenerOptions> options) =>
            {
                var entry = service.Shorten(request);
                var baseUrl = options.Value.BaseUrl.TrimEnd('/');
                var response = new ShortenResponseDto(
                    entry.Code,
                    $"{baseUrl}/{entry.Code}",
                    entry.OriginalUrl,
                    entry.CreatedAt,
                    entry.ExpiresAt);

                return Results.Created($"/api/v1/stats/{entry.Code}", response);
            })
            .WithName("ShortenUrl")
            .WithSummary("Create a new short URL, optionally with a custom alias and/or expiration.")
            .Produces<ShortenResponseDto>(StatusCodes.Status201Created)
            .Produces<ApiErrorDto>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorDto>(StatusCodes.Status409Conflict)
            .RequireRateLimiting("shorten");

        api.MapGet("/stats/{code}", (string code, IUrlShortenerService service) =>
            {
                var stats = service.GetStats(code);
                return Results.Ok(stats);
            })
            .WithName("GetUrlStats")
            .WithSummary("Get click count and metadata for a short code.")
            .Produces<UrlStatsDto>()
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound);

        api.MapDelete("/{code}", (string code, IUrlShortenerService service) =>
            {
                return service.Delete(code) ? Results.NoContent() : Results.NotFound(new ApiErrorDto("not_found", $"No short URL found for code '{code}'."));
            })
            .WithName("DeleteShortUrl")
            .WithSummary("Delete a short URL mapping.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound);

        // Root-level redirect route (this is what makes the "short" URL actually short: /{code}).
        app.MapGet("/{code}", (string code, IUrlShortenerService service) =>
            {
                var entry = service.ResolveAndRegisterClick(code);
                return Results.Redirect(entry.OriginalUrl, permanent: false);
            })
            .WithName("RedirectToOriginalUrl")
            .WithSummary("Redirect to the original URL for a given short code.")
            .Produces(StatusCodes.Status302Found)
            .Produces<ApiErrorDto>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorDto>(StatusCodes.Status410Gone)
            .RequireRateLimiting("redirect");

        app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTimeOffset.UtcNow }))
            .WithName("HealthCheck")
            .ExcludeFromDescription();
    }
}
