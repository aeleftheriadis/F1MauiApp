using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Services;

/// <summary>What a session's surroundings say: the conditions and the race-control strip.</summary>
/// <param name="Conditions">One line of weather, empty when the session published none.</param>
/// <param name="RaceControl">The messages worth showing, flags first, then newest.</param>
public sealed record SessionContext(string Conditions, string RaceControl);

/// <summary>
/// Reads the two OpenF1 feeds that explain the numbers on a timing screen.
/// </summary>
/// <remarks>
/// Shared by the Pit wall and the Timing tower so a yellow flag reads the same on both. Two requests per session, done
/// once per screen rather than per tick: conditions and control messages are session context, not telemetry.
/// </remarks>
public sealed class SessionContextService
{
    private readonly OpenF1Client _client;

    /// <summary>Creates the service.</summary>
    public SessionContextService(OpenF1Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>Reads the session's conditions and its most telling race-control messages.</summary>
    /// <param name="sessionKey">OpenF1 session key.</param>
    /// <param name="maxMessages">How many messages to keep.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public async Task<SessionContext> GetAsync(int sessionKey, int maxMessages, CancellationToken cancellationToken)
    {
        var weather = await _client.GetWeatherAsync(sessionKey, cancellationToken).ConfigureAwait(false);
        var control = await _client.GetRaceControlAsync(sessionKey, cancellationToken).ConfigureAwait(false);

        return new SessionContext(
            Describe(weather),
            Describe(control, maxMessages));
    }

    private static string Describe(FetchResult<ImmutableArray<OpenF1Weather>> loaded)
    {
        if (loaded is not ImmutableArray<OpenF1Weather> samples || samples.IsEmpty)
        {
            // No weather published for this session: say nothing rather than show a blank line.
            return string.Empty;
        }

        var latest = samples.MaxBy(static sample => sample.Date)!;

        return new TrackConditions(
            latest.AirTemperature,
            latest.TrackTemperature,
            latest.Humidity,
            latest.Rainfall is not null and not 0,
            latest.WindSpeed).Describe();
    }

    private static string Describe(FetchResult<ImmutableArray<OpenF1RaceControl>> loaded, int maxMessages)
    {
        if (loaded is not ImmutableArray<OpenF1RaceControl> events || events.IsEmpty)
        {
            return string.Empty;
        }

        var lines = events
            .Where(static item => !string.IsNullOrWhiteSpace(item.Message))
            .OrderBy(static item => Priority(item))
            .ThenByDescending(static item => item.Date)
            .Take(maxMessages)
            .Select(item => new RaceControlEvent(
                item.Category ?? string.Empty,
                item.Flag ?? string.Empty,
                item.Message!,
                item.LapNumber).Describe())
            .ToArray();

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Lower sorts first: a yellow or a safety car outranks routine traffic.</summary>
    /// <remarks>
    /// "CLEAR" is itself a flag value, so ranking anything with a flag at the top filled the strip with
    /// "CLEAR IN TRACK SECTOR" — the same four lines a screenshot showed before this ordering existed.
    /// Clearing a sector is housekeeping, not news; a yellow is.
    /// </remarks>
    private static int Priority(OpenF1RaceControl item)
    {
        var flag = item.Flag?.Trim().ToUpperInvariant();

        if (flag is "CLEAR" or null or "")
        {
            return item.Category switch
            {
                "SafetyCar" => 0,
                "SessionStatus" => 1,
                "Flag" => 3,
                _ => 2,
            };
        }

        // Any other flag: yellow, double yellow, red, chequered, black and white - all worth showing first.
        return 0;
    }
}
