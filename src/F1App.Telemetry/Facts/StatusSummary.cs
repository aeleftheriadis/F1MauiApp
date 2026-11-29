using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Turns a season's classifications into the status split that ends them.</summary>
/// <remarks>
/// Pure, and derived from data the app already reads: the season-results client carries each row's published
/// <c>Status</c>, so a per-season split costs no extra endpoint — only the season's results, which are cached.
/// </remarks>
public static class StatusSummary
{
    /// <summary>Counts every status in <paramref name="rows"/>, most frequent first.</summary>
    public static StatusFacts From(ImmutableArray<RaceResultRow> rows)
    {
        if (rows.IsDefaultOrEmpty)
        {
            return new StatusFacts([], 0, 0, 0);
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            var status = row.Status.Length == 0 ? "Not classified" : row.Status;
            counts[status] = counts.TryGetValue(status, out var existing) ? existing + 1 : 1;
        }

        var byStatus = counts
            .Select(static pair => new StatusCount(pair.Key, pair.Value, StatusClassifier.IsFinish(pair.Key)))
            .OrderByDescending(static row => row.Count)
            .ThenBy(static row => row.Status, StringComparer.Ordinal)
            .ToImmutableArray();

        return new StatusFacts(
            byStatus,
            byStatus.Sum(static row => row.Count),
            byStatus.Where(static row => row.IsFinish).Sum(static row => row.Count),
            byStatus.Where(static row => !row.IsFinish).Sum(static row => row.Count));
    }
}
