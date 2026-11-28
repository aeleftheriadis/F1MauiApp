using F1App.Domain;

namespace F1App.Telemetry.Providers;

/// <summary>
/// Says what an OpenF1 refusal means, because since 2026-11-28 one of them is a paywall rather than an outage.
/// </summary>
/// <remarks>
/// Measured during the Qatar weekend: every <c>/v1</c> call answered <c>401</c> with
/// "Live F1 session in progress. Global API access (including past sessions) is restricted to authenticated users
/// until the session ends" and a payment link, while the same endpoints had answered <c>200</c> anonymously hours
/// earlier. That is the provider charging for the hours the app exists for, so a screen that says "unavailable"
/// without saying why leaves a person thinking the app is broken.
/// The substitute is not the same data and must not be presented as if it were: Jolpica answers
/// <c>classification</c>, <c>qualifying</c> and <c>pit stops</c> for the same race, and none of the GPS, telemetry,
/// live position, interval, weather or race-control data this provider alone holds.
/// </remarks>
public static class OpenF1Access
{
    /// <summary>Text shown on any screen whose request answered "authenticated users only" rather than failing.</summary>
    public const string RestrictedDuringSession =
        "OpenF1 restricts anonymous access while a session is live — classification, qualifying and pit stops for " +
        "this race are on Archive → the race (Jolpica)";

    /// <summary>True when the failure is the live-session wall rather than a broken request.</summary>
    public static bool IsSessionRestriction(HttpFailure failure) => failure.StatusCode == 401;

    /// <summary>One sentence for a status line: the restriction when it is one, the provider's code otherwise.</summary>
    public static string Describe(HttpFailure failure, string what) =>
        IsSessionRestriction(failure)
            ? RestrictedDuringSession
            : $"{what} unavailable: OpenF1 returned {failure.StatusCode}";
}
