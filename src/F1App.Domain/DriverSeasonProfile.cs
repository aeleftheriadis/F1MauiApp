using System.Collections.Immutable;
using System.Globalization;

namespace F1App.Domain;

/// <summary>One honest axis of a driver's cached Grand Prix season profile.</summary>
/// <param name="Name">Short axis name shown on screen.</param>
/// <param name="Definition">How the value is calculated and which cached rows it reads.</param>
/// <param name="Value">Numeric value with its denominator or unit.</param>
/// <param name="AccessibleText">Full sentence for screen readers.</param>
public sealed record SeasonProfileAxis(
    string Name,
    string Definition,
    string Value,
    string AccessibleText);

/// <summary>
/// A selected driver's season profile built from cached Grand Prix classification rows only.
/// </summary>
/// <remarks>
/// <para>
/// Three axes are defined, all from cached Jolpica Grand Prix classifications:
/// classified finishes per cached race entry, top-10 points-finish rate over classified finishes, and
/// mean(Position − Grid) over classified races that published both a grid slot and a position.
/// There is no overtaking axis: the cache does not carry it.
/// </para>
/// <para>
/// Missing data removes the axis rather than becoming a zero. With fewer than three usable axes the profile
/// reports an explicit unavailable reason; coverage is always counted from the cached rows and no total
/// season length is invented.
/// </para>
/// </remarks>
/// <param name="Season">Season the cached rows belong to.</param>
/// <param name="DriverCode">Driver code or id the profile was built for.</param>
/// <param name="CachedRaces">Distinct race rounds cached for the season.</param>
/// <param name="LastCachedRound">Highest cached race round, or 0 when none is cached.</param>
/// <param name="DriverEntries">Cached classification rows for this driver in the season, across constructors.</param>
/// <param name="ClassifiedFinishes">Cached rows for this driver that classify as finishes.</param>
/// <param name="PointsFinishes">Classified finishes in P10 or better.</param>
/// <param name="GridClassifiedRaces">Classified races with both a positive grid slot and a positive position.</param>
/// <param name="MeanPositionMinusGrid">Mean(Position − Grid) over <paramref name="GridClassifiedRaces"/>; negative means places gained.</param>
/// <param name="Axes">Usable axes in display order; never filled with placeholder values.</param>
public sealed record DriverSeasonProfile(
    int Season,
    string DriverCode,
    int CachedRaces,
    int LastCachedRound,
    int DriverEntries,
    int ClassifiedFinishes,
    int PointsFinishes,
    int GridClassifiedRaces,
    double? MeanPositionMinusGrid,
    ImmutableArray<SeasonProfileAxis> Axes)
{
    /// <summary>Number of honest axes required before the profile may be shown.</summary>
    public const int MinimumAxes = 3;

    /// <summary>True when all three honest axes are supported by cached rows.</summary>
    public bool IsAvailable => !Axes.IsDefaultOrEmpty && Axes.Length >= MinimumAxes;

    /// <summary>True when cached rounds have gaps up to the last cached round.</summary>
    public bool IsPartialSeason => CachedRaces > 0 && LastCachedRound > CachedRaces;

    /// <summary>Coverage counted from cached rows only, e.g. "3 races in 2024 through round 5 (partial season)".</summary>
    public string Coverage
    {
        get
        {
            if (CachedRaces == 0)
            {
                return string.Create(CultureInfo.InvariantCulture, $"Cached classifications: none for {Season}");
            }

            var partial = IsPartialSeason ? " (partial season)" : string.Empty;
            return string.Create(
                CultureInfo.InvariantCulture,
                $"Cached classifications: {CachedRaces} race{(CachedRaces == 1 ? string.Empty : "s")} in {Season} "
                + $"through round {LastCachedRound}{partial} · {DriverEntries} {DriverCode} "
                + $"entr{(DriverEntries == 1 ? "y" : "ies")}");
        }
    }

    /// <summary>Explicit unavailable reason when <see cref="IsAvailable"/> is false; empty when the profile is available.</summary>
    public string UnavailableReason
    {
        get
        {
            if (IsAvailable)
            {
                return string.Empty;
            }

            if (CachedRaces == 0)
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"Season profile unavailable: no cached Grand Prix classifications for {Season}.");
            }

            if (DriverEntries == 0)
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"Season profile unavailable: no cached classifications for {DriverCode} in {Season}.");
            }

            var missing = new List<string>(2);
            if (ClassifiedFinishes == 0)
            {
                missing.Add("points-finish rate");
            }

            if (GridClassifiedRaces == 0)
            {
                missing.Add("grid-to-finish gain");
            }

            return string.Create(
                CultureInfo.InvariantCulture,
                $"Season profile unavailable: fewer than {MinimumAxes} honest axes from cached classifications "
                + $"(missing: {string.Join(", ", missing)}).");
        }
    }
}

