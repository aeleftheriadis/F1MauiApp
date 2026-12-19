using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Weekend;

namespace F1App.Telemetry.Tests;

/// <summary>
/// One timetable out of three providers, and the rule that decides which one answers.
/// </summary>
/// <remarks>
/// Measured 2026-11-28: OpenF1 answered 401 to every anonymous call while a session was live, and Blacktop's free
/// plan published the same weekend's five sessions with names, types and times but no telemetry keys.
/// </remarks>
public sealed class TimetableComposerTests
{
    private const string OpenF1Sessions = """
        [{"session_key":9663,"meeting_key":1280,"session_name":"Practice 3","session_type":"Practice","year":2026,
          "circuit_short_name":"Lusail","country_name":"Qatar","location":"Lusail International Circuit",
          "date_start":"2026-11-28T14:30:00+00:00","date_end":"2026-11-28T15:30:00+00:00"}]
        """;

    private const string OpenF1RaceSessions = """
        [{"session_key":9664,"meeting_key":1280,"session_name":"Race","session_type":"Race","year":2026,
          "circuit_short_name":"Lusail","country_name":"Qatar","location":"Lusail International Circuit",
          "date_start":"2026-11-29T16:00:00+00:00","date_end":"2026-11-29T18:00:00+00:00"}]
        """;

    private const string BlacktopEvents = """
        {"data":[
          {"id":"e-qatar","name":"Qatar Grand Prix","dateStart":"2026-11-27","dateEnd":"2026-11-29",
           "status":"in-progress",
           "location":{"name":"Lusail International Circuit","city":"Lusail","country":{"name":"Qatar"}},
           "schedule":[
             {"id":"s-fp3","name":"FP3","type":"practice","startTime":"2026-11-28T14:30:00.000Z","endTime":"2026-11-28T15:30:00.000Z","status":"live"},
             {"id":"s-quali","name":"Qualifying","type":"qualifying","startTime":"2026-11-28T18:00:00.000Z","endTime":"2026-11-28T19:00:00.000Z","status":"scheduled"},
             {"id":"s-race","name":"Race","type":"race","startTime":"2026-11-29T16:00:00.000Z","endTime":"2026-11-29T18:00:00.000Z","status":"scheduled"}]}],
         "meta":{"page":1,"limit":100,"total":1,"totalPages":1}}
        """;

    /// <summary>Qatar's weekend with two of the five session rows carrying no usable end.</summary>
    private const string BlacktopEventsWithoutEnds = """
        {"data":[
          {"id":"e-qatar","name":"Qatar Grand Prix","dateStart":"2026-11-27","dateEnd":"2026-11-29",
           "status":"in-progress",
           "location":{"name":"Lusail International Circuit","city":"Lusail","country":{"name":"Qatar"}},
           "schedule":[
             {"id":"s-fp3","name":"FP3","type":"practice","startTime":"2026-11-28T14:30:00.000Z","endTime":"2026-11-28T15:30:00.000Z","status":"completed"},
             {"id":"s-quali","name":"Qualifying","type":"qualifying","startTime":"2026-11-28T18:00:00.000Z","status":"scheduled"},
             {"id":"s-race","name":"Race","type":"race","startTime":"2026-11-29T16:00:00.000Z","endTime":"2026-11-29T16:00:00.000Z","status":"scheduled"}]}],
         "meta":{"page":1,"limit":100,"total":1,"totalPages":1}}
        """;

