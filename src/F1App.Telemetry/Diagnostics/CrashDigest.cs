using System.Text;
using System.Text.RegularExpressions;

namespace F1App.Telemetry.Diagnostics;

/// <summary>
/// Pulls the most recent unhandled exception out of the app log, with the user's own machine paths removed.
/// </summary>
/// <remarks>
/// The app has no crash-reporting service — nothing is sent anywhere (ADR-001, ADR-027). What it can do is show the
/// user the trace it already wrote locally and let them attach it to an issue they choose to open. This type is the
/// whole of that: the log stays on the device, and only the excerpt the user sees in the box leaves it.
///
/// Lives in Telemetry rather than the app so both halves are unit-testable without a device: the extraction rule and
/// the path scrubbing are the parts that must be right, and both are pure text in, text out.
/// </remarks>
public static partial class CrashDigest
{
    /// <summary>How much of a trace is offered by default: enough for the message and the top frames.</summary>
    public const int DefaultMaxChars = 1800;

    private static readonly string[] CrashLevels = ["CRASH", "UNOBSERVED"];

    private const string TruncatedMarker = "\n… (truncated)";

    /// <summary>
    /// The last unhandled-exception block in <paramref name="logText"/>, path-scrubbed and capped.
    /// </summary>
    /// <param name="logText">The whole log, as written by the app's diagnostics provider.</param>
    /// <param name="maxChars">Cap on the returned length, applied after scrubbing.</param>
    /// <returns><c>null</c> when the log holds no crash — which the caller shows as "no crash recorded", never as an
    /// empty box the user might submit believing it says something.</returns>
    public static string? FromLog(string? logText, int maxChars = DefaultMaxChars)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxChars, 64);

        if (string.IsNullOrEmpty(logText))
        {
            return null;
        }

        var lines = logText.Split('\n');
        var start = -1;

        for (var index = lines.Length - 1; index >= 0; index--)
        {
            if (IsCrashEntry(lines[index]))
            {
                start = index;
                break;
            }
        }

        if (start < 0)
        {
            return null;
        }

        var block = new StringBuilder();
        for (var index = start; index < lines.Length; index++)
        {
            var line = lines[index];

            // The entry ends where the next timestamped entry begins: an unobserved exception is recorded mid-session,
            // so everything after it is somebody else's business.
            if (index > start && IsEntryStart(line))
            {
                break;
            }

            block.Append(line.TrimEnd('\r')).Append('\n');
        }

        var scrubbed = Scrub(block.ToString()).TrimEnd('\n');
        if (scrubbed.Length == 0)
        {
            return null;
        }

        return scrubbed.Length <= maxChars
            ? scrubbed
            : scrubbed[..(maxChars - TruncatedMarker.Length)] + TruncatedMarker;
    }

    /// <summary>Replaces the user's home directory with a placeholder, leaving everything else intact.</summary>
    /// <remarks>
    /// An app-data path carries the account name, and it appears in nearly every stack trace that touched a file. It is
    /// the only part of a trace that identifies the person rather than the bug, so it is the only part removed.
    /// </remarks>
    public static string Scrub(string text) =>
        string.IsNullOrEmpty(text) ? text : UserPath().Replace(text, "%USERPROFILE%");

    /// <summary>A log entry begins with an ISO-8601 instant at column zero.</summary>
    private static bool IsEntryStart(string line) => line.Length > 21 && line[4] == '-' && line[10] == 'T';

    private static bool IsCrashEntry(string line)
    {
        if (!IsEntryStart(line))
        {
            return false;
        }

        var space = line.IndexOf(' ', 22);
        if (space < 0)
        {
            return false;
        }

        var level = line[(space + 1)..];
        var end = level.IndexOf(' ');
        if (end >= 0)
        {
            level = level[..end];
        }

        return Array.IndexOf(CrashLevels, level) >= 0;
    }

    // Windows, macOS and Linux home paths. The account segment is what gets replaced; the rest of the path stays, so the
    // frame still reads as a location inside the app's own data directory.
    [GeneratedRegex(@"([A-Za-z]:\\Users\\[^\\\s]+|/Users/[^/\s]+|/home/[^/\s]+)")]
    private static partial Regex UserPath();
}
