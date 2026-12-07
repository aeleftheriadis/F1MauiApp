using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Where a circuit is, on the terms Jolpica publishes: a name, a town, a country and a coordinate.
/// </summary>
/// <remarks>
/// The track's shape is not here — Jolpica has no geometry, and the outline on the Track screen comes from a car's GPS
/// loop through OpenF1. So this record is the venue's identity, and nothing on the page pretends to be its layout.
/// </remarks>
/// <param name="Id">Jolpica circuit id, e.g. <c>silverstone</c>.</param>
/// <param name="Name">Circuit name, as published.</param>
/// <param name="Locality">Town or city, empty when the payload omits it.</param>
/// <param name="Country">Country, as published.</param>
/// <param name="Latitude">Latitude in degrees, null when absent.</param>
/// <param name="Longitude">Longitude in degrees, null when absent.</param>
public sealed record CircuitRecord(
    string Id,
    string Name,
    string Locality,
    string Country,
    double? Latitude,
    double? Longitude);

/// <summary>
/// Resolves the circuit a race was held at, then reads that circuit's identity.
/// </summary>
/// <remarks>
/// The app never holds a Jolpica circuit id: the Track screen works by race date, and so does this. One calendar read
/// (which the season screens already make) plus one identity read — the winners come from the cached circuit history.
/// </remarks>
public sealed class JolpicaCircuitRecordClient
{
    private readonly JolpicaClient _calendar;
    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client.</summary>
    public JolpicaCircuitRecordClient(JolpicaClient calendar, HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _calendar = calendar;
        _http = http;
        _gate = gate;
    }

    /// <summary>The circuit of the race held on <paramref name="raceDate"/> in <paramref name="season"/>.</summary>
    public async Task<FetchResult<CircuitRecord>> GetForRaceDateAsync(
        int season,
        DateOnly raceDate,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        var calendar = await _calendar.GetSeasonAsync(season, cancellationToken).ConfigureAwait(false);

        if (calendar is not ImmutableArray<RaceWeekend> races)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<RaceWeekend>, CircuitRecord>(calendar);
        }

        var race = races.FirstOrDefault(
            candidate => DateOnly.FromDateTime(candidate.RaceStart.UtcDateTime) == raceDate);

        if (race is null)
        {
            return new NothingPublished("no calendar entry matches that race date");
        }

        return await GetAsync(race.Circuit.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>One circuit's identity by Jolpica id.</summary>
    public async Task<FetchResult<CircuitRecord>> GetAsync(string circuitId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"https://api.jolpi.ca/ergast/f1/circuits/{Uri.EscapeDataString(circuitId)}.json");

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
            .DeserializeAsync(stream, FactsJsonContext.Default.JolpicaCircuitPayload, cancellationToken)
            .ConfigureAwait(false);

        var entries = payload?.MrData?.CircuitTable?.Circuits;
        if (entries is { Count: 0 })
        {
            return new NothingPublished($"no circuit published for {circuitId}");
        }

        var circuit = entries?.FirstOrDefault();
        if (circuit?.CircuitId is not { Length: > 0 } id)
        {
            return new HttpFailure(502, "unusable Jolpica circuit payload");
        }

        return new CircuitRecord(
            id,
            circuit.CircuitName ?? id,
            circuit.Location?.Locality ?? string.Empty,
            circuit.Location?.Country ?? string.Empty,
            ReadDouble(circuit.Location?.Lat),
            ReadDouble(circuit.Location?.Long));
    }

    private static double? ReadDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
}

/// <summary>Jolpica's payload for <c>/circuits/{id}.json</c>.</summary>
internal sealed record JolpicaCircuitPayload(
    [property: JsonPropertyName("MRData")] JolpicaCircuitData? MrData);

internal sealed record JolpicaCircuitData(
    [property: JsonPropertyName("CircuitTable")] JolpicaCircuitTable? CircuitTable);

internal sealed record JolpicaCircuitTable(
    [property: JsonPropertyName("Circuits")] List<JolpicaCircuitEntry>? Circuits);

internal sealed record JolpicaCircuitEntry(
    [property: JsonPropertyName("circuitId")] string? CircuitId,
    [property: JsonPropertyName("circuitName")] string? CircuitName,
    [property: JsonPropertyName("Location")] JolpicaCircuitLocation? Location);

internal sealed record JolpicaCircuitLocation(
    [property: JsonPropertyName("lat")] string? Lat,
    [property: JsonPropertyName("long")] string? Long,
    [property: JsonPropertyName("locality")] string? Locality,
    [property: JsonPropertyName("country")] string? Country);