/// <summary>Builds a driver's honest season profile from cached Grand Prix classification rows.</summary>
public static class DriverSeasonProfileBuilder
{
    /// <summary>Classified finishes axis name.</summary>
    public const string ClassifiedFinishesName = "Classified finishes";

    /// <summary>Points-finish rate axis name.</summary>
    public const string PointsFinishRateName = "Points-finish rate";

    /// <summary>Grid-to-finish delta axis name.</summary>
    public const string GridToFinishDeltaName = "Grid-to-finish delta";

    /// <summary>Definition shown for the classified finishes axis.</summary>
    public const string ClassifiedFinishesDefinition =
        "Classified race entries ÷ cached race entries for this driver (classified = Finished, Lapped or +N laps with a positive position; "
        + "source: cached Jolpica Grand Prix classifications)";

    /// <summary>Definition shown for the points-finish rate axis.</summary>
    public const string PointsFinishRateDefinition =
        "Classified finishes in P10 or better ÷ classified finishes (top-10 rule; "
        + "source: cached Jolpica Grand Prix classifications)";

    /// <summary>Definition shown for the grid-to-finish delta axis.</summary>
    public const string GridToFinishDeltaDefinition =
        "Mean(Position − Grid) over classified races with both a positive grid slot and position; "
        + "positive means places lost, negative means places gained (source: cached Jolpica Grand Prix classifications)";

    /// <summary>
    /// Builds the profile for <paramref name="driverCode"/> in <paramref name="season"/>.
    /// Rows across constructors count so a mid-season team change is not split or dropped.
    /// </summary>
    /// <param name="season">Season to profile.</param>
    /// <param name="driverCode">Driver code or Jolpica driver id to match, case-insensitively.</param>
    /// <param name="classifications">Cached classification rows; default or empty means no cached data.</param>
    public static DriverSeasonProfile Build(
        int season,
        string driverCode,
        ImmutableArray<RaceResultRow> classifications)
    {
        var code = driverCode?.Trim() ?? string.Empty;
        var rows = classifications.IsDefault ? ImmutableArray<RaceResultRow>.Empty : classifications;

        var rounds = new HashSet<int>();
        var driverEntries = 0;
        var classified = new List<RaceResultRow>();
        var gridSum = 0;
        var gridCount = 0;

        foreach (var row in rows)
        {
            if (row.Season != season)
            {
                continue;
            }

            if (row.Round > 0)
            {
                rounds.Add(row.Round);
            }

            if (code.Length == 0
                || (!string.Equals(row.DriverCode, code, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(row.DriverId, code, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            driverEntries++;

            if (!StatusClassifier.IsFinish(row.Status) || row.Position is not { } position || position < 1)
            {
                continue;
            }

            classified.Add(row);

            if (row.Grid is { } grid && grid >= 1)
            {
                gridSum += position - grid;
                gridCount++;
            }
        }

        var pointsFinishes = classified.Count(static row => row.Position is >= 1 and <= 10);
        double? mean = gridCount == 0 ? null : (double)gridSum / gridCount;

        var axes = ImmutableArray.CreateBuilder<SeasonProfileAxis>(DriverSeasonProfile.MinimumAxes);

        if (driverEntries > 0)
        {
            axes.Add(new SeasonProfileAxis(
                ClassifiedFinishesName,
                ClassifiedFinishesDefinition,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{classified.Count} of {driverEntries} ({Percent(classified.Count, driverEntries)}%)"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{ClassifiedFinishesName}: {classified.Count} of {driverEntries} race entries classified "
                    + $"({Percent(classified.Count, driverEntries)}%). {ClassifiedFinishesDefinition}.")));
        }

        if (classified.Count > 0)
        {
            axes.Add(new SeasonProfileAxis(
                PointsFinishRateName,
                PointsFinishRateDefinition,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{pointsFinishes} of {classified.Count} ({Percent(pointsFinishes, classified.Count)}%)"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{PointsFinishRateName}: {pointsFinishes} of {classified.Count} classified finishes "
                    + $"in P10 or better ({Percent(pointsFinishes, classified.Count)}%). {PointsFinishRateDefinition}.")));
        }

        if (mean is { } average)
        {
            var formatted = average.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture);
            axes.Add(new SeasonProfileAxis(
                GridToFinishDeltaName,
                GridToFinishDeltaDefinition,
                string.Create(CultureInfo.InvariantCulture, $"{formatted} places"),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{GridToFinishDeltaName}: {formatted} places over {gridCount} classified races with grid data. "
                    + $"{GridToFinishDeltaDefinition}.")));
        }

        var lastRound = rounds.Count == 0 ? 0 : rounds.Max();

        return new DriverSeasonProfile(
            season,
            code,
            rounds.Count,
            lastRound,
            driverEntries,
            classified.Count,
            pointsFinishes,
            gridCount,
            mean,
            axes.ToImmutable());
    }

    private static string Percent(int numerator, int denominator) =>
        (100d * numerator / denominator).ToString("0.#", CultureInfo.InvariantCulture);
}
