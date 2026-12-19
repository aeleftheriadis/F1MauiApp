using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>Opens an Archive race from an already-cached OpenF1 race session result.</summary>
/// <remarks>
/// Cache-only on purpose: opening Archive must not spend an OpenF1 request when the result is absent.
/// The race session is matched by UTC race date, never by round or display name.
/// </remarks>
public sealed class OpenF1RaceDetailSource
{
    private readonly SqlitePayloadCache? _cache;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the source; a null cache means it cannot answer.</summary>
    public OpenF1RaceDetailSource(SqlitePayloadCache? cache, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _cache = cache;
        _timeProvider = timeProvider;
    }

    /// <summary>Returns a verified local OpenF1 detail for the exact race date, or null when absent.</summary>
    public async Task<RaceDetail?> TryCachedAsync(
        int season,
        int round,
        DateOnly raceDate,
        string raceName,
        string circuitName,
        CancellationToken cancellationToken)
    {
        if (_cache is null || season < 2023)
        {
            return null;
        }

        var now = _timeProvider.GetUtcNow();
        var sessionsBody = await _cache.ReadAsync(
            string.Create(CultureInfo.InvariantCulture, $"sessions?year={season}"),
            now,
            SqlitePayloadCache.LifetimeFor("sessions?year="),
            cancellationToken).ConfigureAwait(false);
        var sessions = Parse<List<OpenF1Session>>(sessionsBody, OpenF1JsonContext.Default.ListOpenF1Session);
        if (sessions is null)
        {
            return null;
        }

        var matches = sessions
            .Where(static session => session.DateStart is not null)
            .Where(session => DateOnly.FromDateTime(session.DateStart!.Value.UtcDateTime) == raceDate)
            .Where(static session =>
                (session.SessionType?.Contains("Race", StringComparison.OrdinalIgnoreCase) ?? false)
                || (session.SessionName?.Contains("Race", StringComparison.OrdinalIgnoreCase) ?? false))
            .ToArray();
        if (matches.Length != 1)
        {
            return null;
        }

        var sessionKey = matches[0].SessionKey;
        var resultsBody = await _cache.ReadAsync(
                string.Create(CultureInfo.InvariantCulture, $"session_result?session_key={sessionKey}"),
                now,
                SqlitePayloadCache.LifetimeFor("session_result?session_key="),
                cancellationToken).ConfigureAwait(false);
        var results = Parse<List<OpenF1SessionResult>>(resultsBody, OpenF1JsonContext.Default.ListOpenF1SessionResult);
        if (results is not { Count: > 0 })
        {
            return null;
        }

        var driversBody = await _cache.ReadAsync(
            string.Create(CultureInfo.InvariantCulture, $"drivers?session_key={sessionKey}"),
            now,
            SqlitePayloadCache.LifetimeFor("drivers?session_key="),
            cancellationToken).ConfigureAwait(false);
        var drivers = Parse<List<OpenF1Driver>>(driversBody, OpenF1JsonContext.Default.ListOpenF1Driver) ?? [];
        var byNumber = drivers.GroupBy(static driver => driver.DriverNumber)
            .ToDictionary(static group => group.Key, static group => group.First());

        var classification = results
            .OrderBy(static row => row.Position ?? int.MaxValue)
            .ThenBy(static row => row.DriverNumber)
            .Select(row => new RaceClassificationRow(
                Position: row.Position?.ToString(CultureInfo.InvariantCulture) ?? "?",
                DriverName: byNumber.TryGetValue(row.DriverNumber, out var driver)
                    ? driver.FullName ?? driver.Acronym ?? $"Car {row.DriverNumber}"
                    : $"Car {row.DriverNumber}",
                Constructor: byNumber.TryGetValue(row.DriverNumber, out driver) && !string.IsNullOrWhiteSpace(driver.TeamName)
                    ? driver.TeamName
                    : "Unknown team",
                Grid: null,
                Laps: row.NumberOfLaps,
                Points: row.Points ?? 0,
                Status: row.Disqualified == true ? "DSQ" : row.DidNotStart == true ? "DNS" : row.DidNotFinish == true ? "DNF" : "Finished"))
            .ToImmutableArray();

        return new RaceDetail(
            season,
            round,
            raceName,
            circuitName,
            raceDate,
            classification,
            [],
            [])
        {
            QualifyingUnavailable = true,
            PitStopsUnavailable = true,
            Source = "OpenF1 cached session result",
        };
    }

    private static T? Parse<T>(string? body, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(body, typeInfo);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
