using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>What a cached board keeps: the ranked rows and the counts the screen states.</summary>
/// <param name="Rows">Measured stops, quickest first.</param>
/// <param name="StopsTotal">Stops the season published, measured or not.</param>
/// <param name="Rounds">Races that were read.</param>
internal sealed record PitStopBoardCachePayload(
    [property: JsonPropertyName("rows")] CachedPitStop[] Rows,
    [property: JsonPropertyName("stops")] int StopsTotal,
    [property: JsonPropertyName("rounds")] int Rounds);

internal sealed record CachedPitStop(
    [property: JsonPropertyName("round")] int Round,
    [property: JsonPropertyName("race")] string Race,
    [property: JsonPropertyName("driver")] string Driver,
    [property: JsonPropertyName("lap")] int? Lap,
    [property: JsonPropertyName("seconds")] double Seconds);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(PitStopBoardCachePayload))]
internal sealed partial class PitStopBoardJsonContext : JsonSerializerContext;

/// <summary>A season's pit-stop board, with what it covers.</summary>
/// <param name="Season">Season.</param>
/// <param name="Rows">The ranked stops shown on screen, quickest first.</param>
/// <param name="MeasuredStops">How many stops in the season carried a duration.</param>
/// <param name="StopsTotal">How many stops the season published at all.</param>
/// <param name="Rounds">How many races were read.</param>
public sealed record SeasonPitStopBoard(
    int Season,
    ImmutableArray<SeasonPitStopRow> Rows,
    int MeasuredStops,
    int StopsTotal,
    int Rounds);

/// <summary>
/// Builds a season's pit-stop board from Jolpica, keeping it for a day once read.
/// </summary>
/// <remarks>
/// <para>
/// A cold board is one request per race of the season — twenty-four of them, about three minutes at Jolpica's shared
/// pace — plus one for the season's driver names, so it is kept for 24 hours: a published race's stop times do not
/// change. What is cached is the rows, not the ranking, so a change to the ranking reaches cached seasons too.
/// </para>
/// <para>
/// Jolpica publishes no stop times before 2011 — measured 2026-11-29: <c>/2010/1/pitstops.json</c> answers 200 with
/// zero stops, rather than stops without durations — so a season with nothing to rank is reported as an absence that
/// names the era, never as an empty board.
/// </para>
/// </remarks>
public sealed class SeasonPitStopsService
{
    private const int Take = 20;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly JolpicaSeasonPitStopsClient _stops;
    private readonly JolpicaLapTimesClient _labels;
    private readonly IRaceCalendarStore _calendar;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    /// <summary>Creates the service.</summary>
    /// <param name="stops">Per-race pit-stop reader.</param>
    /// <param name="labels">Season driver-name reader, shared with the lap chart.</param>
    /// <param name="calendar">The calendar, for the season's rounds and race names.</param>
    /// <param name="cache">Persistence, or null to always read the network.</param>
    /// <param name="clock">Clock used for the cache's age and the season picker.</param>
    public SeasonPitStopsService(
        JolpicaSeasonPitStopsClient stops,
        JolpicaLapTimesClient labels,
        IRaceCalendarStore calendar,
        SqliteFactsCache? cache,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(stops);
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(clock);

        _stops = stops;
        _labels = labels;
        _calendar = calendar;
        _cache = cache;
        _clock = clock;
    }

    /// <summary>The board for <paramref name="season"/>, cached after the first read.</summary>
    /// <param name="season">Season.</param>
    /// <param name="progress">Progress of a network read: (races done, races expected).</param>
    /// <param name="fromCache">True when nothing was requested from the network.</param>
    /// <param name="cancellationToken">Cancels between races.</param>
    public async Task<FetchResult<SeasonPitStopBoard>> GetAsync(
        int season,
        Action<int, int>? progress,
        Action<bool>? fromCache,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        if (_cache is not null)
        {
            var cached = await _cache
                .ReadPitStopBoardAsync(season, _clock.GetUtcNow(), CacheTtl, cancellationToken)
                .ConfigureAwait(false);

            if (cached is { Length: > 0 } && TryRead(cached) is { } payload)
            {
                fromCache?.Invoke(true);
                return Build(season, payload);
            }
        }

        var calendar = await _calendar
            .GetSeasonAsync(season, refresh: false, cancellationToken)
            .ConfigureAwait(false);

        if (calendar is not ImmutableArray<RaceWeekend> races)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<RaceWeekend>, SeasonPitStopBoard>(calendar);
        }

