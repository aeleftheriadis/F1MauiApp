using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One driver's championship checkpoint in a standings snapshot.</summary>
/// <param name="Position">Published championship position, or null when unranked.</param>
/// <param name="Points">Published points, or null when not published.</param>
public sealed record StandingCheckpoint(int? Position, double? Points);

/// <summary>One roster entry used for stable, standings-aware ordering.</summary>
public sealed record PaddockRosterEntry(int Number, string Code);

/// <summary>Pure ordering and description for Paddock's point-in-time standings.</summary>
public static class PaddockStandings
{
    /// <summary>Text shown when the selected moment has no verified standings snapshot.</summary>
    public const string Unavailable =
        "Championship rank: unavailable for this session · standings are not published at this point";

    /// <summary>True when a standings load still belongs to the currently selected race revision.</summary>
    public static bool IsCurrentRevision(long loadedRevision, long currentRevision) => loadedRevision == currentRevision;

    /// <summary>True when a session can contribute a published championship checkpoint (race or sprint).</summary>
    public static bool IsChampionshipSession(string? type, string? name) =>
        IsRaceSession(type, name) || IsSprintSession(type, name);

    /// <summary>True when the session type or name is the sprint race.</summary>
    public static bool IsSprintSession(string? type, string? name) =>
        IsExact(type, "Sprint") || IsExact(name, "Sprint")
        || IsExact(type, "Sprint Race") || IsExact(name, "Sprint Race");

    /// <summary>True when the session type or name is the race.</summary>
    public static bool IsRaceSession(string? type, string? name) =>
        IsExact(type, "Race") || IsExact(name, "Race");

    private static bool IsExact(string? value, string expected) =>
        string.Equals(value?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Orders ranked drivers by points then published rank, keeps unranked drivers below them, and uses the
    /// prior season's final table only when the selected snapshot has no ranked drivers and the caller supplied one.
    /// </summary>
    public static ImmutableArray<PaddockRosterEntry> Order(
        IReadOnlyList<PaddockRosterEntry> roster,
        IReadOnlyDictionary<int, StandingCheckpoint> checkpoints,
        IReadOnlyDictionary<string, StandingRow> priorByCode)
    {
        ArgumentNullException.ThrowIfNull(roster);
        ArgumentNullException.ThrowIfNull(checkpoints);
        ArgumentNullException.ThrowIfNull(priorByCode);

        if (roster.Count == 0)
        {
            return [];
        }

        var positions = new Dictionary<int, int>(roster.Count);
        for (var index = 0; index < roster.Count; index++)
        {
            positions[roster[index].Number] = index;
        }

        bool HasCheckpoint(PaddockRosterEntry driver) =>
            checkpoints.TryGetValue(driver.Number, out var checkpoint) && checkpoint.Position is > 0;

        bool HasPrior(PaddockRosterEntry driver) =>
            priorByCode.TryGetValue(driver.Code, out var row) && row.Position > 0;

        if (checkpoints.Values.Any(static checkpoint => checkpoint.Position is > 0))
        {
            return roster
                .OrderByDescending(driver => HasCheckpoint(driver) ? checkpoints[driver.Number].Points ?? 0 : double.MinValue)
                .ThenBy(driver => HasCheckpoint(driver) ? checkpoints[driver.Number].Position ?? int.MaxValue : int.MaxValue)
                .ThenBy(driver => positions.GetValueOrDefault(driver.Number, int.MaxValue))
                .ToImmutableArray();
        }

        if (priorByCode.Values.Any(static row => row.Position > 0))
        {
            return roster
                .OrderByDescending(driver => HasPrior(driver) ? priorByCode[driver.Code].Points : double.MinValue)
                .ThenBy(driver => HasPrior(driver) ? priorByCode[driver.Code].Position : int.MaxValue)
                .ThenBy(driver => positions.GetValueOrDefault(driver.Number, int.MaxValue))
                .ToImmutableArray();
        }

        return roster.ToImmutableArray();
    }

    /// <summary>Formats the rank line for a driver, preferring the selected snapshot over the prior-season fallback.</summary>
    public static string Describe(
        StandingCheckpoint? checkpoint,
        StandingRow? prior,
        string checkpointBasis,
        string priorBasis)
    {
        if (checkpoint?.Position is > 0 && !string.IsNullOrWhiteSpace(checkpointBasis))
        {
            var points = checkpoint.Points is { } scored
                ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $" · {scored:0.#} pts")
                : string.Empty;
            return $"Championship rank: {Ordinal(checkpoint.Position.Value)}{points} · {checkpointBasis}";
        }

        if (prior is { Position: > 0 } row && !string.IsNullOrWhiteSpace(priorBasis))
        {
            return string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Championship rank: {Ordinal(row.Position)} · {row.Points:0.#} pts · {priorBasis}");
        }

        return Unavailable;
    }

    /// <summary>Ordinal rank with the standard 11th/12th/13th exception.</summary>
    public static string Ordinal(int position)
    {
        var suffix = position % 100 is 11 or 12 or 13
            ? "th"
            : (position % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{position}{suffix}");
    }
}
