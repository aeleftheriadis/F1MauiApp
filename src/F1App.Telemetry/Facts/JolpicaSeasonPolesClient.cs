using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Who started on pole for one round.</summary>
public sealed record SeasonPole(int Season, int Round, string Driver);

/// <summary>
/// Reads every pole position of one season from Jolpica.
/// </summary>
/// <remarks>
/// <para>
/// Qualifying is published per season but paginated at 100 rows and the API ignores a larger <c>limit</c> (measured
/// 2026-11-28: <c>?limit=1000</c> still answered 479 rows over several pages), so the pages are walked until the
/// reported total is reached. One request per page, through the shared Jolpica gate.
/// </para>
/// <para>
/// Coverage is not universal and must not be implied to be: seasons before 1994 answer with zero rows. The caller
/// labels the record with the first season that has data rather than calling the result "all time".
/// </para>
/// </remarks>
public sealed class JolpicaSeasonPolesClient
{
    private const int PageSize = 100;
    private const int MaxPages = 12;

    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client over a shared HTTP client and the Jolpica gate.</summary>
    public JolpicaSeasonPolesClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>Every pole of <paramref name="season"/>, oldest round first.</summary>
    public async Task<FetchResult<ImmutableArray<SeasonPole>>> GetSeasonPolesAsync(
        int season,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        var poles = ImmutableArray.CreateBuilder<SeasonPole>(24);
        var seen = 0;
        var total = int.MaxValue;

        for (var page = 0; page < MaxPages && seen < total; page++)
        {
            var loaded = await GetPageAsync(season, page * PageSize, cancellationToken).ConfigureAwait(false);

            if (loaded is not PolePage payload)
            {
                return loaded switch
                {
                    HttpFailure failure => failure,
                    RateLimited limited => limited,
                    _ => new HttpFailure(204, $"no qualifying published for {season}"),
                };
            }

            total = payload.Total;

            if (payload.Results == 0)
            {
                break;
            }

            poles.AddRange(payload.Poles);
            seen += payload.Results;
        }

        return poles.ToImmutable();
    }

    private async Task<FetchResult<PolePage>> GetPageAsync(
        int season,
        int offset,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.jolpi.ca/ergast/f1/{season}/qualifying.json?limit={PageSize}&offset={offset}");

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
            .DeserializeAsync(stream, FactsJsonContext.Default.JolpicaRaceDetailQualifyingPayload, cancellationToken)
            .ConfigureAwait(false);

        var data = payload?.MrData;
        var races = data?.RaceTable?.Races ?? [];
        var found = ImmutableArray.CreateBuilder<SeasonPole>(24);
        var results = 0;

        foreach (var race in races)
        {
            if (race.QualifyingResults is not { Count: > 0 } rows)
            {
                continue;
            }

            results += rows.Count;

            // Only the polesitter: position 1 is published as a string, and the fastest of the session is the one
            // whose time is on pole. No inference from grid position, because grids of older eras were not set by
            // qualifying at all.
            var pole = rows.Find(static row => row.Position == "1" || row.Position == "01");

            if (pole?.Driver is { } driver && int.TryParse(race.Round, CultureInfo.InvariantCulture, out var round))
            {
                found.Add(new SeasonPole(season, round, Name(driver)));
            }
        }

        var total = int.TryParse(data?.Total, CultureInfo.InvariantCulture, out var value) ? value : results;
        return new PolePage(found.ToImmutable(), results, total);
    }

    private static string Name(JolpicaDriverRef driver) =>
        string.Join(' ', new[] { driver.GivenName, driver.FamilyName }.Where(static part => !string.IsNullOrWhiteSpace(part)));

    private sealed record PolePage(ImmutableArray<SeasonPole> Poles, int Results, int Total);
}
