using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class SeasonSummaryTests
{
    [Theory]
    [InlineData(0, "round", null, "0 rounds")]
    [InlineData(1, "round", null, "1 round")]
    [InlineData(24, "round", null, "24 rounds")]
    [InlineData(1, "circuit", null, "1 circuit")]
    [InlineData(3, "circuit", "circuits", "3 circuits")]
    public void CountUsesSingularOnlyForOne(int value, string singular, string? plural, string expected) =>
        Assert.Equal(expected, SeasonSummary.Count(value, singular, plural));

    [Theory]
    [InlineData(true, "NEXT RACE")]
    [InlineData(false, "SEASON COMPLETE")]
    public void FocusLabelMatchesWhetherANextRaceExists(bool hasNext, string expected) =>
        Assert.Equal(expected, SeasonSummary.FocusLabel(hasNext));
}
