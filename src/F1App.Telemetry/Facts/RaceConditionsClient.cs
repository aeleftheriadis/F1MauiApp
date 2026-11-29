using System.Globalization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>The conditions a race was held in, from the session's own weather samples.</summary>
/// <param name="Summary">One line: air, track, humidity, wind and whether it was wet.</param>
/// <param name="Samples">How many samples the session published.</param>
/// <param name="LastSample">When the last sample was taken, which is what the summary describes.</param>
public sealed record RaceConditions(string Summary, int Samples, DateTimeOffset? LastSample);

/// <summary>
/// Reads the weather a race was run in, by finding the session on that date.
/// </summary>
/// <remarks>
/// <para>
/// Two requests: the season's sessions, then that session's weather. The app holds no OpenF1 session key for an archived
/// race, so the session is matched on its date — the same seam the circuit page uses.
/// </para>
/// <para>
/// **Coverage starts in 2023**, so a 1974 race has no weather to show and the caller says which era it is rather than
/// drawing an empty panel. OpenF1 also answers 401 while a session is live, which is reported as itself.
/// </para>
/// </remarks>
public sealed class RaceConditionsClient
{
    /// <summary>The first season OpenF1 publishes weather for.</summary>
    private const int FirstWeatherSeason = 2023;

    private readonly OpenF1Client _client;

    /// <summary>Creates the client.</summary>
    public RaceConditionsClient(OpenF1Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>The race's conditions, or the reason there are none.</summary>
    public async Task<FetchResult<RaceConditions>> GetAsync(
        int season,
        DateOnly raceDate,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        // OpenF1 refuses a year before it started with an exception, not an empty answer. Asking it would take the whole
        // race page down for any pre-2023 race, so the era is answered here instead.
        if (season < FirstWeatherSeason)
        {
            return new HttpFailure(204, $"weather begins in {FirstWeatherSeason}");
        }

        var sessions = await _client.GetSeasonSessionsAsync(season, cancellationToken).ConfigureAwait(false);

        if (sessions is not System.Collections.Immutable.ImmutableArray<OpenF1Session> published)
        {
            return sessions switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new HttpFailure(204, $"no sessions published for {season}"),
            };
        }

        // The race session is the one that starts on the race's own date; a sprint weekend still has exactly one.
        var race = published.FirstOrDefault(session =>
            session.SessionName == "Race"
            && session.DateStart is { } start
            && DateOnly.FromDateTime(start.UtcDateTime) == raceDate);

        if (race is null)
        {
            return new HttpFailure(204, "no session published for that race date");
        }

        var weather = await _client.GetWeatherAsync(race.SessionKey, cancellationToken).ConfigureAwait(false);

        if (weather is not System.Collections.Immutable.ImmutableArray<OpenF1Weather> samples || samples.Length == 0)
        {
            return weather switch
            {
                HttpFailure failure => failure,
                RateLimited limited => limited,
                _ => new HttpFailure(204, "no weather published for that session"),
            };
        }

        var latest = samples.MaxBy(static sample => sample.Date)!;

        var conditions = new TrackConditions(
            latest.AirTemperature,
            latest.TrackTemperature,
            latest.Humidity,
            latest.Rainfall is not null and not 0,
            latest.WindSpeed);

        return new RaceConditions(
            string.Create(CultureInfo.InvariantCulture, $"{conditions.Describe()} · {samples.Length} samples"),
            samples.Length,
            latest.Date);
    }
}