        var names = await _labels.GetDriverLabelsAsync(season, cancellationToken).ConfigureAwait(false);
        var byId = names is ImmutableDictionary<string, DriverLabel> map
            ? map
            : ImmutableDictionary<string, DriverLabel>.Empty;

        var rows = ImmutableArray.CreateBuilder<SeasonPitStopRow>(256);
        var stopsTotal = 0;
        var rounds = 0;
        FetchResult<ImmutableArray<RawPitStop>>? firstFailure = null;

        foreach (var race in races.OrderBy(static race => race.Round))
        {
            var loaded = await _stops
                .GetRoundStopsAsync(season, race.Round, cancellationToken)
                .ConfigureAwait(false);

            if (loaded is not ImmutableArray<RawPitStop> stops)
            {
                // Keep partial results, but don't call unreadable rounds empty if no stops were read.
                if (loaded is HttpFailure or RateLimited)
                {
                    firstFailure ??= loaded;
                }

                progress?.Invoke(rounds, races.Length);
                rounds++;
                continue;
            }

            rounds++;
            stopsTotal += stops.Length;

            foreach (var stop in stops)
            {
                if (stop.Seconds is not { } seconds)
                {
                    continue;
                }

                var name = byId.TryGetValue(stop.DriverId, out var label)
                    ? string.IsNullOrWhiteSpace(label.FamilyName) ? label.Code : label.FamilyName
                    : stop.DriverId.Replace('_', ' ');

                rows.Add(new SeasonPitStopRow(race.Round, race.Name, name, stop.Lap, seconds));
            }

            progress?.Invoke(rounds, races.Length);
        }

        if (stopsTotal == 0)
        {
            return firstFailure switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new NothingPublished(season < 2011
                    ? $"Jolpica publishes no pit stops for {season}: stop times begin in 2011"
                    : $"Jolpica publishes no pit stops for {season}"),
            };
        }

        var payloadToCache = new PitStopBoardCachePayload(
            [.. rows.Select(static row => new CachedPitStop(
                row.Round, row.Race, row.Driver, row.Lap, row.Seconds))],
            stopsTotal,
            rounds);

        fromCache?.Invoke(false);

        if (_cache is not null)
        {
            var body = JsonSerializer.Serialize(
                payloadToCache,
                PitStopBoardJsonContext.Default.PitStopBoardCachePayload);

            await _cache
                .WritePitStopBoardAsync(season, body, _clock.GetUtcNow(), cancellationToken)
                .ConfigureAwait(false);
        }

        return Build(season, payloadToCache);
    }

    private static SeasonPitStopBoard Build(int season, PitStopBoardCachePayload payload)
    {
        var rows = payload.Rows ?? [];
        var ranked = rows
            .OrderBy(static row => row.Seconds)
            .ThenBy(static row => row.Round)
            .Take(Take)
            .Select(static row => new SeasonPitStopRow(row.Round, row.Race, row.Driver, row.Lap, row.Seconds))
            .ToImmutableArray();

        return new SeasonPitStopBoard(season, ranked, rows.Length, payload.StopsTotal, payload.Rounds);
    }

    private static PitStopBoardCachePayload? TryRead(string body)
    {
        try
        {
            return JsonSerializer.Deserialize(body, PitStopBoardJsonContext.Default.PitStopBoardCachePayload);
        }
        catch (JsonException)
        {
            // A body written by an older shape is a cache miss, not a failure: the next read overwrites it.
            return null;
        }
    }
}
