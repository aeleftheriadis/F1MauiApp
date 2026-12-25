using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>Honest Paddock season profile built from cached Grand Prix classifications.</summary>
public sealed class DriverSeasonProfileTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-season-profile-{Guid.NewGuid():N}.db");

    private static RaceResultRow Row(
        int round,
        string driverId,
        int? position,
        int? grid,
        string status = "Finished",
        string constructorId = "team",
        int season = 2024) => new(
            season,
            round,
            driverId,
            driverId.ToUpperInvariant(),
            driverId,
            constructorId,
            position,
            position?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "R",
            grid,
            status);

    [Fact]
    public void Build_ComputesAllThreeHonestAxesFromCachedClassifications()
    {
        var rows = ImmutableArray.Create(
            Row(1, "ver", 1, 3),
            Row(1, "per", 2, 1),
            Row(2, "ver", 2, 1, status: "Lapped"),
            Row(2, "per", 3, 2),
            Row(3, "ver", 12, 10, status: "+1 Lap"),
            Row(4, "ver", null, 5, status: "Engine"),
            Row(5, "ver", 5, 2, status: "Disqualified"));

        var profile = DriverSeasonProfileBuilder.Build(2024, "ver", rows);

        Assert.True(profile.IsAvailable);
        Assert.False(profile.IsPartialSeason);
        Assert.Equal(5, profile.CachedRaces);
        Assert.Equal(5, profile.LastCachedRound);
        Assert.Equal(5, profile.DriverEntries);
        Assert.Equal(3, profile.ClassifiedFinishes);
        Assert.Equal(2, profile.PointsFinishes);
        Assert.Equal(3, profile.GridClassifiedRaces);
        Assert.Equal(1d / 3d, profile.MeanPositionMinusGrid!.Value, 6);

        Assert.Equal(
            new[]
            {
                DriverSeasonProfileBuilder.ClassifiedFinishesName,
                DriverSeasonProfileBuilder.PointsFinishRateName,
                DriverSeasonProfileBuilder.GridToFinishDeltaName,
            },
            profile.Axes.Select(static axis => axis.Name));
        Assert.Equal("3 of 5 (60%)", profile.Axes[0].Value);
        Assert.Equal("2 of 3 (66.7%)", profile.Axes[1].Value);
        Assert.Equal("+0.3 places", profile.Axes[2].Value);

        Assert.Contains("P10 or better", profile.Axes[1].Definition, StringComparison.Ordinal);
        Assert.Contains("top-10 rule", profile.Axes[1].Definition, StringComparison.Ordinal);
        Assert.Contains("Finished, Lapped or +N laps", profile.Axes[0].Definition, StringComparison.Ordinal);
        Assert.Contains("cached Jolpica Grand Prix classifications", profile.Axes[2].Definition, StringComparison.Ordinal);
        Assert.All(profile.Axes, static axis => Assert.Contains(axis.Name, axis.AccessibleText, StringComparison.Ordinal));

        Assert.Contains("5 races in 2024 through round 5", profile.Coverage, StringComparison.Ordinal);
        Assert.Contains("5 ver entries", profile.Coverage, StringComparison.Ordinal);
        Assert.Equal(string.Empty, profile.UnavailableReason);
    }

    [Fact]
    public void Build_NoCachedClassificationsIsExplicitlyUnavailable()
    {
        var profile = DriverSeasonProfileBuilder.Build(2025, "ver", []);

        Assert.False(profile.IsAvailable);
        Assert.Empty(profile.Axes);
        Assert.Equal(0, profile.CachedRaces);
        Assert.Equal(0, profile.DriverEntries);
        Assert.Null(profile.MeanPositionMinusGrid);
        Assert.Contains("none for 2025", profile.Coverage, StringComparison.Ordinal);
        Assert.Contains("no cached Grand Prix classifications for 2025", profile.UnavailableReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_DriverMissingFromCachedSeasonReportsCoverageAndUnavailable()
    {
        var rows = ImmutableArray.Create(Row(1, "ham", 1, 1));

        var profile = DriverSeasonProfileBuilder.Build(2024, "ver", rows);

        Assert.False(profile.IsAvailable);
        Assert.Empty(profile.Axes);
        Assert.Equal(1, profile.CachedRaces);
        Assert.Equal(0, profile.DriverEntries);
        Assert.Contains("1 race in 2024", profile.Coverage, StringComparison.Ordinal);
        Assert.Contains("0 ver entries", profile.Coverage, StringComparison.Ordinal);
        Assert.Contains("no cached classifications for ver in 2024", profile.UnavailableReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_PartialSeasonShowsCachedCoverageInsteadOfInventingAMissingDenominator()
    {
        var rows = ImmutableArray.Create(
            Row(1, "ver", 1, 1),
            Row(3, "ver", 2, 2),
            Row(5, "ver", 3, 3));

        var profile = DriverSeasonProfileBuilder.Build(2024, "VER", rows);

        Assert.True(profile.IsAvailable);
        Assert.True(profile.IsPartialSeason);
        Assert.Equal(3, profile.CachedRaces);
        Assert.Equal(5, profile.LastCachedRound);
        Assert.Contains("3 races in 2024 through round 5 (partial season)", profile.Coverage, StringComparison.Ordinal);
        Assert.DoesNotContain("missing", profile.Coverage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_GridUnavailableOmitsTheAxisAndMarksFewerThanThreeAxesUnavailable()
    {
        var rows = ImmutableArray.Create(
            Row(1, "ver", 1, null),
            Row(2, "ver", 2, 0),
            Row(3, "ver", 11, null));

        var profile = DriverSeasonProfileBuilder.Build(2024, "ver", rows);

        Assert.Equal(3, profile.DriverEntries);
        Assert.Equal(3, profile.ClassifiedFinishes);
        Assert.Equal(0, profile.GridClassifiedRaces);
        Assert.Null(profile.MeanPositionMinusGrid);
        Assert.Equal(2, profile.Axes.Length);
        Assert.DoesNotContain(profile.Axes, static axis => axis.Name == DriverSeasonProfileBuilder.GridToFinishDeltaName);
        Assert.False(profile.IsAvailable);
        Assert.Contains("fewer than 3 honest axes", profile.UnavailableReason, StringComparison.Ordinal);
        Assert.Contains("grid-to-finish gain", profile.UnavailableReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_AllRetirementsDoesNotSubstituteZeroForRateOrGrid()
    {
        var rows = ImmutableArray.Create(
            Row(1, "ver", null, 1, status: "Engine"),
            Row(2, "ver", null, 2, status: "Collision"),
            Row(3, "ver", 1, 3, status: "Disqualified"));

        var profile = DriverSeasonProfileBuilder.Build(2024, "ver", rows);

        Assert.Equal(3, profile.DriverEntries);
        Assert.Equal(0, profile.ClassifiedFinishes);
        Assert.Null(profile.MeanPositionMinusGrid);
        var axis = Assert.Single(profile.Axes);
        Assert.Equal(DriverSeasonProfileBuilder.ClassifiedFinishesName, axis.Name);
        Assert.Equal("0 of 3 (0%)", axis.Value);
        Assert.False(profile.IsAvailable);
        Assert.Contains("points-finish rate", profile.UnavailableReason, StringComparison.Ordinal);
        Assert.Contains("grid-to-finish gain", profile.UnavailableReason, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_ZeroGainTiesAndTeamChangesCountAcrossConstructors()
    {
        var rows = ImmutableArray.Create(
            Row(1, "driver", 5, 5, constructorId: "alpha"),
            Row(2, "driver", 10, 10, constructorId: "beta"),
            Row(3, "other", 1, 1, constructorId: "beta"));

        var profile = DriverSeasonProfileBuilder.Build(2024, "DRIVER", rows);

        Assert.True(profile.IsAvailable);
        Assert.Equal(2, profile.DriverEntries);
        Assert.Equal(2, profile.ClassifiedFinishes);
        Assert.Equal(2, profile.PointsFinishes);
        Assert.Equal(2, profile.GridClassifiedRaces);
        Assert.Equal(0d, profile.MeanPositionMinusGrid);
        Assert.Equal("0.0 places", profile.Axes[2].Value);
        Assert.Equal("2 of 2 (100%)", profile.Axes[1].Value);
    }

    [Fact]
    public async Task GetAsync_ReadsOnlyCachedSeasonRowsWithoutBackfillOrRewrite()
    {
        var now = new DateTimeOffset(2024, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var cache = new SqliteFactsCache(_path);
        await cache.WriteSeasonResultsAsync(
            2024,
            [Row(1, "ver", 1, 1), Row(2, "ver", 2, 2)],
            now,
            CancellationToken.None);

        var service = new DriverSeasonProfileService(cache);

        var cached = await service.GetAsync(2024, "ver", CancellationToken.None);
        var absent = await service.GetAsync(2023, "ver", CancellationToken.None);

        Assert.True(cached.IsAvailable);
        Assert.Equal(2, cached.ClassifiedFinishes);
        Assert.False(absent.IsAvailable);
        Assert.Contains("no cached Grand Prix classifications for 2023", absent.UnavailableReason, StringComparison.Ordinal);
        Assert.Null(await cache.ReadSeasonResultsFetchedAtAsync(2023, CancellationToken.None));
        Assert.Equal(now, await cache.ReadSeasonResultsFetchedAtAsync(2024, CancellationToken.None));
        Assert.Equal(new[] { 2024 }, (await cache.ReadSeasonResultSeasonsAsync(CancellationToken.None)).ToArray());
        Assert.All(
            await cache.ReadAllSeasonResultsAsync(CancellationToken.None),
            static row => Assert.Equal(2024, row.Season));
    }

    [Fact]
    public async Task GetAsync_WithoutCacheReportsUnavailableInsteadOfFetching()
    {
        var service = new DriverSeasonProfileService(null);

        var profile = await service.GetAsync(2024, "ver", CancellationToken.None);

        Assert.False(profile.IsAvailable);
        Assert.Empty(profile.Axes);
        Assert.Contains("no cached Grand Prix classifications for 2024", profile.UnavailableReason, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_path);
        }
        catch (IOException)
        {
            // Pooled sqlite handles can outlive the test on some platforms.
        }
    }
}
