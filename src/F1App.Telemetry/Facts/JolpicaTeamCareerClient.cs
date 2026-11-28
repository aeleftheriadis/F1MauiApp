using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads a team's record across every name it raced under.
/// </summary>
/// <remarks>
/// Jolpica keeps one id per name, so a team's wins are the sum over its lineage's members — up to six one-row reads, and
/// one identity read for the name shown. Titles are not read here: the champions list already holds the constructor of
/// every season, and it is cached, so matching names against it is free.
/// </remarks>
public sealed class JolpicaTeamCareerClient
{
    private readonly HttpClient _http;
    private readonly RequestGate _gate;

    /// <summary>Creates the client.</summary>
    public JolpicaTeamCareerClient(HttpClient http, RequestGate gate)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);

        _http = http;
        _gate = gate;
    }

    /// <summary>The team's identity and its wins across the whole lineage.</summary>
    public async Task<FetchResult<TeamCareer>> GetAsync(string constructorId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(constructorId);

        var identity = await GetAsync(
            string.Create(CultureInfo.InvariantCulture,
                $"https://api.jolpi.ca/ergast/f1/constructors/{Uri.EscapeDataString(constructorId)}.json"),
            FactsJsonContext.Default.JolpicaConstructorIdentityPayload,
            cancellationToken).ConfigureAwait(false);

        if (identity is not JolpicaConstructorIdentityPayload table)
        {
            return Failure(identity, $"no constructor published for {constructorId}");
        }

        var entry = table.MrData?.ConstructorTable?.Constructors?.FirstOrDefault();

        if (entry?.ConstructorId is not { Length: > 0 } id)
        {
            return new HttpFailure(204, $"no constructor published for {constructorId}");
        }

        var lineage = TeamLineages.ForCanonical(id, entry.Name ?? id);
        var wins = 0;

        foreach (var name in lineage.Members)
        {
            // One row is enough: MRData.total is the count, and asking for rows would be a paged read per name.
            var row = await GetAsync(
                string.Create(CultureInfo.InvariantCulture,
                    $"https://api.jolpi.ca/ergast/f1/constructors/{Uri.EscapeDataString(name.Id)}/results/1.json?limit=1"),
                FactsJsonContext.Default.JolpicaSeasonResultsPayload,
                cancellationToken).ConfigureAwait(false);

            switch (row)
            {
                case JolpicaSeasonResultsPayload payload:
                    wins += ReadInt(payload.MrData?.Total) ?? 0;
                    break;

                // A name that never won answers with no races rather than a failure, so a count of zero is not an error.
                case HttpFailure { StatusCode: 204 }:
                    break;

                case HttpFailure failure:
                    return Failure(row, failure.Reason);

                case RateLimited limited:
                    return Failure(row, $"rate limited, retry in {limited.RetryAfterSeconds}s");

                default:
                    break;
            }
        }

        return new TeamCareer(
            lineage,
            entry.Name ?? id,
            entry.Nationality ?? string.Empty,
            wins);
    }

    /// <summary>
    /// Each lineage member's first and last season, for checking the table against the provider.
    /// </summary>
    /// <remarks>
    /// One read per member (the seasons endpoint is small). This is a diagnostic, used by
    /// <c>tools/lineage-check.cs</c>, not something a screen calls.
    /// </remarks>
    public async Task<FetchResult<IReadOnlyDictionary<string, (int First, int Last)>>> GetSeasonsAsync(
        string constructorId,
        CancellationToken cancellationToken)
    {
        var lineage = TeamLineages.For(constructorId) ?? TeamLineages.ForCanonical(constructorId, constructorId);
        var ranges = new Dictionary<string, (int First, int Last)>(StringComparer.Ordinal);

        foreach (var name in lineage.Members)
        {
            var seasons = await GetAsync(
                string.Create(CultureInfo.InvariantCulture,
                    $"https://api.jolpi.ca/ergast/f1/constructors/{Uri.EscapeDataString(name.Id)}/seasons.json?limit=100"),
                FactsJsonContext.Default.JolpicaDriverSeasonsPayload,
                cancellationToken).ConfigureAwait(false);

            if (seasons is not JolpicaDriverSeasonsPayload payload)
            {
                return seasons switch
                {
                    HttpFailure failure => failure,
                    RateLimited limited => limited,
                    _ => new HttpFailure(204, $"no seasons published for {name.Id}"),
                };
            }

            var years = (payload.MrData?.SeasonTable?.Seasons ?? [])
                .Select(static season => ReadInt(season.Season))
                .Where(static season => season is not null)
                .Select(static season => season!.Value)
                .ToArray();

            if (years.Length == 0)
            {
                continue;
            }

            ranges[name.Id] = (years.Min(), years.Max());
        }

        return ranges;
    }

    private static FetchResult<TeamCareer> Failure<T>(FetchResult<T> result, string reason) =>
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
