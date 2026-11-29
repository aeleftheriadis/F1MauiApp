using F1App.Telemetry.Diagnostics;

namespace F1App.Telemetry.Tests;

public sealed class IssueReportTests
{
    [Theory]
    [InlineData(IssueKind.Bug, "bug")]
    [InlineData(IssueKind.Enhancement, "enhancement")]
    public void Label_MatchesTheLabelsTheRepositoryActuallyHas(IssueKind kind, string expected)
    {
        Assert.Equal(expected, IssueReport.Label(kind));
    }

    [Fact]
    public void BuildUri_TargetsTheRepositoryNewIssueFormWithATitleBodyAndLabel()
    {
        var uri = IssueReport.BuildUri(IssueKind.Bug, "Timing tower is empty", "step one\nstep two");

        Assert.StartsWith("https://github.com/aeleftheriadis/F1MauiApp/issues/new?", uri.AbsoluteUri, StringComparison.Ordinal);
        Assert.Contains("title=Timing%20tower%20is%20empty", uri.AbsoluteUri, StringComparison.Ordinal);
        Assert.Contains("body=step%20one%0Astep%20two", uri.AbsoluteUri, StringComparison.Ordinal);
        Assert.EndsWith("&labels=bug", uri.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildUri_EscapesAmpersandsAndHashesThatWouldOtherwiseBreakTheQuery()
    {
        var uri = IssueReport.BuildUri(IssueKind.Enhancement, "a & b # c", "x=1&y=2");

        Assert.Contains("title=a%20%26%20b%20%23%20c", uri.AbsoluteUri, StringComparison.Ordinal);
        Assert.Contains("body=x%3D1%26y%3D2", uri.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildUri_KeepsTheWholeUriUnderTheCapAndMarksTheCut()
    {
        var body = new string('x', 20_000);

        var uri = IssueReport.BuildUri(IssueKind.Bug, "long", body);

        Assert.True(uri.AbsoluteUri.Length <= IssueReport.MaxUriLength, $"length was {uri.AbsoluteUri.Length}");
        Assert.Contains("%E2%80%A6", uri.AbsoluteUri, StringComparison.Ordinal);
        Assert.EndsWith("&labels=bug", uri.AbsoluteUri, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildUri_RefusesAnEmptyTitle()
    {
        Assert.Throws<ArgumentException>(() => IssueReport.BuildUri(IssueKind.Bug, "  ", "body"));
    }

    [Fact]
    public void BuildBody_IncludesTheDigitsTheUserWroteAndTheEnvironment()
    {
        var body = IssueReport.BuildBody("the map is blank", "F1 companion 0.1.0-alpha.4 · Android 35", null);

        Assert.Contains("the map is blank", body, StringComparison.Ordinal);
        Assert.Contains("### Environment", body, StringComparison.Ordinal);
        Assert.Contains("0.1.0-alpha.4", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Last crash", body, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBody_FencesTheTraceWhenOneIsAttached()
    {
        var body = IssueReport.BuildBody("blank map", "F1 companion 0.1.0 · Windows", "System.Exception: boom");

        Assert.Contains("```", body, StringComparison.Ordinal);
        Assert.Contains("System.Exception: boom", body, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBody_SaysNothingWasWrittenRatherThanLeavingAGap()
    {
        var body = IssueReport.BuildBody("   ", "F1 companion 0.1.0 · Windows", null);

        Assert.Contains("_(nothing written yet)_", body, StringComparison.Ordinal);
    }
}
