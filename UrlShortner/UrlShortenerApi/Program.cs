using Microsoft.AspNetCore.RateLimiting;
using UrlShortenerApi.Endpoints;
using UrlShortenerApi.Middleware;
using UrlShortenerApi.Options;
using UrlShortenerApi.Repositories;
using UrlShortenerApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---- Configuration ----
builder.Services.Configure<UrlShortenerOptions>(
    builder.Configuration.GetSection(UrlShortenerOptions.SectionName));

// ---- Dependency injection ----
// Repository is registered both as the concrete type (needed by the persistence
// service to call Restore(), which is intentionally not on the public interface)
// and as IUrlRepository (used by everything else). Both resolve to the same
// singleton instance.
builder.Services.AddSingleton<InMemoryUrlRepository>();
builder.Services.AddSingleton<IUrlRepository>(sp => sp.GetRequiredService<InMemoryUrlRepository>());
builder.Services.AddSingleton<IShortCodeGenerator, Base62ShortCodeGenerator>();
builder.Services.AddSingleton<IUrlShortenerService, UrlShortenerService>();
builder.Services.AddHostedService<PersistenceHostedService>();

// ---- Rate limiting (built into ASP.NET Core, no extra package needed) ----
builder.Services.AddRateLimiter(rateLimiterOptions =>
{
    rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    rateLimiterOptions.AddFixedWindowLimiter("shorten", opts =>
    {
        opts.PermitLimit = 20;
        opts.Window = TimeSpan.FromMinutes(1);
        opts.QueueLimit = 0;
    });

    rateLimiterOptions.AddFixedWindowLimiter("redirect", opts =>
    {
        opts.PermitLimit = 200;
        opts.Window = TimeSpan.FromMinutes(1);
        opts.QueueLimit = 0;
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseRateLimiter();

app.MapUrlShortenerEndpoints();

app.Run();

// Exposed for WebApplicationFactory-based integration tests.
public partial class Program
{
}
