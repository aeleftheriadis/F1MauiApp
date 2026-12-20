using System.Net;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Weekend;

namespace F1App.Telemetry.Tests;

public sealed class OpenF1WeekendLoaderTests
{
    /// <summary>Two consecutive rounds, the first cancelled, with the clock inside the cancelled one.</summary>
    private const string Sessions = """
        [
          {"meeting_key":1282,"session_key":9005,"session_name":"Race","session_type":"Race","year":2026,"circuit_short_name":"Sakhir","location":"Sakhir","country_name":"Bahrain","date_start":"2026-04-12T15:00:00+00:00","date_end":"2026-04-12T17:00:00+00:00"},
          {"meeting_key":1300,"session_key":9105,"session_name":"Race","session_type":"Race","year":2026,"circuit_short_name":"Miami","location":"Miami","country_name":"USA","date_start":"2026-05-03T19:00:00+00:00","date_end":"2026-05-03T21:00:00+00:00"}
        ]
        """;

    private const string Meetings = """
        [
          {"meeting_key":1282,"meeting_name":"Bahrain Grand Prix","circuit_short_name":"Sakhir","is_cancelled":true},
          {"meeting_key":1300,"meeting_name":"Miami Grand Prix","circuit_short_name":"Miami","circuit_image":"https://media.formula1.com/image/upload/track/miami.png","is_cancelled":false}
        ]
        """;

    private static OpenF1WeekendLoader Create(StubHttpHandler handler, DateTimeOffset now)
    {
        var client = new OpenF1Client(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        return new OpenF1WeekendLoader(client, new FixedClock(now));
    }

    [Fact]
    public async Task LoadAsync_SkipsARoundTheCalendarFlagsAsCancelled()
    {
        // The clock sits inside the cancelled round, so the old selection would have picked it: OpenF1
        // still publishes its five sessions, which is exactly why the flag has to be read.
        var handler = new StubHttpHandler()
            .Map("meetings?year=", HttpStatusCode.OK, Meetings)
            .Map("sessions?year=", HttpStatusCode.OK, Sessions);

        var schedule = UnionAssert.Success(
            await Create(handler, new DateTimeOffset(2026, 4, 11, 12, 0, 0, TimeSpan.Zero)).LoadAsync(2026, CancellationToken.None));

        Assert.Equal(1300, schedule.MeetingKey);
        Assert.Equal("Miami Grand Prix", schedule.MeetingName);
        Assert.Equal("https://media.formula1.com/image/upload/track/miami.png", schedule.CircuitImage);
    }

    [Fact]
    public async Task LoadAsync_StillPicksARoundWhenTheMeetingsRequestFails()
    {
        // Failing open keeps the hub on the timetable it already has rather than blanking it: the
        // cancelled round comes back, which is the old behaviour and better than no weekend at all.
        var handler = new StubHttpHandler()
            .Map("meetings?year=", HttpStatusCode.InternalServerError, "{}")
            .Map("sessions?year=", HttpStatusCode.OK, Sessions);

        var schedule = UnionAssert.Success(
            await Create(handler, new DateTimeOffset(2026, 4, 11, 12, 0, 0, TimeSpan.Zero)).LoadAsync(2026, CancellationToken.None));

        Assert.Equal(1282, schedule.MeetingKey);
        Assert.Null(schedule.CircuitImage);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
