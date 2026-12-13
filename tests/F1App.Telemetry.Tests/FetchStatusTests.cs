using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class FetchStatusTests
{
    [Fact]
    public void Describe_Unpublished_KeepsTheExactReason() =>
        Assert.Equal("no standings published for 2026",
            FetchStatus.Describe<string>(new NothingPublished("no standings published for 2026"), "standings"));

    [Fact]
    public void Describe_Throttled_IncludesRetryAfter() =>
        Assert.Equal("rate limited; retry in 60s", FetchStatus.Describe<string>(new RateLimited(60), "standings"));

    [Theory]
    [InlineData(404, "Not Found", "standings not found")]
    [InlineData(503, "Service Unavailable", "standings unavailable: Service Unavailable")]
    [InlineData(401, "Unauthorized", "standings unavailable: Unauthorized")]
    public void Describe_HttpFailure_UsesProviderNeutralWording(int code, string reason, string expected) =>
        Assert.Equal(expected, FetchStatus.Describe<string>(new HttpFailure(code, reason), "standings"));

    [Theory]
    [InlineData(null, "calendar ready")]
    [InlineData(119, "calendar ready")]
    [InlineData(120, "calendar ready · Jolpica snapshot · last updated 2 hours ago")]
    [InlineData(210, "calendar ready · Jolpica snapshot · last updated 3 hours ago")]
    public void DescribeJolpicaAge_UsesInclusiveThresholdAndOriginalTime(int? minutes, string expected)
    {
        var now = new DateTimeOffset(2026, 12, 6, 18, 0, 0, TimeSpan.Zero);
        var fetchedAt = minutes is { } age ? now.AddMinutes(-age) : (DateTimeOffset?)null;
        Assert.Equal(expected, "calendar ready" + FetchStatus.DescribeJolpicaAge(fetchedAt, now));
        Assert.Equal("calendar unavailable: Service Unavailable", FetchStatus.Describe<string>(
            new HttpFailure(503, "Service Unavailable"), "calendar"));
    }

    [Fact]
    public void Describe_ValueOrDefault_RejectsUseAsATerminalStatus()
    {
        Assert.Throws<ArgumentException>(() => FetchStatus.Describe<string>("published", "standings"));
        Assert.Throws<ArgumentException>(() => FetchStatus.Describe<string>(default, "standings"));
    }
}
