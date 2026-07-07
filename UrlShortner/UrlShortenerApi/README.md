# URL Shortener API

A production-style URL shortening service built with **ASP.NET Core 8 Minimal APIs**.

## Features

- `POST /api/v1/shorten` — shorten a URL, with optional custom alias and expiration (in days)
- `GET /{code}` — 302 redirect to the original URL, with click tracking
- `GET /api/v1/stats/{code}` — click count + metadata for a code
- `DELETE /api/v1/{code}` — remove a mapping
- `GET /health` — liveness check
- Collision-safe Base62 code generation (retries on collision)
- Custom alias support with format validation, uniqueness checks, and reserved-word protection
- Optional expiration (`410 Gone` once expired)
- Built-in rate limiting (fixed window: 20 req/min for shorten, 200 req/min for redirects) — no extra package required
- Consistent JSON error responses via global exception-handling middleware
- Thread-safe in-memory store (`ConcurrentDictionary`) with atomic click counters
- Durability without a database: state is periodically snapshotted to a local JSON file and reloaded on startup (see "Persistence" below)

## Architecture

```
Program.cs                     Composition root: DI, middleware pipeline, rate limiting
Endpoints/                     Route definitions (thin — delegate to services)
Services/
  IUrlShortenerService.cs      Business logic contract
  UrlShortenerService.cs       Validation, code generation, expiry rules
  IShortCodeGenerator.cs / Base62ShortCodeGenerator.cs
  DomainExceptions.cs          Typed exceptions -> HTTP status codes
  PersistenceHostedService.cs  Background load/save to disk
Repositories/
  IUrlRepository.cs            Storage abstraction
  InMemoryUrlRepository.cs     ConcurrentDictionary-backed implementation
Models/                        Domain entity + DTOs
Options/                       Strongly-typed configuration
Middleware/                    Global exception handler
```

The repository is behind `IUrlRepository`, so swapping in Postgres/SQL Server (EF Core) or
Redis for multi-instance deployments only requires a new implementation of that interface —
no changes to `UrlShortenerService` or the endpoints.

## Running locally

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
dotnet restore
dotnet run
```

By default it listens on `http://localhost:5000` and `https://localhost:5001` (see
`Properties/launchSettings.json`). Update `UrlShortener:BaseUrl` in `appsettings.json` to
match whatever host/port you actually deploy behind, since that value is used to build the
`shortUrl` field in responses.

### Docker

```bash
docker build -t url-shortener .
docker run -p 8080:8080 -v $(pwd)/data:/app/data url-shortener
```

## API examples

**Shorten a URL:**
```bash
curl -X POST http://localhost:5000/api/v1/shorten \
  -H "Content-Type: application/json" \
  -d '{"url": "https://example.com/some/very/long/path"}'
```
```json
{
  "code": "aZ3kQ9x",
  "shortUrl": "https://localhost:5001/aZ3kQ9x",
  "originalUrl": "https://example.com/some/very/long/path",
  "createdAt": "2026-07-06T12:00:00Z",
  "expiresAt": null
}
```

**With a custom alias and 30-day expiry:**
```bash
curl -X POST http://localhost:5000/api/v1/shorten \
  -H "Content-Type: application/json" \
  -d '{"url": "https://example.com", "customAlias": "my-brand", "expiresInDays": 30}'
```

**Follow the short link:**
```bash
curl -i http://localhost:5000/aZ3kQ9x
# HTTP/1.1 302 Found
# Location: https://example.com/some/very/long/path
```

**Check stats:**
```bash
curl http://localhost:5000/api/v1/stats/aZ3kQ9x
```
```json
{
  "code": "aZ3kQ9x",
  "originalUrl": "https://example.com/some/very/long/path",
  "clicks": 1,
  "createdAt": "2026-07-06T12:00:00Z",
  "expiresAt": null,
  "isExpired": false
}
```

**Delete:**
```bash
curl -X DELETE http://localhost:5000/api/v1/aZ3kQ9x
```

### Error format

All domain errors return a consistent shape:
```json
{ "error": "alias_conflict", "detail": "The alias 'my-brand' is already in use." }
```

| Status | error code             | Cause                                  |
|--------|------------------------|-----------------------------------------|
| 400    | invalid_url            | Malformed or non-http(s) URL           |
| 400    | invalid_alias          | Alias fails format rules or is reserved |
| 409    | alias_conflict         | Alias already taken                    |
| 404    | not_found              | Unknown code                           |
| 410    | expired                | Code existed but TTL has passed        |
| 503    | code_generation_failed | Exhausted retries generating a code    |
| 429    | (rate limiter)         | Too many requests in the current window|

## Persistence model — and how to swap it for a real database

This service intentionally avoids requiring a database or any NuGet packages beyond what
ships in the ASP.NET Core shared framework, so it runs anywhere the .NET runtime does. State
lives in memory (`ConcurrentDictionary`) for speed, and a background service
(`PersistenceHostedService`) snapshots it to `data/urls.json` every
`PersistIntervalSeconds` and on graceful shutdown, reloading it at startup.

This is fine for a single instance. It is **not** a substitute for a real database if you need:
- Multiple API instances behind a load balancer (each would have its own in-memory copy)
- Strong durability guarantees (a hard crash between snapshots loses recent writes/clicks)
- Large datasets that don't comfortably fit in memory

To go to production at scale, replace `InMemoryUrlRepository` with an implementation of
`IUrlRepository` backed by EF Core + Postgres/SQL Server (or Redis for a cache-first
approach), register it in `Program.cs` in place of the in-memory singleton, and remove
`PersistenceHostedService` — everything else (validation, code generation, endpoints) is
unchanged because they only depend on the `IUrlRepository` abstraction.

## Suggested next steps for production hardening

- Add authentication (API key or OAuth) on `/api/v1/shorten` and the delete endpoint
- Add structured logging/metrics export (OpenTelemetry) and a `/metrics` endpoint
- Add integration tests via `WebApplicationFactory<Program>` (the `Program` class is already
  exposed as `public partial class` for this purpose)
- Consider a Bloom filter or reserved-prefix scheme if code volume grows enough that
  collision retries start becoming noticeable
