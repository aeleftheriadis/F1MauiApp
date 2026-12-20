using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One line of a championship table, driver or constructor.</summary>
/// <param name="Position">Championship position.</param>
/// <param name="Name">Driver or team, as published.</param>
/// <param name="Detail">What sits under the name: the team, or the nationality.</param>
/// <param name="Points">Points scored.</param>
/// <param name="Wins">Wins counted for that championship.</param>
/// <param name="SubjectId">Jolpica's driver or constructor id, empty when the table is not that kind.</param>
/// <param name="DriverCode">Three-letter driver code when published, empty for constructor rows.</param>
public sealed record StandingRow(int Position, string Name, string Detail, double Points, int Wins, string SubjectId = "", string DriverCode = "");

/// <summary>A season's two championship tables.</summary>
public sealed record SeasonStandings(
    int Season,
    ImmutableArray<StandingRow> Drivers,
    ImmutableArray<StandingRow> Constructors);

/// <summary>How many results in the sport's history ended with one status.</summary>
/// <param name="Status">The published status, e.g. <c>Engine</c> or <c>+1 Lap</c>.</param>
/// <param name="Count">Results with that status.</param>
/// <param name="IsFinish">True when the status counts as classifying, however many laps down.</param>
public sealed record StatusCount(string Status, int Count, bool IsFinish);

/// <summary>Every finishing and retirement status in the archive, with the totals behind them.</summary>
/// <param name="ByStatus">Statuses, most frequent first.</param>
/// <param name="Total">Results counted.</param>
/// <param name="Finishes">Results that classified, including lapped cars.</param>
/// <param name="Retirements">Everything else.</param>
public sealed record StatusFacts(
    ImmutableArray<StatusCount> ByStatus,
    int Total,
    int Finishes,
    int Retirements);

/// <summary>
/// Reads Jolpica's status strings as finish or not.
/// </summary>
/// <remarks>
/// <para>
/// The vocabulary differs by endpoint, both spellings measured 2026-11-28: result rows call a lapped finisher
/// <c>Lapped</c> (138 of them in 2024), while the status list calls it <c>+1 Lap</c>. So three spellings classify:
/// <c>Finished</c>, <c>Lapped</c>, and the <c>+N Lap(s)</c> forms.
/// </para>
/// <para>
/// Everything else — <c>Accident</c>, <c>Engine</c>, <c>Collision</c>, <c>Retired</c>, <c>Disqualified</c>,
/// <c>Did not start</c> — is not a classification. This is a statement about the published text, not about the race.
/// </para>
/// </remarks>
public static class StatusClassifier
{
    /// <summary>True when <paramref name="status"/> classifies the car.</summary>
    public static bool IsFinish(string? status) =>
        status is not null
        && (status.Equals("Finished", StringComparison.OrdinalIgnoreCase)
            || status.Equals("Lapped", StringComparison.OrdinalIgnoreCase)
            || status.StartsWith('+'));
}
