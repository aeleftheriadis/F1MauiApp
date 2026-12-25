using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Loads a race's full OpenF1 position series for the position-changes chart.
/// </summary>
/// <remarks>
/// <para>
/// Three requests at most through the shared <see cref="OpenF1Client"/> and its gate/payload cache: the season's
/// sessions to resolve the race session by its UTC date (an archived race holds no OpenF1 key), then the session's
/// positions, then its drivers for tricodes and team colours. The same date join is used for weather.
/// </para>
/// <para>
/// OpenF1 publishes positions from 2023 onwards and answers 401 while a live session restricts anonymous access;
/// both are reported as their own unavailable reason rather than asking the provider for pre-2023 data.
/// </para>
/// </remarks>
public sealed class PositionChartService
{
    /// <summary>The first season OpenF1 publishes position samples for.</summary>
    private const int FirstPositionSeason = 2023;

    private readonly OpenF1Client _client;

    /// <summary>Creates the service over the shared OpenF1 client.</summary>
    public PositionChartService(OpenF1Client client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>The race's position series, or the reason there is none.</summary>
    /// <param name="season">Race season.</param>
    /// <param name="raceDate">Race date in UTC, used to find the race session.</param>
    /// <param name="cancellationToken">Cancels the session, position and driver reads.</param>
    public async Task<FetchResult<PositionChartData>> GetAsync(
        int season,
        DateOnly raceDate,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        if (season < FirstPositionSeason)
        {
            return new NothingPublished(
                $"position changes unavailable: OpenF1 position data begins in {FirstPositionSeason}");
        }

        var sessions = await _client.GetSeasonSessionsAsync(season, cancellationToken).ConfigureAwait(false);

        if (sessions is not ImmutableArray<OpenF1Session> published)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<OpenF1Session>, PositionChartData>(sessions);
        }

        var race = published.FirstOrDefault(session =>
            session.SessionName == "Race"
            && session.DateStart is { } start
            && DateOnly.FromDateTime(start.UtcDateTime) == raceDate);

        if (race is null)
        {
            return new NothingPublished("position changes unavailable: no OpenF1 race session published for that date");
        }

        var positions = await _client.GetPositionsAsync(race.SessionKey, cancellationToken).ConfigureAwait(false);

        if (positions is not ImmutableArray<OpenF1Position> samples)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<OpenF1Position>, PositionChartData>(positions);
        }

        if (samples.IsEmpty)
        {
            return new NothingPublished("position changes unavailable: no position samples published for that session");
        }

        var drivers = await _client.GetDriversAsync(race.SessionKey, cancellationToken).ConfigureAwait(false);

        if (drivers is not ImmutableArray<OpenF1Driver> identities)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<OpenF1Driver>, PositionChartData>(drivers);
        }

        var chart = PositionChartBuilder.Build(samples, identities);

        return chart.IsEmpty
            ? new NothingPublished("position changes unavailable: no usable position samples published for that session")
            : chart;
    }
}
