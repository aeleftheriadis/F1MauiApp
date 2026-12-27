using System.Globalization;
using F1App.Domain;

namespace F1App.Telemetry.Providers;

/// <summary>Describes a terminal fetch outcome without inferring which provider produced it.</summary>
public static class FetchStatus
{
    /// <summary>Returns user-facing text for absence, an HTTP failure, or a retry delay.</summary>
    public static string Describe<T>(FetchResult<T> result, string subject) => result switch
    {
        NothingPublished missing => missing.Reason,
        RateLimited limited => string.Create(CultureInfo.InvariantCulture, $"rate limited; retry in {limited.RetryAfterSeconds}s"),
        HttpFailure { StatusCode: 404 } => $"{subject} not found",
        HttpFailure { StatusCode: 403, Reason: var reason } failure when string.Equals(reason, "Forbidden", StringComparison.OrdinalIgnoreCase)
            => $"{subject} unavailable: provider blocked the request (HTTP 403)",
        HttpFailure failure => $"{subject} unavailable: {failure.Reason}",
        _ => throw new ArgumentException("Expected a terminal fetch result.", nameof(result)),
    };

    /// <summary>Plain-language reason for a network failure that never became a fetch result.</summary>
    /// <remarks>
    /// A type name is not a reason: a reader cannot act on "HttpRequestException". The caller prefixes
    /// this with what failed and what it was trying to read.
    /// </remarks>
    public static string DescribeException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            TaskCanceledException or TimeoutException => "request timed out",
            HttpRequestException { StatusCode: { } status } => string.Create(
                CultureInfo.InvariantCulture,
                $"provider returned HTTP {(int)status}"),
            HttpRequestException => "provider unreachable (network error)",
            _ => "unexpected failure",
        };
    }

    /// <summary>Returns a status suffix for a Jolpica snapshot at least two hours old.</summary>
    public static string? DescribeJolpicaAge(DateTimeOffset? fetchedAt, DateTimeOffset now)
    {
        if (fetchedAt is not { } timestamp || now - timestamp < TimeSpan.FromHours(2))
        {
            return null;
        }

        return string.Create(CultureInfo.InvariantCulture, $" · Jolpica snapshot · last updated {(int)(now - timestamp).TotalHours} hours ago");
    }
}
