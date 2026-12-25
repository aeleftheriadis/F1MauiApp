using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One driver's total under the normalised current-points rule.</summary>
/// <param name="DriverId">Jolpica's stable driver id.</param>
/// <param name="DriverName">Latest published display name for the driver.</param>
/// <param name="Points">Normalised points.</param>
/// <param name="ClassifiedFinishes">Classification rows that counted as a finish, including zero-point finishes.</param>
public sealed record NormalisedPointsRow(
    string DriverId,
    string DriverName,
    int Points,
    int ClassifiedFinishes);

/// <summary>Normalised points totals and how much of the archived races they cover.</summary>
/// <param name="Rows">Driver totals, points descending then display name and id; equal points remain equal.</param>
/// <param name="CoveredSeasons">Vault seasons with at least one cached classification row.</param>
/// <param name="TotalSeasons">Distinct seasons in the vault.</param>
/// <param name="CoveredRaces">Vault races with at least one cached classification row.</param>
/// <param name="TotalRaces">Races in the vault.</param>
public sealed record NormalisedPointsTable(
    ImmutableArray<NormalisedPointsRow> Rows,
    int CoveredSeasons,
    int TotalSeasons,
    int CoveredRaces,
    int TotalRaces)
{
    /// <summary>True when at least one cached classification row contributed a driver total.</summary>
    public bool IsAvailable => !Rows.IsDefaultOrEmpty;

    /// <summary>Vault seasons whose classifications are not cached at all.</summary>
    public int MissingSeasons => TotalSeasons - CoveredSeasons;

    /// <summary>Vault races whose classifications are not cached.</summary>
    public int MissingRaces => TotalRaces - CoveredRaces;
}

/// <summary>
/// Scores cached Grand Prix classifications under the current Formula 1 points system for comparison.
/// </summary>
/// <remarks>
/// <para>
/// Rule (2026): 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 for classified P1–P10; there is no fastest-lap point.
/// A row scores only when <see cref="StatusClassifier.IsFinish"/> accepts the published status and a positive
/// position is published. DNS/DNQ/DSQ/DNF and other non-classified entries score 0, and a driver with only
/// non-classified rows still appears at 0 points.
/// </para>
/// <para>
/// Coverage is counted over the vault's Grand Prix races: a race counts when it has at least one cached
/// classification row. Cached <c>season_results</c> rows carry no sprint classifications, so normalised totals cover
/// Grand Prix classifications only; opening or changing the view never requests anything and never writes over
/// official results. Shared drives follow each driver's published classification row without inventing car-level
/// deduplication. Ordering is points descending, then driver display name and id ordinal; equal points stay equal
/// and no championship tie-break is added.
/// </para>
/// </remarks>
public static class NormalisedPoints
{
    /// <summary>Current Formula 1 Grand Prix points by classified position, P1–P10.</summary>
    public static readonly ImmutableArray<int> PointsByPosition = [25, 18, 15, 12, 10, 8, 6, 4, 2, 1];

    /// <summary>Copy shown beside the normalised view, naming the rule and its coverage limit.</summary>
    public const string RuleDescription =
        "Current F1 points 25-18-15-12-10-8-6-4-2-1 for classified P1–P10 · no fastest-lap point · "
        + "cached Grand Prix classifications only, sprints not included";

    /// <summary>Normalised points for one published result row; non-classified or non-scoring rows score 0.</summary>
    public static int Score(int? position, string? status) =>
        StatusClassifier.IsFinish(status) && position is >= 1 and <= 10
            ? PointsByPosition[position.Value - 1]
            : 0;

    /// <summary>
    /// Displayed ranks for rows already ordered by <see cref="Build"/>: equal points share a rank and the next
    /// lower total takes its 1-based row position (for example 1, 1, 3). A display position, not a tie-break.
    /// </summary>
    public static ImmutableArray<int> Ranks(ImmutableArray<NormalisedPointsRow> rows)
    {
        if (rows.IsDefaultOrEmpty)
        {
            return ImmutableArray<int>.Empty;
        }

        var ranks = ImmutableArray.CreateBuilder<int>(rows.Length);
        var rank = 1;

        for (var index = 0; index < rows.Length; index++)
        {
            if (index > 0 && rows[index].Points < rows[index - 1].Points)
            {
                rank = index + 1;
            }

            ranks.Add(rank);
        }

        return ranks.ToImmutable();
    }

    /// <summary>Builds driver totals and coverage from cached classification rows, without touching the network.</summary>
    /// <param name="races">Archived races used for the coverage denominator and race matching.</param>
    /// <param name="classifications">Cached Grand Prix classification rows; empty means normalised points are unavailable.</param>
    public static NormalisedPointsTable Build(
        ImmutableArray<ArchivedRace> races,
        ImmutableArray<RaceResultRow> classifications)
    {
        var vaultRaces = races.IsDefault ? ImmutableArray<ArchivedRace>.Empty : races;
        var raceKeys = new HashSet<(int Season, int Round)>();
        var seasons = new HashSet<int>();

        foreach (var race in vaultRaces)
        {
            raceKeys.Add((race.Season, race.Round));
            seasons.Add(race.Season);
        }

        var coveredRaceKeys = new HashSet<(int Season, int Round)>();
        var byDriver = new Dictionary<string, (string Name, int Points, int Finishes, int Season, int Round)>(
            StringComparer.Ordinal);

        if (!classifications.IsDefaultOrEmpty)
        {
            foreach (var row in classifications)
            {
                var key = (row.Season, row.Round);
                if (!raceKeys.Contains(key))
                {
                    continue;
                }

                var driverId = !string.IsNullOrWhiteSpace(row.DriverId) ? row.DriverId : row.DriverName;
                if (string.IsNullOrWhiteSpace(driverId))
                {
                    continue;
                }

                coveredRaceKeys.Add(key);

                var name = string.IsNullOrWhiteSpace(row.DriverName) ? driverId : row.DriverName;
                var classified = StatusClassifier.IsFinish(row.Status) && row.Position is >= 1;
                var scored = Score(row.Position, row.Status);

                if (byDriver.TryGetValue(driverId, out var current))
                {
                    // Latest season/round names the driver; the ordinal fallback keeps exact duplicates order-independent.
                    var newer = row.Season > current.Season
                        || (row.Season == current.Season && row.Round > current.Round)
                        || (row.Season == current.Season && row.Round == current.Round
                            && string.CompareOrdinal(name, current.Name) < 0);
                    byDriver[driverId] = (
                        newer ? name : current.Name,
                        current.Points + scored,
                        current.Finishes + (classified ? 1 : 0),
                        newer ? row.Season : current.Season,
                        newer ? row.Round : current.Round);
                }
                else
                {
                    byDriver[driverId] = (name, scored, classified ? 1 : 0, row.Season, row.Round);
                }
            }
        }

        var rows = byDriver
            .Select(static pair => new NormalisedPointsRow(pair.Key, pair.Value.Name, pair.Value.Points, pair.Value.Finishes))
            .OrderByDescending(static row => row.Points)
            .ThenBy(static row => row.DriverName, StringComparer.Ordinal)
            .ThenBy(static row => row.DriverId, StringComparer.Ordinal)
            .ToImmutableArray();

        return new NormalisedPointsTable(
            rows,
            coveredRaceKeys.Select(static key => key.Season).Distinct().Count(),
            seasons.Count,
            coveredRaceKeys.Count,
            vaultRaces.Length);
    }
}
