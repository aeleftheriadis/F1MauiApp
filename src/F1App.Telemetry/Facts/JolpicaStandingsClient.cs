using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using F1App.Domain;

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
    private const int MaxStatusPages = 4;

    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client.</summary>
    public JolpicaStandingsClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>Drivers' and constructors' standings for one season, as they stood at its last classified round.</summary>
    public async Task<FetchResult<SeasonStandings>> GetSeasonStandingsAsync(
        int season,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        var drivers = await GetAsync(
            $"https://api.jolpi.ca/ergast/f1/{season}/driverStandings.json?limit={PageSize}",
            FactsJsonContext.Default.JolpicaChampionPayload,
            cancellationToken).ConfigureAwait(false);

        if (drivers is not JolpicaChampionPayload driverPayload)
        {
            return drivers switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new HttpFailure(204, $"no standings published for {season}"),
            };
        }

        var constructors = await GetAsync(
            string.Create(CultureInfo.InvariantCulture,
                $"https://api.jolpi.ca/ergast/f1/{season}/constructorStandings.json?limit={PageSize}"),
            FactsJsonContext.Default.JolpicaChampionPayload,
            cancellationToken).ConfigureAwait(false);

        if (constructors is not JolpicaChampionPayload constructorPayload)
        {
            return constructors switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new HttpFailure(204, $"no constructor standings published for {season}"),
            };
        }

        var list = driverPayload.MrData?.StandingsTable?.StandingsLists?.FirstOrDefault();
        var constructorList = constructorPayload.MrData?.StandingsTable?.StandingsLists?.FirstOrDefault();

        return new SeasonStandings(
            season,
            ReadDrivers(list?.DriverStandings),
            ReadConstructors(constructorList?.ConstructorStandings));
    }

    /// <summary>Every status the archive has recorded, with how often, most frequent first.</summary>
    public async Task<FetchResult<StatusFacts>> GetAllTimeStatusAsync(CancellationToken cancellationToken)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var total = int.MaxValue;
        var seen = 0;

        for (var page = 0; page < MaxStatusPages && seen < total; page++)
        {
            var offset = page * PageSize;

            var payload = await GetAsync(
                string.Create(CultureInfo.InvariantCulture, $"https://api.jolpi.ca/ergast/f1/status.json?limit={PageSize}&offset={offset}"),
                FactsJsonContext.Default.JolpicaStatusPayload,
                cancellationToken).ConfigureAwait(false);

            if (payload is not JolpicaStatusPayload statusPayload)
            {
                return payload switch
                {
                    HttpFailure failure => failure,
                    RateLimited limited => limited,
                    _ => new HttpFailure(204, "no status history published"),
                };
            }

            total = ReadInt(statusPayload.MrData?.Total) ?? 0;

            var rows = statusPayload.MrData?.StatusTable?.Status ?? [];

            if (rows.Count == 0)
            {
                break;
            }

            foreach (var row in rows)
            {
                if (row.Status is not { Length: > 0 } status)
                {
                    continue;
                }

                var count = ReadInt(row.Count) ?? 0;
                counts[status] = counts.TryGetValue(status, out var existing) ? existing + count : count;
            }

            seen += rows.Count;
        }

        var byStatus = counts
            .Select(static pair => new StatusCount(pair.Key, pair.Value, StatusClassifier.IsFinish(pair.Key)))
            .OrderByDescending(static row => row.Count)
            .ThenBy(static row => row.Status, StringComparer.Ordinal)
            .ToImmutableArray();

        return new StatusFacts(
            byStatus,
            byStatus.Sum(static row => row.Count),
            byStatus.Where(static row => row.IsFinish).Sum(static row => row.Count),
            byStatus.Where(static row => !row.IsFinish).Sum(static row => row.Count));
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
                ReadInt(row.Wins) ?? 0));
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
                ReadInt(row.Wins) ?? 0));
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
            return new HttpFailure(204, "empty payload");
        }

        return payload;
    }

    private static int? ReadInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    private static double ReadDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
}
