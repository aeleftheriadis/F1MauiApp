using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>What a cached career table keeps: the rows, exactly as read.</summary>
internal sealed record DriverResultsCachePayload(
    [property: JsonPropertyName("rows")] CareerResultRow[] Rows);

[JsonSerializable(typeof(DriverResultsCachePayload))]
internal sealed partial class DriverResultsCacheContext : JsonSerializerContext;

/// <summary>
/// A driver's whole career, from the cache when it is still warm.
/// </summary>
/// <remarks>
/// Three paged reads for a modern driver, so it is a button with progress rather than an on-appear load, and it is kept
/// for a day: a finished race does not change its result. The cache holds the rows, so a change to how the table is
/// formatted reaches cached careers too.
/// </remarks>
public sealed class DriverResultsService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly JolpicaDriverCareerClient _client;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    /// <summary>Creates the service.</summary>
    public DriverResultsService(JolpicaDriverCareerClient client, SqliteFactsCache? cache, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _cache = cache;
        _clock = clock;
    }

    /// <summary>The driver's career, cached after the first read.</summary>
    /// <param name="driverId">Jolpica driver id.</param>
    /// <param name="progress">Progress of a network read: (pages done, pages expected).</param>
    /// <param name="fromCache">True when nothing was requested from the network.</param>
    /// <param name="cancellationToken">Cancels between pages.</param>
    public async Task<FetchResult<ImmutableArray<CareerResultRow>>> GetAsync(
        string driverId,
        Action<int, int>? progress,
        Action<bool>? fromCache,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driverId);

        if (_cache is not null)
        {
            var cached = await _cache
                .ReadDriverResultsAsync(driverId, _clock.GetUtcNow(), CacheTtl, cancellationToken)
                .ConfigureAwait(false);

            if (cached is { Length: > 0 })
            {
                var payload = TryRead(cached);

                if (payload is not null)
                {
                    fromCache?.Invoke(true);
                    ImmutableArray<CareerResultRow> cachedRows = [.. payload.Rows];
                    return cachedRows;
                }
            }
        }

        var rows = await _client
            .GetResultsAsync(driverId, progress, cancellationToken)
            .ConfigureAwait(false);

        if (rows is not ImmutableArray<CareerResultRow> read)
        {
            return rows switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new HttpFailure(204, $"no results published for {driverId}"),
            };
        }

        fromCache?.Invoke(false);

        if (_cache is not null && !read.IsDefaultOrEmpty)
        {
            var body = JsonSerializer.Serialize(
                new DriverResultsCachePayload([.. read]),
                DriverResultsCacheContext.Default.DriverResultsCachePayload);

            await _cache
                .WriteDriverResultsAsync(driverId, body, _clock.GetUtcNow(), cancellationToken)
                .ConfigureAwait(false);
        }

        return read;
    }

    private static DriverResultsCachePayload? TryRead(string body)
    {
        try
        {
            return JsonSerializer.Deserialize(body, DriverResultsCacheContext.Default.DriverResultsCachePayload);
        }
        catch (JsonException)
        {
            // A body written by an older shape is a cache miss, not a failure: the next read overwrites it.
            return null;
        }
    }
}
