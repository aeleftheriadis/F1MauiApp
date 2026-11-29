using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;

namespace F1App.Telemetry.Providers;

/// <summary>One round on the calendar, with the sessions it publishes.</summary>
public sealed record BlacktopEvent(
    string Id,
    string Name,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string Status,
    string CircuitName,
    string City,
    string Country,
    ImmutableArray<BlacktopSession> Sessions);

/// <summary>
/// One session of a round: what is needed to ask for its results. <c>StartsAt</c> and <c>EndsAt</c> are the
/// published <c>startTime</c> and <c>endTime</c>, null when the field is absent or unreadable: a null end means the
/// provider published no end, which is not the same as a session that ends the moment it starts. A consumer that
/// needs a window has to refuse the slot rather than close it at <c>StartsAt</c>.
/// </summary>
public sealed record BlacktopSession(
    string Id,
    string Name,
    string Type,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    string Status);

/// <summary>One row of a session classification.</summary>
public sealed record BlacktopResultRow(
    int Position,
    string DriverName,
    string DriverCode,
    string? TeamName,
    TimeSpan? LapTime,
    int Laps,
    string? Status);

/// <summary>
/// A keyed, free-tier client for Blacktop's motorsport API.
/// </summary>
/// <remarks>
/// <para>
/// Measured 2026-11-28 against a free-plan key: <c>/v1/formula1/events</c> (with a full session schedule on every
/// round), <c>/drivers</c>, <c>/teams</c>, <c>/seasons</c>, <c>/standings/drivers</c>, <c>/standings/teams</c> and
/// <c>/events/{id}/sessions/{id}/results</c> answer <c>200</c>. <c>lap-times</c>, <c>lap-chart</c>,
/// <c>telemetry/…</c> and <c>live/sessions/…/timing</c> answer <c>402 "This endpoint requires a paid plan"</c>
/// with <c>requiredTier: hobby</c>. So the free plan replaces a timetable and a classification, not a live tower.
/// </para>
/// <para>
/// Two shape traps, both measured: <c>?year=</c> filters while <c>?season=</c> is silently ignored (1210 rows
/// either way), and <c>/standings/drivers</c> returns a bare array where every other endpoint returns
/// <c>{ data, meta }</c>.
/// </para>
/// <para>
/// The key arrives through the constructor and is never logged, never written, and never part of a URL: a
/// sideloaded open-source app cannot keep a secret, so the app must not ship one (see AGENTS.md). This client is
/// for a caller that owns the key - a local tool, or a proxy that holds it.
/// </para>
/// </remarks>
public sealed class BlacktopClient
{
    private const string DefaultBaseAddress = "https://api.ocblacktop.com/v1/";
    private readonly HttpClient _http;
    private readonly RequestGate _gate;
    private readonly string? _apiKey;
    private readonly string _baseAddress;
    private readonly string? _proxyToken;

