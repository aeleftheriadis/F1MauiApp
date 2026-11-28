using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads a driver's career from Jolpica: who they are, how many they won, when they raced, when they were champion.
/// </summary>
/// <remarks>
/// Three small requests, none paged: the driver, their seasons, and the one-row <c>results/1</c> answer whose
/// <c>total</c> is the win count. Career results are 254 rows for a modern driver — a deliberate read, not part of
/// opening a page. Titles are deliberately absent: both <c>/driverStandings/1.json</c> and a cross-season
/// <c>/driverStandings.json</c> fail (400 — the second demands <c>season_year</c>), so a title count would cost one
/// request per season. The caller fills <see cref="DriverCareer.TitleSeasons"/> from what it already has, or leaves
/// it empty rather than claiming zero.
/// </remarks>
public sealed class JolpicaDriverCareerClient
{
    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client.</summary>
    public JolpicaDriverCareerClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>The driver's career, or the first failure in reading it.</summary>
    public async Task<FetchResult<DriverCareer>> GetAsync(string driverId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driverId);

        var escaped = Uri.EscapeDataString(driverId);
        var baseUrl = "https://api.jolpi.ca/ergast/f1";

        var profile = await GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"{baseUrl}/drivers/{escaped}.json"),
            FactsJsonContext.Default.JolpicaSeasonDriversPayload,
            cancellationToken).ConfigureAwait(false);

        if (profile is not JolpicaSeasonDriversPayload driver)
        {
            return Failure(profile, $"no driver published for {driverId}");
        }

        var seasons = await GetAsync(
            $"{baseUrl}/drivers/{escaped}/seasons.json?limit=100",
            FactsJsonContext.Default.JolpicaDriverSeasonsPayload,
            cancellationToken).ConfigureAwait(false);

        if (seasons is not JolpicaDriverSeasonsPayload seasonTable)
        {
            return Failure(seasons, $"no seasons published for {driverId}");
        }

        // One row is enough: MRData.total is the count of wins, and asking for rows would be a paged read.
        var wins = await GetAsync(
            $"{baseUrl}/drivers/{escaped}/results/1.json?limit=1",
            FactsJsonContext.Default.JolpicaSeasonResultsPayload,
            cancellationToken).ConfigureAwait(false);

        if (wins is not JolpicaSeasonResultsPayload winTable)
        {
            return Failure(wins, $"no wins published for {driverId}");
        }

        var entry = driver.MrData?.DriverTable?.Drivers?.FirstOrDefault();

        if (entry?.DriverId is not { Length: > 0 } id)
        {
            return new HttpFailure(204, $"no driver published for {driverId}");
        }

        return new DriverCareer(
            new DriverProfile(
                id,
                entry.Code ?? string.Empty,
                int.TryParse(entry.PermanentNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
                    ? number
                    : null,
                Join(entry.GivenName, entry.FamilyName),
                entry.Nationality ?? string.Empty,
                DateOnly.TryParse(entry.DateOfBirth, CultureInfo.InvariantCulture, out var born) ? born : default),
            ReadInt(winTable.MrData?.Total) ?? 0,
            [.. (seasonTable.MrData?.SeasonTable?.Seasons ?? [])
                .Select(static season => ReadInt(season.Season))
                .Where(static season => season is not null)
                .Select(static season => season!.Value)
                .Order()],
            []);
    }

    private static string Join(string? given, string? family) =>
        string.Join(' ', new[] { given, family }.Where(static part => !string.IsNullOrWhiteSpace(part)));

    private static FetchResult<DriverCareer> Failure<T>(FetchResult<T> result, string reason) =>
        result switch
        {
            HttpFailure failure => failure,
            RateLimited limited => limited,
            _ => new HttpFailure(204, reason),
        };

    private static int? ReadInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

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
}
