using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class PitStopBoardTests
{
    [Fact]
    public void Order_PutsTheQuickestStopFirstAndTheUnmeasuredOnesLast()
    {
        var ordered = PitStopBoard.Order(
        [
            new RacePitStopRow("Norris", 20, 2, 30.2),
            new RacePitStopRow("Verstappen", 12, 1, 24.1),
            new RacePitStopRow("Leclerc", 30, 2, null),
        ], out var fastest);

        Assert.Equal(24.1, fastest);
        Assert.Equal("Verstappen", ordered[0].DriverName);
        Assert.Equal("Norris", ordered[1].DriverName);
        Assert.Equal("Leclerc", ordered[^1].DriverName);
    }

    [Fact]
    public void Order_ReportsNoFastestWhenTheRacePublishedNoDurations()
    {
        // Measured 2026-11-28: durations largely begin in 2011, so an older race has stops and no times.
        var ordered = PitStopBoard.Order(
        [
            new RacePitStopRow("Fangio", 30, 1, null),
            new RacePitStopRow("Ascari", 25, 1, null),
        ], out var fastest);

        Assert.Null(fastest);
        Assert.Equal(2, ordered.Length);
    }

    [Fact]
    public void Order_HandlesAnEmptyRace()
    {
        var ordered = PitStopBoard.Order([], out var fastest);

        Assert.Empty(ordered);
        Assert.Null(fastest);
    }
}
