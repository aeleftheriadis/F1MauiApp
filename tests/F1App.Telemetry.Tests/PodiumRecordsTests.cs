using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>Podiums and fastest laps, counted from classifications the archive already syncs.</summary>
public sealed class PodiumRecordsTests
{
    private static readonly ArchivedRace Placeholder = new(
        2024, 1, "Bahrain", "bahrain", "Bahrain International Circuit", "Bahrain",
        new DateOnly(2024, 3, 2), "Max Verstappen", "Red Bull", 57, "1:31:44.742");

    [Fact]
    public void ComputeRecords_CountsPodiumsAndFastestLapsFromClassificationRows()
    {
        var records = RaceVaultService.ComputeRecords(
            [Placeholder],
            [],
            [
                new RaceResultRow(2024, 1, "max_verstappen", "VER", "Max Verstappen", "red_bull", 1, "1", 1, "Finished", 1, 92.608),
                new RaceResultRow(2024, 1, "perez", "PER", "Sergio Perez", "red_bull", 2, "2", 5, "Finished", 3, 93.100),
                new RaceResultRow(2024, 1, "sainz", "SAI", "Carlos Sainz", "ferrari", 3, "3", 4, "Finished", 2, 92.900),
                new RaceResultRow(2024, 1, "hamilton", "HAM", "Lewis Hamilton", "mercedes", 7, "7", 9, "Finished", 5, 93.400),
                new RaceResultRow(2024, 2, "max_verstappen", "VER", "Max Verstappen", "red_bull", 1, "1", 1, "Finished", 1, 91.500),
            ]);

        Assert.Equal(3, records.PodiumRecords.Length);
        var podiumLeader = records.PodiumRecords[0];
        Assert.Equal("Max Verstappen", podiumLeader.Driver);
        Assert.Equal(2, podiumLeader.Poles);
        Assert.Equal(2024, podiumLeader.FirstSeason);

        // A fourth place is not a podium, and a fastest-lap rank of 3 is not a fastest lap.
        Assert.DoesNotContain(records.PodiumRecords, record => record.Driver == "Lewis Hamilton");
        // Only rank 1 is a fastest lap, and only Verstappen held it: one driver in the table, twice over.
        Assert.Single(records.FastestLapRecords);
        Assert.Contains(records.FastestLapRecords, record => record.Driver == "Max Verstappen" && record.Poles == 2);
        Assert.DoesNotContain(records.FastestLapRecords, record => record.Driver == "Sergio Perez");
    }

    [Fact]
    public void ComputeRecords_ReportsNoPodiumTableWhenNothingIsSynced_RatherThanZeroes()
    {
        var records = RaceVaultService.ComputeRecords([Placeholder], []);

        Assert.True(records.PodiumRecords.IsDefaultOrEmpty);
        Assert.True(records.FastestLapRecords.IsDefaultOrEmpty);
        Assert.Equal(0, records.ClassifiedSince);
        Assert.Equal("0 of 1 seasons", records.ClassificationCoverage);
    }

    [Fact]
    public void ComputeRecords_StatesWhichShareOfTheVaultTheCountsCover()
    {
        var seasons = Enumerable.Range(2022, 3).Select(season => Placeholder with { Season = season });
        var records = RaceVaultService.ComputeRecords(
            [.. seasons],
            [],
            [
                new RaceResultRow(2023, 1, "verstappen", "VER", "Max Verstappen", "red_bull", 1, "1", 1, "Finished", 1, 92.6),
                new RaceResultRow(2024, 1, "norris", "NOR", "Lando Norris", "mclaren", 1, "1", 1, "Finished", 1, 92.6),
            ]);

        // Two of the three archived seasons have a classification, and the table must say so rather than imply all.
        Assert.Equal(3, records.Seasons);
        Assert.Equal(2, records.ClassifiedSeasons);
        Assert.Equal("2 of 3 seasons", records.ClassificationCoverage);
    }

    [Fact]
    public void ComputeRecords_NamesTheEraTheClassificationsStart()
    {
        var records = RaceVaultService.ComputeRecords(
            [Placeholder],
            [],
            [
                new RaceResultRow(1996, 1, "hill", "HIL", "Damon Hill", "williams", 1, "1", 1, "Finished", 1, 90.0),
                new RaceResultRow(2024, 1, "max_verstappen", "VER", "Max Verstappen", "red_bull", 1, "1", 1, "Finished", 1, 92.6),
            ]);

        // The screen says "since {ClassifiedSince}", so a partly synced archive cannot be read as all-time.
        Assert.Equal(1996, records.ClassifiedSince);
    }
}