    /// <summary>Creates a client; a null <paramref name="apiKey"/> makes every call answer "no key".</summary>
    /// <param name="http">Shared HTTP client.</param>
    /// <param name="gate">Pacing gate: the free plan allows 60 requests a minute.</param>
    /// <param name="apiKey">
    /// The <c>x-api-key</c> value, or null. With a <paramref name="proxyBaseAddress"/> this is the proxy's own token
    /// instead, and the provider key stays on the server that hosts it.
    /// </param>
    /// <param name="proxyBaseAddress">
    /// Base address of a personal proxy, e.g. <c>https://blacktop-proxy.example.workers.dev/</c>. Requests then carry
    /// <c>x-proxy-token</c> rather than <c>x-api-key</c>, which is the whole point: the provider key never reaches the
    /// device.
    /// </param>
    public BlacktopClient(
        HttpClient http,
        RequestGate gate,
        string? apiKey,
        string? proxyBaseAddress = null)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
        _apiKey = string.IsNullOrWhiteSpace(apiKey) ? null : apiKey;
        _proxyToken = string.IsNullOrWhiteSpace(proxyBaseAddress) ? null : _apiKey;
        _baseAddress = string.IsNullOrWhiteSpace(proxyBaseAddress)
            ? DefaultBaseAddress
            : proxyBaseAddress.EndsWith('/') ? proxyBaseAddress : proxyBaseAddress + "/";
    }

    /// <summary>True when a key was supplied, so a caller can skip the request entirely.</summary>
    public bool HasKey => _apiKey is not null;

    /// <summary>Every Formula 1 round of <paramref name="year"/>, each with its published session schedule.</summary>
    public async Task<FetchResult<ImmutableArray<BlacktopEvent>>> GetFormulaOneEventsAsync(
        int year,
        CancellationToken cancellationToken)
    {
        var loaded = await GetPageAsync(
            $"formula1/events?year={year}&limit=100",
            cancellationToken).ConfigureAwait(false);

        return loaded switch
        {
            BlacktopPagePayload page => (page.Data ?? [])
                .Select(static row => new BlacktopEvent(
                    row.Id ?? string.Empty,
                    row.Name ?? string.Empty,
                    ReadDate(row.DateStart),
                    ReadDate(row.DateEnd),
                    row.Status ?? "unknown",
                    row.Location?.Name ?? string.Empty,
                    row.Location?.City ?? string.Empty,
                    row.Location?.Country?.Name ?? string.Empty,
                    ReadSessions(row.Schedule)))
                .ToImmutableArray(),
            HttpFailure failure => failure,
            RateLimited limited => limited,
            _ => new HttpFailure(204, $"no Formula 1 events published for {year}"),
        };
    }

    /// <summary>One session's classification, exactly as the provider publishes it.</summary>
    public async Task<FetchResult<ImmutableArray<BlacktopResultRow>>> GetSessionResultsAsync(
        string eventId,
        string sessionId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        if (_apiKey is null)
        {
            return NoKey();
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            _proxyToken is null
                ? $"{_baseAddress}formula1/events/{Uri.EscapeDataString(eventId)}/sessions/{Uri.EscapeDataString(sessionId)}/results"
                : $"{_baseAddress}f1/results?event={Uri.EscapeDataString(eventId)}&session={Uri.EscapeDataString(sessionId)}");
        Authorize(request);

        try
        {
            using var response = await _http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return new HttpFailure((int)response.StatusCode, response.ReasonPhrase ?? "request failed");
            }

            await using var stream = await response.Content
                .ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false);

            var rows = await JsonSerializer
                .DeserializeAsync(stream, BlacktopJsonContext.Default.ListBlacktopResultRowPayload, cancellationToken)
                .ConfigureAwait(false);

            return rows is null
                ? new HttpFailure(204, "no classification published for that session")
                : rows.Select(ToResultRow).ToImmutableArray();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return new HttpFailure(0, exception.Message);
        }
    }

    private async Task<FetchResult<BlacktopPagePayload>> GetPageAsync(string path, CancellationToken cancellationToken)
    {
        if (_apiKey is null)
        {
            return NoKey();
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            _proxyToken is null ? _baseAddress + path : _baseAddress + ProxyPath(path));
        Authorize(request);

        try
        {
            using var response = await _http
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return new HttpFailure((int)response.StatusCode, response.ReasonPhrase ?? "request failed");
            }

            await using var stream = await response.Content
                .ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false);

            var page = await JsonSerializer
                .DeserializeAsync(stream, BlacktopJsonContext.Default.BlacktopPagePayload, cancellationToken)
                .ConfigureAwait(false);

            return page is null
                ? new HttpFailure(204, "empty payload")
                : page;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return new HttpFailure(0, exception.Message);
        }
    }

    /// <summary>Sends the provider key directly, or the proxy's token when a proxy is configured.</summary>
    private void Authorize(HttpRequestMessage request) =>
        request.Headers.Add(_proxyToken is null ? "x-api-key" : "x-proxy-token", _apiKey);

    /// <summary>Maps a provider path onto the proxy's smaller public surface, or throws when it has none.</summary>
    private static string ProxyPath(string path) =>
        path.StartsWith("formula1/events?", StringComparison.Ordinal)
            ? "f1/events?" + path["formula1/events?".Length..].Replace("&limit=100", string.Empty, StringComparison.Ordinal)
            : path switch
            {
                "formula1/drivers" => "f1/drivers",
                "formula1/teams" => "f1/teams",
                "formula1/standings/drivers" => "f1/standings/drivers",
                "formula1/standings/teams" => "f1/standings/teams",
                _ => throw new InvalidOperationException($"the proxy does not expose '{path}'"),
            };

    private static HttpFailure NoKey() =>
        new(403, "no Blacktop key configured: this source is opt-in and the app ships none");

    private static ImmutableArray<BlacktopSession> ReadSessions(List<BlacktopSessionRow>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return [];
        }

        var sessions = ImmutableArray.CreateBuilder<BlacktopSession>(rows.Count);

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Name))
            {
                continue;
            }

            sessions.Add(new BlacktopSession(
                row.Id,
                row.Name,
                row.Type ?? "unknown",
                ReadTime(row.StartTime),
                ReadTime(row.EndTime),
                row.Status ?? "unknown"));
        }

        return sessions.ToImmutable();
    }

    private static DateTimeOffset? ReadTime(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, out var time) ? time : null;

    private static DateOnly ReadDate(string? value) =>
        DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var date) ? date : default;

    private static BlacktopResultRow ToResultRow(BlacktopResultRowPayload row)
    {
        var name = string.Join(
            ' ',
            new[] { row.Driver?.FirstName, row.Driver?.LastName }.Where(static part => !string.IsNullOrWhiteSpace(part)));

        return new BlacktopResultRow(
            int.TryParse(row.Position, CultureInfo.InvariantCulture, out var position) ? position : 0,
            name,
            row.Driver?.Tla ?? row.Driver?.Code ?? string.Empty,
            row.Team?.Name,
            ParseLapTime(row.LapTime),
            row.Laps ?? 0,
            row.Status);
    }

    /// <summary>Reads <c>1:27:39.624</c> and <c>1:18.234</c> alike; anything else is no time at all.</summary>
    private static TimeSpan? ParseLapTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.Contains(':', StringComparison.Ordinal))
        {
            return null;
        }

        return TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
    }

}

