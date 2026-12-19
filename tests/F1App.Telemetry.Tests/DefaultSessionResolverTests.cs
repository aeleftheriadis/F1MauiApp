using System.Net;
using F1App.Services;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Weekend;

namespace F1App.Telemetry.Tests;

public sealed class DefaultSessionResolverTests
{
    private const string BahrainIcon = "https://media.formula1.com/image/upload/track/bahrain.png";
    private const string MiamiIcon = "https://media.formula1.com/image/upload/track/miami.png";

    private const string Sessions = """
        [
          {"meeting_key":1200,"session_key":8005,"session_name":"Race","session_type":"Race","year":2026,"circuit_short_name":"Sakhir","location":"Sakhir","country_name":"Bahrain","date_start":"2026-03-01T15:00:00+00:00","date_end":"2026-03-01T17:00:00+00:00"},
          {"meeting_key":1300,"session_key":9005,"session_name":"Race","session_type":"Race","year":2026,"circuit_short_name":"Miami","location":"Miami","country_name":"USA","date_start":"2026-03-08T15:00:00+00:00","date_end":"2026-03-08T17:00:00+00:00"}
        ]
        """;

    private const string Meetings = """
        [
          {"meeting_key":1200,"meeting_name":"Bahrain Grand Prix","circuit_short_name":"Sakhir","circuit_image":"https://media.formula1.com/image/upload/track/bahrain.png","is_cancelled":false},
          {"meeting_key":1300,"meeting_name":"Miami Grand Prix","circuit_short_name":"Miami","circuit_image":"https://media.formula1.com/image/upload/track/miami.png","is_cancelled":false}
        ]
        """;

    private static DefaultSessionResolver Create(StubHttpHandler handler, DateTimeOffset now)
    {
        var time = new FixedClock(now);
        var client = new OpenF1Client(new HttpClient(handler), RequestGate.ForRequestsPerMinute(6000, time, burst: 40));
        var composer = new TimetableComposer(
            new OpenF1WeekendLoader(client, time),
            new BlacktopClient(new HttpClient(handler), RequestGate.ForRequestsPerMinute(60, time), string.Empty),
            time);
        return new DefaultSessionResolver(composer, new OpenF1CircuitCatalogue(client), time);
    }

    private static StubHttpHandler Season()
    {
        return new StubHttpHandler()
            .Map("meetings?year=", HttpStatusCode.OK, Meetings)
            .Map("sessions?year=", HttpStatusCode.OK, Sessions);
    }

    [Fact]
    public async Task ResolveAsync_FinishedTimetableSession_CarriesTheMeetingCircuitImage()
    {
        var request = await Create(Season(), new DateTimeOffset(2026, 3, 8, 20, 0, 0, TimeSpan.Zero))
            .ResolveAsync(CancellationToken.None);

        Assert.NotNull(request);
        Assert.Equal(9005, request.SessionKey);
        Assert.Equal("Miami Grand Prix", request.MeetingName);
        Assert.Equal(MiamiIcon, request.CircuitImage);
    }

    [Fact]
    public async Task ResolveAsync_CatalogueFallbackBeforeTheWeekend_CarriesTheCatalogueCircuitImage()
    {
        var request = await Create(Season(), new DateTimeOffset(2026, 3, 2, 12, 0, 0, TimeSpan.Zero))
            .ResolveAsync(CancellationToken.None);

        Assert.NotNull(request);
        Assert.Equal(8005, request.SessionKey);
        Assert.Equal(BahrainIcon, request.CircuitImage);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
