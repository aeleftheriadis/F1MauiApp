using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads championship tables and the sport's status history from Jolpica.
/// </summary>
/// <remarks>
/// Three cheap reads: a season's two standing tables are one request each, and <c>/status.json</c> is the whole
/// archive's status counts — 136 rows, so two pages at Jolpica's hundred-row cap (measured 2026-11-28). Both standing
/// endpoints answer the champion payload's shape; <c>/driverStandings/1.json</c> is the same read with a filter.
/// </remarks>
public sealed class JolpicaStandingsClient
{
    private const int PageSize = 100;

    private readonly HttpClient _http;
    private readonly RequestGate _gate;
    private readonly JolpicaSnapshotClient? _snapshots;

    /// <summary>Creates the client.</summary>
    public JolpicaStandingsClient(HttpClient http, RequestGate gate) : this(http, gate, snapshots: null)
    {
    }

    /// <summary>Creates a client with an optional snapshot source for opt-in standings reads.</summary>
    public JolpicaStandingsClient(HttpClient http, RequestGate gate, JolpicaSnapshotClient? snapshots)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
        _snapshots = snapshots;
    }

    /// <summary>Drivers' and constructors' standings for one season, read directly from Jolpica.</summary>
    public Task<FetchResult<SeasonStandings>> GetSeasonStandingsAsync(int season, CancellationToken cancellationToken) =>
        GetSeasonStandingsAsync(season, onSnapshot: null, cancellationToken);

    /// <summary>Opts in to the Worker when a callback is supplied; both tables must agree before it is called.</summary>
    public async Task<FetchResult<SeasonStandings>> GetSeasonStandingsAsync(
        int season,
        Action<DateTimeOffset>? onSnapshot,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        if (onSnapshot is not null && _snapshots?.CoversSeason(season) == true)
        {
            var snapshot = await _snapshots.TryReadAsync($"v1/{season}/standings", 2, cancellationToken).ConfigureAwait(false);
            var cachedDrivers = ReadSnapshotTable(snapshot, 0, season);
            var cachedTeams = ReadSnapshotTable(snapshot, 1, season);
            if (snapshot is not null && cachedDrivers?.Round == cachedTeams?.Round
                && cachedDrivers?.DriverStandings is { Count: > 0 and <= PageSize } driverRows
                && cachedTeams?.ConstructorStandings is { Count: > 0 and <= PageSize } teamRows
                && driverRows.TrueForAll(static row => row?.Driver?.DriverId is { Length: > 0 } && ReadInt(row.Position) is > 0)
                && teamRows.TrueForAll(static row => row?.Constructor?.ConstructorId is { Length: > 0 } && ReadInt(row.Position) is > 0))
            {
                onSnapshot(snapshot.FetchedAt);
                return new SeasonStandings(season, ReadDrivers(driverRows), ReadConstructors(teamRows));
            }
        }

        var drivers = await GetAsync(
            $"https://api.jolpi.ca/ergast/f1/{season}/driverStandings.json?limit={PageSize}",
            FactsJsonContext.Default.JolpicaChampionPayload,
            cancellationToken).ConfigureAwait(false);

        if (drivers is not JolpicaChampionPayload driverPayload)
        {
            return FetchResultForwarding.ForwardNonValue<JolpicaChampionPayload, SeasonStandings>(drivers);
        }

        var constructors = await GetAsync(
            string.Create(CultureInfo.InvariantCulture,
                $"https://api.jolpi.ca/ergast/f1/{season}/constructorStandings.json?limit={PageSize}"),
            FactsJsonContext.Default.JolpicaChampionPayload,
            cancellationToken).ConfigureAwait(false);

        if (constructors is not JolpicaChampionPayload constructorPayload)
        {
            return FetchResultForwarding.ForwardNonValue<JolpicaChampionPayload, SeasonStandings>(constructors);
        }

        var list = driverPayload.MrData?.StandingsTable?.StandingsLists?.FirstOrDefault();
        var constructorList = constructorPayload.MrData?.StandingsTable?.StandingsLists?.FirstOrDefault();

        return new SeasonStandings(
            season,
            ReadDrivers(list?.DriverStandings),
            ReadConstructors(constructorList?.ConstructorStandings));
    }

    private static JolpicaStandingsList? ReadSnapshotTable(JolpicaSnapshot? snapshot, int index, int season)
    {
        var lists = snapshot?.Parse(index, FactsJsonContext.Default.JolpicaChampionPayload)?.MrData?.StandingsTable?.StandingsLists;
        return lists is { Count: 1 } && ReadInt(lists[0]?.Season) == season && ReadInt(lists[0]?.Round) is >= 1 and <= 30
            ? lists[0]
            : null;
    }

    private static ImmutableArray<StandingRow> ReadDrivers(List<JolpicaDriverStanding>? rows)
    {
        if (rows is null)
        {
            return [];
        }

        var builder = ImmutableArray.CreateBuilder<StandingRow>(rows.Count);

        foreach (var row in rows)
        {
            var name = string.Join(
                ' ',
                new[] { row.Driver?.GivenName, row.Driver?.FamilyName }
                    .Where(static part => !string.IsNullOrWhiteSpace(part)));

            builder.Add(new StandingRow(
                ReadInt(row.Position) ?? 0,
                name.Length == 0 ? row.Driver?.DriverId ?? "unknown" : name,
                row.Constructors?.FirstOrDefault()?.Name ?? string.Empty,
                ReadDouble(row.Points),
                ReadInt(row.Wins) ?? 0,
                row.Driver?.DriverId ?? string.Empty,
                row.Driver?.Code ?? string.Empty));
        }

        return builder.ToImmutable();
    }

    private static ImmutableArray<StandingRow> ReadConstructors(List<JolpicaConstructorStanding>? rows)
    {
        if (rows is null)
        {
            return [];
        }

        var builder = ImmutableArray.CreateBuilder<StandingRow>(rows.Count);

        foreach (var row in rows)
        {
            builder.Add(new StandingRow(
                ReadInt(row.Position) ?? 0,
                row.Constructor?.Name ?? row.Constructor?.ConstructorId ?? "unknown",
                row.Constructor?.Nationality ?? string.Empty,
                ReadDouble(row.Points),
                ReadInt(row.Wins) ?? 0,
                row.Constructor?.ConstructorId ?? string.Empty));
        }

        return builder.ToImmutable();
    }

    private async Task<FetchResult<T>> GetAsync<T>(
        string url,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken)
        where T : class
    {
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

        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        var payload = await JsonSerializer
            .DeserializeAsync(stream, typeInfo, cancellationToken)
            .ConfigureAwait(false);

        if (payload is null)
        {
            return new HttpFailure(502, "empty Jolpica standings payload");
        }

        return payload;
    }

    private static int? ReadInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    private static double ReadDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
}