    [Fact]
    public async Task LoadAsync_OpenF1Answers_ReturnsItsTimetableWithReplayableKeys()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.OK, BlacktopEvents, hasKey: true);

        var timetable = UnionAssert.Success(await composer.LoadAsync(2026, CancellationToken.None));

        Assert.Equal("OpenF1", timetable.Source);
        Assert.True(timetable.TelemetryAvailable);
        Assert.Equal(9663, timetable.Schedule.Sessions[0].SessionKey);
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.Equal("OpenF1", slot.Source));
    }

    [Fact]
    public async Task LoadForRaceAsync_OpenF1Season_ReturnsTheSelectedRoundWithReplayableKeys()
    {
        var composer = Composer(OpenF1RaceSessions, HttpStatusCode.OK, BlacktopEvents, hasKey: false);

        var timetable = UnionAssert.Success(await composer.LoadForRaceAsync(
            2026,
            new DateOnly(2026, 11, 29),
            meetingKey: 1280,
            CancellationToken.None));

        Assert.Equal("OpenF1", timetable.Source);
        Assert.True(timetable.TelemetryAvailable);
        Assert.Equal(1280, timetable.Schedule.MeetingKey);
        Assert.Equal(9664, Assert.Single(timetable.Schedule.Sessions).SessionKey);
    }

    [Fact]
    public async Task LoadForRaceAsync_OpenF1Refuses_ReturnsTheMatchingBlacktopRoundWithoutTelemetry()
    {
        var composer = Composer(OpenF1RaceSessions, HttpStatusCode.Unauthorized, BlacktopEvents, hasKey: true);

        var timetable = UnionAssert.Success(await composer.LoadForRaceAsync(
            2026,
            new DateOnly(2026, 11, 29),
            meetingKey: null,
            CancellationToken.None));

        Assert.Equal("Blacktop", timetable.Source);
        Assert.False(timetable.TelemetryAvailable);
        Assert.Equal("Qatar Grand Prix", timetable.Schedule.MeetingName);
        Assert.Equal(3, timetable.Schedule.Sessions.Length);
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.Null(slot.SessionKey));
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.Equal("Blacktop", slot.Source));
    }

    [Fact]
    public async Task LoadForRaceAsync_NoRoundMatchesTheSelectedDate_ReportsNothingPublished()
    {
        var composer = Composer(OpenF1RaceSessions, HttpStatusCode.Unauthorized, BlacktopEvents, hasKey: true);

        var result = await composer.LoadForRaceAsync(
            2026,
            new DateOnly(2026, 12, 6),
            meetingKey: null,
            CancellationToken.None);

        Assert.Equal("no timetable is published for that race", UnionAssert.Nothing(result).Reason);
    }

    [Fact]
    public async Task LoadAsync_OpenF1RefusesMidSession_FallsBackToTheTimetableProvider()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.Unauthorized, BlacktopEvents, hasKey: true);

        var timetable = UnionAssert.Success(await composer.LoadAsync(2026, CancellationToken.None));

        Assert.Equal("Blacktop", timetable.Source);
        Assert.False(timetable.TelemetryAvailable);
        Assert.Equal("Qatar Grand Prix", timetable.Schedule.MeetingName);
        Assert.Equal(3, timetable.Schedule.Sessions.Length);

        // No key means no replay, and the slot says so rather than borrowing a number that does not exist.
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.Null(slot.SessionKey));
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.False(slot.HasTelemetry()));
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.Equal("Blacktop", slot.Source));
    }

    [Fact]
    public async Task LoadAsync_BlacktopFallback_KeepsTheProvidersOwnWindowAndTheRunningSessionReadsAsRunning()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.Unauthorized, BlacktopEvents, hasKey: true);

        var timetable = UnionAssert.Success(await composer.LoadAsync(2026, CancellationToken.None));
        var fp3 = timetable.Schedule.Sessions[0];

        // The provider published 14:30Z-15:30Z; a composer that closed the slot at its start would have lost it.
        Assert.Equal(new DateTimeOffset(2026, 11, 28, 14, 30, 0, TimeSpan.Zero), fp3.Start);
        Assert.Equal(new DateTimeOffset(2026, 11, 28, 15, 30, 0, TimeSpan.Zero), fp3.End);
        Assert.All(timetable.Schedule.Sessions, static slot => Assert.True(slot.End > slot.Start));

        var phase = WeekendPhaseCalculator.Evaluate(
            timetable.Schedule,
            new DateTimeOffset(2026, 11, 28, 14, 45, 0, TimeSpan.Zero));

        Assert.Equal("FP3", Assert.IsType<InSession>(phase).Session.Name);
    }

    [Fact]
    public async Task LoadAsync_BlacktopSessionsWithoutAWindow_ReportsThemInsteadOfClosingSlotsAtTheirStart()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.Unauthorized, BlacktopEventsWithoutEnds, hasKey: true);

        var failure = UnionAssert.Failure(await composer.LoadAsync(2026, CancellationToken.None));

        // Qualifying carries no endTime and the Race's end equals its start: neither is a window, so neither becomes
        // a slot. Two names in the reason, because a zero-length row on screen is indistinguishable from a real one.
        Assert.Equal(502, failure.StatusCode);
        Assert.Contains("Qualifying", failure.Reason, StringComparison.Ordinal);
        Assert.Contains("Race", failure.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoadAsync_NoGatewayConfigured_ReturnsTheScheduleTheLoaderReturnedOnItsOwn()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.OK, BlacktopEvents, hasKey: false);

        var timetable = UnionAssert.Success(await composer.LoadAsync(2026, CancellationToken.None));

        // Same fixture, same clock, through the loader the four screens used before the composer existed. With no
        // gateway configured the composer must be a pass-through: a fresh install sees exactly what it saw before.
        var old = UnionAssert.Success(await Loader(OpenF1Sessions, HttpStatusCode.OK).LoadAsync(2026, CancellationToken.None));

        Assert.Equal(old.MeetingKey, timetable.Schedule.MeetingKey);
        Assert.Equal(old.MeetingName, timetable.Schedule.MeetingName);
        Assert.Equal(old.Circuit, timetable.Schedule.Circuit);
        Assert.Equal<SessionSlot>(old.Sessions, timetable.Schedule.Sessions);
        Assert.True(timetable.TelemetryAvailable);
    }

    [Fact]
    public async Task LoadAsync_OpenF1RefusesAndNoGatewayConfigured_SurfacesOpenF1sOwnReason()
    {
        var composer = Composer(OpenF1Sessions, HttpStatusCode.Unauthorized, BlacktopEvents, hasKey: false);

        var failure = UnionAssert.Failure(await composer.LoadAsync(2026, CancellationToken.None));

        // Not "no key configured": the reason a person needs is that the provider refused.
        Assert.Equal(401, failure.StatusCode);
    }

    [Fact]
    public async Task LoadAsync_OpenF1UnpublishedAndNoGateway_KeepsTheReasonWithoutCallingBlacktop()
    {
        var gateway = new StubHttpHandler();
        var blacktop = new BlacktopClient(
            new HttpClient(gateway), RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10), string.Empty);
        var composer = new TimetableComposer(Loader("[]", HttpStatusCode.OK), blacktop, TimeProvider.System);

        var result = await composer.LoadAsync(2026, CancellationToken.None);

        Assert.Equal("no sessions published for that season", UnionAssert.Nothing(result).Reason);
        Assert.Empty(gateway.Requests);
    }

    [Fact]
    public void PickMeeting_PrefersTheRoundRunningToday_ThenTheNext_ThenTheLast()
    {
        var rounds = new[]
        {
            Round("R1", new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 3), sessions: 0),
            Round("R2", new DateOnly(2026, 11, 27), new DateOnly(2026, 11, 29), sessions: 3),
            Round("R3", new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 6), sessions: 3),
        }.ToImmutableArray();

        Assert.Equal("R2", TimetableComposer.PickMeeting(rounds, new DateOnly(2026, 11, 28))?.Name);
        Assert.Equal("R3", TimetableComposer.PickMeeting(rounds, new DateOnly(2026, 11, 30))?.Name);

        // Nothing upcoming: the most recent round that actually published a schedule - R3 is later than R2.
        Assert.Equal("R3", TimetableComposer.PickMeeting(rounds, new DateOnly(2027, 2, 1))?.Name);

        // A round with an empty schedule is not a timetable and must never be chosen.
        Assert.Equal("R2", TimetableComposer.PickMeeting(rounds, new DateOnly(2026, 3, 2))?.Name);
    }

    private static BlacktopEvent Round(string name, DateOnly start, DateOnly end, int sessions) =>
        new(name, name, start, end, "scheduled", "Circuit", "City", "Country",
            Enumerable.Range(0, sessions)
                .Select(i => new BlacktopSession(
                    $"s{i}",
                    "FP1",
                    "practice",
                    DateTimeOffset.UnixEpoch,
                    DateTimeOffset.UnixEpoch.AddHours(1),
                    "scheduled"))
                .ToImmutableArray());

    private static OpenF1WeekendLoader Loader(string openF1Body, HttpStatusCode openF1Status) =>
        new(
            new OpenF1Client(
                new HttpClient(new FixedHandler(openF1Body, openF1Status)),
                RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10)),
            TimeProvider.System);

    private static TimetableComposer Composer(
        string openF1Body,
        HttpStatusCode openF1Status,
        string blacktopBody,
        bool hasKey)
    {
        var openF1 = new OpenF1Client(
            new HttpClient(new FixedHandler(openF1Body, openF1Status)),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10));

        var blacktop = new BlacktopClient(
            new HttpClient(new FixedHandler(blacktopBody, HttpStatusCode.OK)),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10),
            // The app holds no provider key: a configured fallback is a gateway the reader runs, and no key with
            // no address is what a fresh install has.
            hasKey ? "gateway-token" : string.Empty,
            hasKey ? "https://gateway.example/" : string.Empty);

        return new TimetableComposer(
            new OpenF1WeekendLoader(openF1, TimeProvider.System),
            blacktop,
            TimeProvider.System);
    }

    private sealed class FixedHandler(string body, HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
