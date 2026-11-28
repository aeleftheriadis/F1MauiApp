using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads every lap timing of one race from Jolpica, a hundred rows at a time.
/// </summary>
/// <remarks>
/// <para>
/// Jolpica pages this endpoint by <em>timing row</em>, not by lap: a hundred rows is about five laps of a twenty-car
/// race. Measured 2026-11-28, a 57-lap race is 1 129 rows and asking for <c>limit=1000</c> still returns 100, so a
/// race costs twelve requests. That is why this read is a deliberate action with progress rather than something a
/// screen does on appear.
/// </para>
/// <para>
/// A page that fails aborts the whole chart with that failure. Half a race plotted as a running order would be a
/// wrong picture, not a smaller one.
/// </para>
/// </remarks>
public sealed class JolpicaLapTimesClient
{
    private const int PageSize = 100;
    private const int MaxPages = 40;

    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client.</summary>
    public JolpicaLapTimesClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>
    /// Every lap timing of the race, in lap order.
    /// </summary>
    /// <param name="season">Season.</param>
    /// <param name="round">Round within the season.</param>
    /// <param name="progress">Called with (pages fetched, pages expected) after each page, or null to ignore.</param>
    /// <param name="cancellationToken">Cancels the read between pages.</param>
    public async Task<FetchResult<ImmutableArray<LapTimeRow>>> GetRaceLapsAsync(
        int season,
        int round,
        Action<int, int>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);
        ArgumentOutOfRangeException.ThrowIfLessThan(round, 1);

        var rows = ImmutableArray.CreateBuilder<LapTimeRow>(1200);
        var seen = 0;
        var total = int.MaxValue;

        for (var page = 0; page < MaxPages && seen < total; page++)
        {
            var result = await GetPageAsync(season, round, page * PageSize, cancellationToken).ConfigureAwait(false);

            if (result is not PageResult payload)
            {
                return result switch
                {
                    HttpFailure failure => failure,
                    RateLimited limited => limited,
                    _ => new HttpFailure(204, $"no lap times published for {season} round {round}"),
                };
            }

            total = payload.Total;
            progress?.Invoke(page + 1, (payload.Total + PageSize - 1) / PageSize);

            if (payload.Rows.Length == 0)
            {
                break;
            }

            rows.AddRange(payload.Rows);
            seen += payload.Rows.Length;
        }

        return rows.ToImmutable();
    }

    /// <summary>
    /// The three-letter code and surname behind every driver id of a season.
    /// </summary>
    /// <remarks>
    /// The laps endpoint names drivers only by id (<c>max_verstappen</c>), and a chart legend needs "VER". One
    /// request per season answers it for every race in that season, so it is asked once and kept with the chart.
    /// </remarks>
    public async Task<FetchResult<ImmutableDictionary<string, DriverLabel>>> GetDriverLabelsAsync(
        int season,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        var url = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"https://api.jolpi.ca/ergast/f1/{season}/drivers.json?limit={PageSize}");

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

        var payload = await System.Text.Json.JsonSerializer
            .DeserializeAsync(stream, FactsJsonContext.Default.JolpicaSeasonDriversPayload, cancellationToken)
            .ConfigureAwait(false);

        var builders = ImmutableDictionary.CreateBuilder<string, DriverLabel>();

        foreach (var driver in payload?.MrData?.DriverTable?.Drivers ?? [])
        {
            if (driver.DriverId is not { Length: > 0 } id)
            {
                continue;
            }

            var code = driver.Code is { Length: > 0 } published ? published.ToUpperInvariant() : Shorten(id);
            var name = string.IsNullOrWhiteSpace(driver.FamilyName) ? id : driver.FamilyName;
            builders[id] = new DriverLabel(code, name);
        }

        return builders.ToImmutable();
    }

    /// <summary>Falls back to the first letters of the id when Jolpica publishes no code, as it does before 1974.</summary>
    private static string Shorten(string driverId)
    {
        var upper = driverId.ToUpperInvariant();

        return upper.Length <= 3 ? upper : upper[..3];
    }

    /// <summary>Parses Jolpica's <c>m:ss.mmm</c> lap time into seconds, or null when it is not a time.</summary>
    public static double? ParseSeconds(string? time)
    {
        if (string.IsNullOrWhiteSpace(time))
        {
            return null;
        }

        var colon = time.IndexOf(':', StringComparison.Ordinal);

        if (colon <= 0)
        {
            return null;
        }

        if (!int.TryParse(time.AsSpan(0, colon), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var minutes))
        {
            return null;
        }

        if (!double.TryParse(time.AsSpan(colon + 1), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var seconds))
        {
            return null;
        }

        return (minutes * 60) + seconds;
    }

    private async Task<FetchResult<PageResult>> GetPageAsync(
        int season,
        int round,
        int offset,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        var url = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"https://api.jolpi.ca/ergast/f1/{season}/{round}/laps.json?limit={PageSize}&offset={offset}");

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

        var payload = await System.Text.Json.JsonSerializer
            .DeserializeAsync(stream, FactsJsonContext.Default.JolpicaLapsPayload, cancellationToken)
            .ConfigureAwait(false);

        var data = payload?.MrData;
        var races = data?.RaceTable?.Races ?? [];
        var rows = ImmutableArray.CreateBuilder<LapTimeRow>(PageSize);

        foreach (var lap in races.SelectMany(static race => race.Laps ?? []))
        {
            if (!int.TryParse(lap.Number, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var lapNumber))
            {
                continue;
            }

            foreach (var timing in lap.Timings ?? [])
            {
                if (timing.DriverId is not { Length: > 0 } driverId)
                {
                    continue;
                }

                var position = int.TryParse(timing.Position, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var place)
                    ? place
                    : (int?)null;

                rows.Add(new LapTimeRow(
                    Season: season,
                    Round: round,
                    Lap: lapNumber,
                    DriverId: driverId,
                    Position: position,
                    Seconds: ParseSeconds(timing.Time)));
            }
        }

        return new PageResult(ReadInt(data?.Total) ?? 0, rows.ToImmutable());
    }

    private static int? ReadInt(string? value) =>
        int.TryParse(value, System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    private sealed record PageResult(int Total, ImmutableArray<LapTimeRow> Rows);
}
