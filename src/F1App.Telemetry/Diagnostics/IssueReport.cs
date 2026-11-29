using System.Text;

namespace F1App.Telemetry.Diagnostics;

/// <summary>What the reporter says they are reporting.</summary>
public enum IssueKind
{
    /// <summary>Something is wrong.</summary>
    Bug,

    /// <summary>Something is missing.</summary>
    Enhancement,
}

/// <summary>
/// Builds a prefilled GitHub issue URL. The app never files anything itself: the user's own browser and their own
/// account do the filing, which is why the app needs no token and stores no credential (ADR-001, ADR-002).
/// </summary>
public static class IssueReport
{
    /// <summary>This project's repository — the only place a report can go.</summary>
    public const string RepositoryUrl = "https://github.com/aeleftheriadis/F1MauiApp";

    /// <summary>
    /// Cap on the whole URL. GitHub answers <c>414 URI Too Long</c> well before any sensible limit, and a browser that
    /// silently truncates would drop the tail of the trace — the part that ends in a frame worth reading.
    /// </summary>
    public const int MaxUriLength = 7000;

    /// <summary>U+2026 HORIZONTAL ELLIPSIS, escaped — the mark left where the body was cut.</summary>
    private const string Ellipsis = "%E2%80%A6";

    /// <summary>The tracker label for a kind. Both strings already exist in the repository.</summary>
    public static string Label(IssueKind kind) => kind == IssueKind.Bug ? "bug" : "enhancement";

    /// <summary>
    /// A new-issue URL carrying a title, the body, and the matching label.
    /// </summary>
    /// <param name="kind">Bug or enhancement; decides the label.</param>
    /// <param name="title">One line, what the user typed.</param>
    /// <param name="body">The body, already assembled — see <see cref="BuildBody"/>.</param>
    /// <remarks>
    /// Stringify the result with <see cref="Uri.AbsoluteUri"/>, never <see cref="object.ToString"/>: the latter returns
    /// .NET's unescaped display form, which puts the spaces and ampersands back and breaks the query at the first one.
    /// </remarks>
    public static Uri BuildUri(IssueKind kind, string title, string body)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var head = $"{RepositoryUrl}/issues/new?title={Uri.EscapeDataString(title)}&body=";
        var tail = $"&labels={Uri.EscapeDataString(Label(kind))}";
        var room = MaxUriLength - head.Length - tail.Length;

        var encoded = Uri.EscapeDataString(body ?? string.Empty);
        if (encoded.Length > room)
        {
            // The marker is counted in its escaped length, or the "capped" URL is longer than the cap.
            encoded = encoded[..Math.Max(0, room - Ellipsis.Length)] + Ellipsis;
        }

        return new Uri(head + encoded + tail);
    }

    /// <summary>
    /// The body of the report: what the user wrote, then the environment, then the trace if they chose to attach it.
    /// </summary>
    /// <param name="details">What happened and what was expected, as typed.</param>
    /// <param name="environment">Version and platform, one line.</param>
    /// <param name="crashDigest">The excerpt from <see cref="CrashDigest"/>, or <c>null</c> when not attached.</param>
    public static string BuildBody(string details, string environment, string? crashDigest)
    {
        var body = new StringBuilder();

        body.AppendLine(string.IsNullOrWhiteSpace(details) ? "_(nothing written yet)_" : details.Trim());
        body.AppendLine();
        body.AppendLine("### Environment");
        body.AppendLine();
        body.AppendLine(string.IsNullOrWhiteSpace(environment) ? "_(unknown)_" : environment.Trim());

        if (!string.IsNullOrWhiteSpace(crashDigest))
        {
            body.AppendLine();
            body.AppendLine("### Last crash from the app log");
            body.AppendLine();
            body.AppendLine("```");
            body.AppendLine(crashDigest.Trim());
            body.AppendLine("```");
        }

        return body.ToString();
    }
}
