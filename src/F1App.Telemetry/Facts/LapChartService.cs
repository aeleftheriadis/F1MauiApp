using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>What a cached lap chart keeps: the timings read, and the codes that name them.</summary>
/// <param name="Rows">Every timing of the race.</param>
/// <param name="Labels">Driver id to short code and surname.</param>
internal sealed record LapChartCachePayload(
    [property: JsonPropertyName("rows")] LapTimeRow[] Rows,
    [property: JsonPropertyName("labels")] Dictionary<string, DriverLabel> Labels);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LapChartCachePayload))]
internal sealed partial class LapChartCacheJsonContext : JsonSerializerContext;

/// <summary>
/// Builds a race's lap chart, from the cache when it is still warm.
/// </summary>
/// <remarks>
/// A cold chart is twelve paged requests — about ninety seconds at Jolpica's pace — so it is kept for a day: a race's
/// timings never change once its classification is published. What is cached is the read, not the picture, so a change
/// to the builder reaches cached races too.
/// </remarks>
public sealed class LapChartService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly JolpicaLapTimesClient _client;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    /// <summary>Creates the service.</summary>
    /// <param name="client">Jolpica lap reader.</param>
    /// <param name="cache">Persistence, or null to always read the network.</param>
    /// <param name="clock">Clock used for the cache's age.</param>
    public LapChartService(JolpicaLapTimesClient client, SqliteFactsCache? cache, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _cache = cache;
        _clock = clock;
    }

    /// <summary>The race's chart, cached after the first read.</summary>
    /// <param name="season">Season.</param>
    /// <param name="round">Round within the season.</param>
    /// <param name="progress">Progress of a network read: (pages done, pages expected).</param>
    /// <param name="fromCache">True when nothing was requested from the network.</param>
    /// <param name="cancellationToken">Cancels the read between pages.</param>
    public async Task<FetchResult<LapChartData>> GetAsync(
        int season,
        int round,
        Action<int, int>? progress,
        Action<bool>? fromCache,
        CancellationToken cancellationToken)
    {
        if (_cache is not null)
        {
            var cached = await _cache
                .ReadLapChartAsync(season, round, _clock.GetUtcNow(), CacheTtl, cancellationToken)
                .ConfigureAwait(false);

            if (cached is { Length: > 0 })
            {
                var payload = TryRead(cached);

                if (payload is not null)
                {
                    fromCache?.Invoke(true);
                    return LapChartBuilder.Build([.. payload.Rows], payload.Labels);
                }
            }
        }

        var laps = await _client
            .GetRaceLapsAsync(season, round, progress, cancellationToken)
            .ConfigureAwait(false);

        if (laps is not ImmutableArray<LapTimeRow> rows)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<LapTimeRow>, LapChartData>(laps);
        }

        if (rows.IsEmpty)
        {
            return new NothingPublished($"no lap times published for {season} round {round}");
        }

        var labels = await _client.GetDriverLabelsAsync(season, cancellationToken).ConfigureAwait(false);

        var known = (labels is ImmutableDictionary<string, DriverLabel> map
            ? map
            : ImmutableDictionary<string, DriverLabel>.Empty)
            .ToDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.Ordinal);

        fromCache?.Invoke(false);

        if (_cache is not null && !rows.IsDefaultOrEmpty)
        {
            var body = JsonSerializer.Serialize(
                new LapChartCachePayload([.. rows], known),
                LapChartCacheJsonContext.Default.LapChartCachePayload);

            await _cache
                .WriteLapChartAsync(season, round, body, _clock.GetUtcNow(), cancellationToken)
                .ConfigureAwait(false);
        }

        return LapChartBuilder.Build(rows, known);
    }

    private static LapChartCachePayload? TryRead(string body)
    {
        try
        {
            return JsonSerializer.Deserialize(body, LapChartCacheJsonContext.Default.LapChartCachePayload);
        }
        catch (JsonException)
        {
            // A body written by an older shape is a cache miss, not a failure: the next read overwrites it.
            return null;
        }
    }
}
