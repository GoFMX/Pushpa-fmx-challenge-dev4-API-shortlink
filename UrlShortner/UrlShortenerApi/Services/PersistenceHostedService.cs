using System.Text.Json;
using Microsoft.Extensions.Options;
using UrlShortenerApi.Models;
using UrlShortenerApi.Options;
using UrlShortenerApi.Repositories;

namespace UrlShortenerApi.Services;

/// <summary>
/// Provides just-enough durability without a database dependency: on startup it
/// rehydrates the in-memory repository from a JSON snapshot on disk, then flushes
/// the current state back to disk on a timer and on graceful shutdown.
///
/// This is intentionally simple (last-writer-wins, single-file snapshot). For a
/// multi-instance deployment, swap IUrlRepository for a real database/cache
/// (e.g. Postgres, Redis) and this service becomes unnecessary.
/// </summary>
public sealed class PersistenceHostedService(
    InMemoryUrlRepository repository,
    IOptions<UrlShortenerOptions> options,
    IHostApplicationLifetime lifetime,
    ILogger<PersistenceHostedService> logger) : BackgroundService
{
    private readonly UrlShortenerOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.PersistIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        // Ensure we flush on graceful shutdown too, not just on the timer tick.
        using var registration = lifetime.ApplicationStopping.Register(() => SaveAsync(CancellationToken.None).GetAwaiter().GetResult());

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SaveAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected on shutdown.
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var path = _options.PersistenceFilePath;
        if (!File.Exists(path))
        {
            logger.LogInformation("No persistence file found at {Path}; starting with an empty store.", path);
            return;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var persisted = await JsonSerializer.DeserializeAsync<List<PersistedEntry>>(stream, JsonOptions, cancellationToken)
                             ?? [];

            var entries = persisted.Select(p =>
            {
                var entry = new ShortUrlEntry
                {
                    Code = p.Code,
                    OriginalUrl = p.OriginalUrl,
                    CreatedAt = p.CreatedAt,
                    ExpiresAt = p.ExpiresAt,
                    IsCustomAlias = p.IsCustomAlias
                };
                entry.RestoreClicks(p.Clicks);
                return entry;
            });

            repository.Restore(entries);
            logger.LogInformation("Restored {Count} short URLs from {Path}.", persisted.Count, path);
        }
        catch (Exception ex)
        {
            // A corrupt/unreadable snapshot shouldn't prevent the API from starting.
            logger.LogError(ex, "Failed to load persistence file at {Path}; starting with an empty store.", path);
        }
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var path = _options.PersistenceFilePath;
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var snapshot = repository.GetAll()
                .Select(e => new PersistedEntry(e.Code, e.OriginalUrl, e.CreatedAt, e.ExpiresAt, e.IsCustomAlias, e.Clicks))
                .ToList();

            // Write to a temp file then move, so a crash mid-write can't corrupt the snapshot.
            var tempPath = path + ".tmp";
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions, cancellationToken);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to persist short URL state to {Path}.", path);
        }
    }
}