internal sealed record BlacktopPagePayload(
    [property: JsonPropertyName("data")] List<BlacktopEventPayload>? Data);

internal sealed record BlacktopEventPayload(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("dateStart")] string? DateStart,
    [property: JsonPropertyName("dateEnd")] string? DateEnd,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("location")] BlacktopLocationPayload? Location,
    [property: JsonPropertyName("schedule")] List<BlacktopSessionRow>? Schedule);

internal sealed record BlacktopLocationPayload(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("city")] string? City,
    [property: JsonPropertyName("country")] BlacktopCountryPayload? Country);

internal sealed record BlacktopCountryPayload([property: JsonPropertyName("name")] string? Name);

internal sealed record BlacktopSessionRow(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("startTime")] string? StartTime,
    [property: JsonPropertyName("endTime")] string? EndTime,
    [property: JsonPropertyName("status")] string? Status);

internal sealed record BlacktopResultRowPayload(
    [property: JsonPropertyName("position")] string? Position,
    [property: JsonPropertyName("lapTime")] string? LapTime,
    [property: JsonPropertyName("laps")] int? Laps,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("driver")] BlacktopDriverPayload? Driver,
    [property: JsonPropertyName("team")] BlacktopTeamPayload? Team);

internal sealed record BlacktopDriverPayload(
    [property: JsonPropertyName("firstName")] string? FirstName,
    [property: JsonPropertyName("lastName")] string? LastName,
    [property: JsonPropertyName("tla")] string? Tla,
    [property: JsonPropertyName("code")] string? Code);

internal sealed record BlacktopTeamPayload([property: JsonPropertyName("name")] string? Name);

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(BlacktopPagePayload))]
[JsonSerializable(typeof(List<BlacktopEventPayload>))]
[JsonSerializable(typeof(List<BlacktopResultRowPayload>))]
internal sealed partial class BlacktopJsonContext : JsonSerializerContext;
