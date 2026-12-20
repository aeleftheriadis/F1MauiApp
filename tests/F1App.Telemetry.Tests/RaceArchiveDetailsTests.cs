using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class RaceArchiveDetailsTests
{
    [Fact]
    public void LoadBundled_CoversRealHistoryOffline()
    {
        var details = RaceArchiveDetails.LoadBundled();

        Assert.NotNull(details);
        Assert.Equal("v2026.23.0", details.Version);
        Assert.Equal(1161, details.RaceCount);
        Assert.True(details.Covers(1950, new DateOnly(1950, 5, 13)));
        Assert.True(details.Covers(2024, new DateOnly(2024, 7, 7)));

        var britain = details.Find(2024, new DateOnly(2024, 7, 7), 12);
        Assert.NotNull(britain);
        Assert.Equal("British Grand Prix", britain.RaceName);
        Assert.Equal("Silverstone Circuit", britain.CircuitName);
        Assert.Contains(britain.Classification, row => row.Position == "1" && row.DriverName == "Lewis Hamilton");
        Assert.NotEmpty(britain.Qualifying);
        Assert.NotEmpty(britain.PitStops);
        Assert.StartsWith("F1DB v2026.23.0", britain.Source);
    }

    [Fact]
    public void Find_UsesSeasonDateAndFallsBackToRoundOnlyWhenDateMissing()
    {
        var details = RaceArchiveDetails.LoadBundled()!;

        var byDate = details.Find(1950, new DateOnly(1950, 5, 13), round: 99);
        Assert.NotNull(byDate);
        Assert.Equal("British Grand Prix", byDate.RaceName);
        Assert.Equal("Nino Farina", byDate.Classification[0].DriverName);
        Assert.Null(details.Find(1950, new DateOnly(1950, 5, 14), 1));

        var byRound = details.Find(1950, raceDate: null, round: 1);
        Assert.NotNull(byRound);
        Assert.Equal(byDate.Date, byRound.Date);
    }

    [Fact]
    public void Read_InvalidAssetIsIgnoredWithoutThrowing()
    {
        using var invalid = new MemoryStream([1, 2, 3]);
        Assert.Null(RaceArchiveDetails.Read(invalid));
        Assert.Null(RaceArchiveDetails.Read(null));
    }
}
