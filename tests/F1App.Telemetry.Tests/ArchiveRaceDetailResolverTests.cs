using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class ArchiveRaceDetailResolverTests
{
    private static readonly DateOnly RaceDate = new(2024, 7, 7);

    [Fact]
    public async Task ResolveRoundAsync_UsesUniqueCalendarDateInsteadOfSeedRound()
    {
        var resolver = new ArchiveRaceDetailResolver(new Calendar(
            ImmutableArray.Create(Race(5, 6), Race(6, 7), Race(7, 8))));

        Assert.Equal(6, await resolver.ResolveRoundAsync(2024, RaceDate, CancellationToken.None));
    }

    [Fact]
    public async Task ResolveRoundAsync_RejectsAmbiguousAndMissingCalendarDates()
    {
        var ambiguous = new ArchiveRaceDetailResolver(new Calendar(ImmutableArray.Create(Race(5, 7), Race(6, 7))));
        var missing = new ArchiveRaceDetailResolver(new Calendar(ImmutableArray.Create(Race(5, 6), Race(6, 8))));

        Assert.Null(await ambiguous.ResolveRoundAsync(2024, RaceDate, CancellationToken.None));
        Assert.Null(await missing.ResolveRoundAsync(2024, RaceDate, CancellationToken.None));
    }

    [Fact]
    public async Task ResolveRoundAsync_RefusalAndOfflineDoNotSupplyAResult()
    {
        var refused = new ArchiveRaceDetailResolver(new Calendar(new HttpFailure(403, "blocked")));
        var offline = new ArchiveRaceDetailResolver(new Calendar(null));

        Assert.Null(await refused.ResolveRoundAsync(2024, RaceDate, CancellationToken.None));
        Assert.Null(await offline.ResolveRoundAsync(2024, RaceDate, CancellationToken.None));
    }

    private static RaceWeekend Race(int round, int day) => new(round, 2024, round,
        new Circuit("silverstone", "Silverstone", "Silverstone Circuit", "UK"), "British Grand Prix",
        new DateTimeOffset(2024, 7, day, 0, 0, 0, TimeSpan.Zero));

    private sealed class Calendar(FetchResult<ImmutableArray<RaceWeekend>>? result) : IRaceCalendarStore
    {
        public Task<FetchResult<ImmutableArray<RaceWeekend>>> GetSeasonAsync(
            int season, bool refresh, CancellationToken cancellationToken)
        {
            Assert.Equal(2024, season);
            Assert.False(refresh);
            return result is null
                ? Task.FromException<FetchResult<ImmutableArray<RaceWeekend>>>(new HttpRequestException("offline"))
                : Task.FromResult(result.Value);
        }
    }
}
