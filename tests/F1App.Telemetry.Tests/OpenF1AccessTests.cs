using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

/// <summary>
/// The live-session paywall is not an outage, and the two must not read the same on screen.
/// </summary>
/// <remarks>
/// Measured 2026-11-28: every OpenF1 call answered 401 with "Live F1 session in progress … restricted to
/// authenticated users until the session ends" while Jolpica answered 200 for the same race.
/// </remarks>
public sealed class OpenF1AccessTests
{
    [Fact]
    public void Describe_SessionRestriction_NamesTheCauseAndTheSubstitute()
    {
        var text = OpenF1Access.Describe(new HttpFailure(401, "Unauthorized"), "season");

        Assert.Contains("restricts anonymous access while a session is live", text, StringComparison.Ordinal);
        Assert.Contains("Archive", text, StringComparison.Ordinal);
        Assert.DoesNotContain("returned 401", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_OrdinaryFailure_KeepsTheProviderCode()
    {
        var text = OpenF1Access.Describe(new HttpFailure(503, "Service Unavailable"), "calendar");

        Assert.Equal("calendar unavailable: OpenF1 returned 503", text);
    }

    [Fact]
    public void IsSessionRestriction_OnlyThePaywallStatus()
    {
        Assert.True(OpenF1Access.IsSessionRestriction(new HttpFailure(401, "Unauthorized")));
        Assert.False(OpenF1Access.IsSessionRestriction(new HttpFailure(429, "Too Many Requests")));
        Assert.False(OpenF1Access.IsSessionRestriction(new HttpFailure(500, "Server Error")));
    }
}
