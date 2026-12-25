using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads one race in detail from Jolpica: classification, qualifying and pit stops.
/// </summary>
/// <remarks>
/// <para>
/// Three requests per race, which is why this is on demand rather than a bulk sync: the same three endpoints
/// for every race since 1950 would be roughly 7 400 requests. A race a user opens is kept by
/// <see cref="SqlitePayloadCache"/>, so opening it again costs nothing.
/// </para>
/// <para>
/// Qualifying is only published from 1994 and pit stops from 2012, so an empty section is a normal answer.
/// The caller must present that as "not published", never as "none happened".
/// </para>
/// </remarks>
public sealed class JolpicaRaceDetailClient
{
    private readonly HttpClient _http;
    private readonly RequestGate _gate;
    private readonly SqlitePayloadCache? _cache;
    private readonly TimeProvider _timeProvider;
    private readonly JolpicaSnapshotClient? _snapshots;

    /// <summary>Creates the client.</summary>
    public JolpicaRaceDetailClient(
        HttpClient http,
        RequestGate gate,
        SqlitePayloadCache? cache = null,
        TimeProvider? timeProvider = null) : this(http, gate, cache, timeProvider, snapshots: null)
    {
    }

    /// <summary>Creates a client with an optional snapshot source for opt-in classification reads.</summary>
    public JolpicaRaceDetailClient(HttpClient http, RequestGate gate, SqlitePayloadCache? cache,
        TimeProvider? timeProvider, JolpicaSnapshotClient? snapshots)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
        _cache = cache;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _snapshots = snapshots;
    }

    /// <summary>Loads a race's classification, qualifying and pit stops from the direct/local paths.</summary>
    public Task<FetchResult<RaceDetail>> GetAsync(int season, int round, CancellationToken cancellationToken) =>
        GetAsync(season, round, onSnapshot: null, cancellationToken);

    /// <summary>Loads only the race classification, without requesting qualifying or pit stops.</summary>
    public Task<FetchResult<RaceDetail>> GetClassificationAsync(int season, int round, CancellationToken cancellationToken) =>
        GetClassificationAsync(season, round, onSnapshot: null, cancellationToken);

    /// <summary>Opts in to the Worker for classification when a callback is supplied.</summary>
    public async Task<FetchResult<RaceDetail>> GetAsync(
        int season,
        int round,
        Action<DateTimeOffset>? onSnapshot,
        CancellationToken cancellationToken)
    {
        var (result, race) = await ReadClassificationAsync(season, round, onSnapshot, cancellationToken)
            .ConfigureAwait(false);

        if (result is not RaceDetail detail || race is null)
        {
            return result;
        }

        var qualifying = await ReadOptionalAsync(() => GetQualifyingAsync(season, round, cancellationToken), cancellationToken)
            .ConfigureAwait(false);
        var stops = await ReadOptionalAsync(() => GetPitStopsAsync(season, round, Names(race.Results), cancellationToken), cancellationToken)
            .ConfigureAwait(false);

        return detail with
        {
            Qualifying = qualifying.Rows,
            PitStops = stops.Rows,
            QualifyingUnavailable = qualifying.Unavailable,
            PitStopsUnavailable = stops.Unavailable,
        };
    }

    /// <summary>Loads only the race classification, optionally through a Worker snapshot.</summary>
    public async Task<FetchResult<RaceDetail>> GetClassificationAsync(
        int season,
        int round,
        Action<DateTimeOffset>? onSnapshot,
        CancellationToken cancellationToken)
    {
        var (result, _) = await ReadClassificationAsync(season, round, onSnapshot, cancellationToken)
            .ConfigureAwait(false);
        return result;
    }

    private async Task<(FetchResult<RaceDetail> Result, JolpicaRaceDetailRace? Race)> ReadClassificationAsync(
        int season,
        int round,
        Action<DateTimeOffset>? onSnapshot,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);

        var classification = await FetchAsync(
            season,
            round,
            "results",
            FactsJsonContext.Default.JolpicaRaceDetailResultsPayload,
            cancellationToken,
            readSnapshot: onSnapshot is not null && round <= 30 && _snapshots?.CoversSeason(season) == true
                ? () => ReadClassificationSnapshotAsync(season, round, onSnapshot, cancellationToken)
                : null).ConfigureAwait(false);

        if (classification is not JolpicaRaceDetailResultsPayload payload)
        {
            return (FetchResultForwarding.ForwardNonValue<JolpicaRaceDetailResultsPayload, RaceDetail>(classification), null);
        }

        var races = payload.MrData?.RaceTable?.Races;
        if (races is null)
        {
            return (new HttpFailure(502, "Jolpica classification missing the race list"), null);
        }

        if (races.Count == 0)
        {
            return (new NothingPublished($"no classification published for {season} round {round}"), null);
        }

        var race = races[0];
        var detail = new RaceDetail(
            Season: season,
            Round: round,
            RaceName: race.RaceName ?? "unknown",
            CircuitName: race.Circuit?.CircuitName ?? "unknown",
            Date: DateOnly.TryParse(race.Date, CultureInfo.InvariantCulture, out var date) ? date : default,
            Classification: (race.Results ?? []).Select(ToClassification).ToImmutableArray(),
            Qualifying: [],
            PitStops: []);

        return (detail, race);
    }

    private async Task<JolpicaRaceDetailResultsPayload?> ReadClassificationSnapshotAsync(
        int season, int round, Action<DateTimeOffset> onSnapshot, CancellationToken cancellationToken)
    {
        var snapshot = await _snapshots!.TryReadAsync($"v1/{season}/{round}/classification", 1, cancellationToken)
            .ConfigureAwait(false);
        var payload = snapshot?.Parse(0, FactsJsonContext.Default.JolpicaRaceDetailResultsPayload);
        if (snapshot is null || payload?.MrData?.RaceTable?.Races is not { Count: 1 } races || races[0] is not { } race
            || ReadInt(race.Season) != season || ReadInt(race.Round) != round
            || race.Circuit?.CircuitId is not { Length: > 0 } || string.IsNullOrWhiteSpace(race.RaceName)
            || !DateOnly.TryParse(race.Date, CultureInfo.InvariantCulture, out _)
            || race.Results is not { Count: > 0 and <= 30 } rows
            || !rows.TrueForAll(static row => row?.Driver?.DriverId is { Length: > 0 }
                && row.Constructor?.ConstructorId is { Length: > 0 } && ReadInt(row.Position) is > 0))
        {
            return null;
        }

        onSnapshot(snapshot.FetchedAt);
        return payload;
    }

    private static async Task<(ImmutableArray<T> Rows, bool Unavailable)> ReadOptionalAsync<T>(
        Func<Task<(ImmutableArray<T> Rows, bool Unavailable)>> read, CancellationToken cancellationToken)
    {
        try
        {
            return await read().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ([], true);
        }
    }

    private async Task<(ImmutableArray<RaceQualifyingRow> Rows, bool Unavailable)> GetQualifyingAsync(
        int season,
        int round,
        CancellationToken cancellationToken)
    {
        var payload = await FetchAsync(
            season,
            round,
            "qualifying",
            FactsJsonContext.Default.JolpicaRaceDetailQualifyingPayload,
            cancellationToken).ConfigureAwait(false);

        if (payload is not JolpicaRaceDetailQualifyingPayload qualifying || qualifying.MrData?.RaceTable?.Races is not { } races)
        {
            return ([], true);
        }

        if (races.Count == 0 || races[0].QualifyingResults is not { Count: > 0 } results)
        {
            return ([], false);
        }

        return (results
            .Select(result => new RaceQualifyingRow(
                Position: result.Position ?? "?",
                DriverName: Name(result.Driver),
                Q1: result.Q1 ?? string.Empty,
                Q2: result.Q2 ?? string.Empty,
                Q3: result.Q3 ?? string.Empty))
            .ToImmutableArray(), false);
    }

    /// <summary>Driver id to the name the same race's classification publishes.</summary>
    private static Dictionary<string, string> Names(List<JolpicaSeasonResult>? results)
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var result in results ?? [])
        {
            if (result.Driver?.DriverId is not { Length: > 0 } id)
            {
                continue;
            }

            var name = string.Join(
                ' ',
                new[] { result.Driver.GivenName, result.Driver.FamilyName }
                    .Where(static part => !string.IsNullOrWhiteSpace(part)));

            names[id] = name.Length == 0 ? id : name;
        }

        return names;
    }

    private async Task<(ImmutableArray<RacePitStopRow> Rows, bool Unavailable)> GetPitStopsAsync(
        int season,
        int round,
        Dictionary<string, string> names,
        CancellationToken cancellationToken)
    {
        var payload = await FetchAsync(
            season,
            round,
            "pitstops",
            FactsJsonContext.Default.JolpicaRaceDetailPitStopsPayload,
            cancellationToken).ConfigureAwait(false);

        if (payload is not JolpicaRaceDetailPitStopsPayload stops || stops.MrData?.RaceTable?.Races is not { } races)
        {
            return ([], true);
        }

        if (races.Count == 0 || races[0].PitStops is not { Count: > 0 } rows)
        {
            return ([], false);
        }

        return (rows
            .Select(row => new RacePitStopRow(
                DriverName: row.DriverId is { Length: > 0 } id && names.TryGetValue(id, out var name)
                    ? name
                    : row.DriverId ?? "unknown",
                Lap: ReadInt(row.Lap),
                StopNumber: ReadInt(row.Stop),
                DurationSeconds: TimingText.ParseSeconds(row.Duration)))
            .ToImmutableArray(), false);
    }

    private static RaceClassificationRow ToClassification(JolpicaSeasonResult result) =>
        new(
            Position: result.PositionText ?? result.Position ?? "?",
            DriverName: Name(result.Driver),
            Constructor: result.Constructor?.Name ?? "unknown",
            Grid: ReadInt(result.Grid),
            Laps: ReadInt(result.Laps),
            Points: double.TryParse(result.Points, NumberStyles.Float, CultureInfo.InvariantCulture, out var points)
                ? points
                : 0d,
            Status: result.Status ?? string.Empty)
        {
            DriverCode = result.Driver?.Code ?? string.Empty,
        };

    private static string Name(JolpicaDriverRef? driver)
    {
        if (driver is null)
        {
            return "unknown";
        }

        var name = string.Join(
            ' ',
            new[] { driver.GivenName, driver.FamilyName }.Where(static part => !string.IsNullOrWhiteSpace(part)));

        return string.IsNullOrWhiteSpace(name) ? driver.DriverId ?? "unknown" : name;
    }

    private async Task<FetchResult<T>> FetchAsync<T>(
        int season,
        int round,
        string endpoint,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken,
        Func<Task<T?>>? readSnapshot = null)
        where T : class
    {
        var relative = string.Create(CultureInfo.InvariantCulture, $"{season}/{round}/{endpoint}.json");
        var url = "https://api.jolpi.ca/ergast/f1/" + relative;

        if (_cache is not null)
        {
            var cached = await _cache
                .ReadAsync(
                    url,
                    _timeProvider.GetUtcNow(),
                    SqlitePayloadCache.LifetimeFor("races/past"),
                    cancellationToken)
                .ConfigureAwait(false);

            if (cached is not null && TryParse(cached, typeInfo) is { } restored)
            {
                return restored;
            }
        }

        if (readSnapshot is not null && await readSnapshot().ConfigureAwait(false) is { } snapshot)
        {
            return snapshot;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        using var response = await _http
            .GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            var backoff = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1);
            _gate.Penalize(backoff);
            return new RateLimited((int)backoff.TotalSeconds);
        }

        if (!response.IsSuccessStatusCode)
        {
            return new HttpFailure((int)response.StatusCode, response.ReasonPhrase ?? "request failed");
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(body) || TryParse(body, typeInfo) is not { } parsed)
        {
            return new HttpFailure(502, "provider returned a body that could not be parsed");
        }

        if (_cache is not null)
        {
            await _cache.WriteAsync(url, body, _timeProvider.GetUtcNow(), cancellationToken).ConfigureAwait(false);
        }

        return parsed;
    }

    private static T? TryParse<T>(string body, JsonTypeInfo<T> typeInfo)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize(body, typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static int? ReadInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
}
