using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class OpenF1RaceDetailSourceTests
{
    private const string Sessions = """
        [{"session_key":9500,"meeting_key":22,"session_name":"Race","session_type":"Race","year":2026,"date_start":"2026-11-29T18:00:00+00:00","date_end":"2026-11-29T20:00:00+00:00"}]
        """;
    private const string Results = """
        [{"driver_number":1,"position":1,"points":25,"number_of_laps":57,"dnf":false}]
        """;
    private const string Drivers = """
        [{"driver_number":1,"name_acronym":"NOR","full_name":"Lando Norris","team_name":"McLaren","team_colour":"FF8000"}]
        """;

    [Fact]
    public async Task CachedExactRaceDate_UsesOpenF1WithoutAnyNetworkClient()
    {
        var path = DbPath();
        try
        {
            var now = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
            var cache = new SqlitePayloadCache(path);
            await cache.WriteAsync("sessions?year=2026", Sessions, now, CancellationToken.None);
            await cache.WriteAsync("session_result?session_key=9500", Results, now, CancellationToken.None);
            await cache.WriteAsync("drivers?session_key=9500", Drivers, now, CancellationToken.None);
            var source = new OpenF1RaceDetailSource(cache, new FixedNow(now));

            var detail = await source.TryCachedAsync(2026, 22, new DateOnly(2026, 11, 29), "Qatar Grand Prix", "Lusail", CancellationToken.None);

            Assert.NotNull(detail);
            Assert.Equal("OpenF1 cached session result", detail!.Source);
            var row = Assert.Single(detail.Classification);
            Assert.Equal("1", row.Position);
            Assert.Equal("Lando Norris", row.DriverName);
            Assert.Equal("McLaren", row.Constructor);
            Assert.Equal(25, row.Points);
            Assert.True(detail.QualifyingUnavailable);
            Assert.True(detail.PitStopsUnavailable);
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public async Task WrongRaceDate_NeverUsesTheCachedSession()
    {
        var path = DbPath();
        try
        {
            var now = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
            var cache = new SqlitePayloadCache(path);
            await cache.WriteAsync("sessions?year=2026", Sessions, now, CancellationToken.None);
            await cache.WriteAsync("session_result?session_key=9500", Results, now, CancellationToken.None);
            await cache.WriteAsync("drivers?session_key=9500", Drivers, now, CancellationToken.None);
            var source = new OpenF1RaceDetailSource(cache, new FixedNow(now));

            Assert.Null(await source.TryCachedAsync(2026, 22, new DateOnly(2026, 11, 22), "Las Vegas Grand Prix", "Las Vegas", CancellationToken.None));
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static string DbPath() =>
        Path.Combine(Path.GetTempPath(), $"f1app-openf1-detail-{Guid.NewGuid():N}.db");

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class FixedNow(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
