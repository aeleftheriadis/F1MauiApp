using System.Collections.Immutable;
using System.Text.Json;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Resolves an independently sourced race against the Jolpica calendar before navigation.</summary>
public sealed class ArchiveRaceDetailResolver(IRaceCalendarStore calendar)
{
    /// <summary>Returns a Jolpica round only for a unique match in the same season on the UTC race date.</summary>
    public async Task<int?> ResolveRoundAsync(int season, DateOnly raceDate, CancellationToken cancellationToken)
    {
        try
        {
            var result = await calendar.GetSeasonAsync(season, refresh: false, cancellationToken).ConfigureAwait(false);
            if (result is not ImmutableArray<RaceWeekend> races || races.IsDefaultOrEmpty)
            {
                return null;
            }

            int? round = null;
            foreach (var race in races)
            {
                if (race.Season != season || DateOnly.FromDateTime(race.RaceStart.UtcDateTime) != raceDate)
                {
                    continue;
                }

                if (round.HasValue || race.Round <= 0)
                {
                    return null;
                }

                round = race.Round;
            }

            return round;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }
}
