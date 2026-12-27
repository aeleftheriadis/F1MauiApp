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
    [InlineData(403, "Forbidden", "standings unavailable: provider blocked the request (HTTP 403)")]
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
    public void Describe_403WithSpecificReason_KeepsProviderWording() =>
        Assert.Equal("standings unavailable: no Blacktop key configured: this source is opt-in and the app ships none",
            FetchStatus.Describe<string>(new HttpFailure(403, "no Blacktop key configured: this source is opt-in and the app ships none"), "standings"));

    [Fact]
    public void Describe_ValueOrDefault_RejectsUseAsATerminalStatus()
    {
        Assert.Throws<ArgumentException>(() => FetchStatus.Describe<string>("published", "standings"));
        Assert.Throws<ArgumentException>(() => FetchStatus.Describe<string>(default, "standings"));
    }

    [Fact]
    public void DescribeException_NetworkFailure_IsReadableNotATypeName()
    {
        Assert.Equal("provider unreachable (network error)", FetchStatus.DescribeException(new HttpRequestException("boom")));
        Assert.Equal("provider returned HTTP 503", FetchStatus.DescribeException(new HttpRequestException("boom", null, System.Net.HttpStatusCode.ServiceUnavailable)));
        Assert.Equal("request timed out", FetchStatus.DescribeException(new TaskCanceledException()));
        Assert.Equal("unexpected failure", FetchStatus.DescribeException(new InvalidOperationException()));
    }
}
