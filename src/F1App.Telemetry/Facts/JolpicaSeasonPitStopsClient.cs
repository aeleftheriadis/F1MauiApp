using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>One stop exactly as Jolpica publishes it: a driver id, the lap, and the measured duration.</summary>
/// <remarks>
/// A driver id rather than a name: the season's id-to-name map is read once for the whole board instead of resolving
/// twenty-four races' worth of drivers one race at a time.
/// </remarks>
public sealed record RawPitStop(string DriverId, int? Lap, double? Seconds);

/// <summary>
/// Reads one race's pit stops from Jolpica: <c>/{season}/{round}/pitstops.json</c>.
/// </summary>
/// <remarks>
/// <para>
/// One request per race in practice. The endpoint pages at 100 rows and honours a larger <c>limit</c> (measured
/// 2026-11-29: <c>?limit=100</c> answered all 43 stops of the 2024 Bahrain Grand Prix in one response), so a race
/// only needs a second page if it somehow exceeds a hundred stops.
/// </para>
/// <para>
/// Coverage begins in 2011 and this is an absence, not a gap: <c>/2010/1/pitstops.json</c> answers 200 with **zero**
/// stops, not stops without durations (measured 2026-11-29). Any board built on this must therefore say which era it
/// covers rather than saying "all time".
/// </para>
/// </remarks>
public sealed class JolpicaSeasonPitStopsClient
{
    private const int PageSize = 100;
    private const int MaxPages = 4;

    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client over a shared HTTP client and the Jolpica gate.</summary>
    /// <param name="http">Transport.</param>
    /// <param name="gate">The provider's shared request gate.</param>
    public JolpicaSeasonPitStopsClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>Every stop of one round, or a failure carrying the reason.</summary>
    /// <param name="season">Season.</param>
    /// <param name="round">Round within the season.</param>
    /// <param name="cancellationToken">Cancels between pages.</param>
    public async Task<FetchResult<ImmutableArray<RawPitStop>>> GetRoundStopsAsync(
        int season,
        int round,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);

        var stops = ImmutableArray.CreateBuilder<RawPitStop>(48);
        var seen = 0;
        var total = int.MaxValue;

        for (var page = 0; page < MaxPages && seen < total; page++)
        {
            var loaded = await GetPageAsync(season, round, page * PageSize, cancellationToken).ConfigureAwait(false);

            if (loaded is not StopPage payload)
            {
                return loaded switch
                {
                    HttpFailure failure => failure,
                    RateLimited limited => limited,
                    _ => new HttpFailure(204, $"no pit stops published for {season} round {round}"),
                };
            }

            total = payload.Total;
            seen += payload.Rows;

            if (payload.Rows == 0)
            {
                break;
            }

            stops.AddRange(payload.Stops);
        }

        return stops.ToImmutable();
    }

    private async Task<FetchResult<StopPage>> GetPageAsync(
        int season,
        int round,
        int offset,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.jolpi.ca/ergast/f1/{season}/{round}/pitstops.json?limit={PageSize}&offset={offset}");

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
            .DeserializeAsync(stream, FactsJsonContext.Default.JolpicaRaceDetailPitStopsPayload, cancellationToken)
            .ConfigureAwait(false);

        var data = payload?.MrData;
        var races = data?.RaceTable?.Races ?? [];
        var found = ImmutableArray.CreateBuilder<RawPitStop>(48);

        foreach (var race in races)
        {
            if (race.PitStops is not { Count: > 0 } rows)
            {
                continue;
            }

            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.DriverId))
                {
                    continue;
                }

                found.Add(new RawPitStop(
                    row.DriverId,
                    int.TryParse(row.Lap, CultureInfo.InvariantCulture, out var lap) ? lap : null,
                    TimingText.ParseSeconds(row.Duration)));
            }
        }

        var count = found.Count;
        var reported = int.TryParse(data?.Total, CultureInfo.InvariantCulture, out var total) ? total : count;
        return new StopPage(found.ToImmutable(), count, reported);
    }

    private sealed record StopPage(ImmutableArray<RawPitStop> Stops, int Rows, int Total);
}
