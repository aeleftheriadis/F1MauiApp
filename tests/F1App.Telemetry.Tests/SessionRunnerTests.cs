using System.Net;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using F1App.Telemetry.Weekend;
using Microsoft.Extensions.Logging.Abstractions;

namespace F1App.Telemetry.Tests;

public sealed class SessionRunnerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly SessionRequest Race = new(9472, "Bahrain · Race",
        new DateTimeOffset(2024, 3, 2, 15, 29, 0, TimeSpan.Zero), "bahrain");

    [Fact]
    public async Task SwitchPublishesLoadingThenReadyAfterFirstAcceptedSample()
    {
        using var transport = new ResponseBarrier(EnqueueReplay(new StubHttpHandler(), includeSecondSample: true));
        using var http = new HttpClient(transport);
        var playback = new PlaybackBarrier();
        await using var runner = Create(http, playback);
        var generation = await runner.RequestReplayAsync(Race, CancellationToken.None);
        await transport.Arrived.Task.WaitAsync(Timeout);

        Assert.Equal(ReplayPhase.Loading, runner.State.Phase);
        Assert.Null(runner.State.Session);
        Assert.Empty(Read(runner, generation));

        transport.Release.SetResult();
        var playSecondSample = await playback.NextSample.Task.WaitAsync(Timeout);
        Assert.Equal(ReplayPhase.Ready, runner.State.Phase);
        Assert.Equal(301, Assert.Single(Read(runner, generation)).SpeedKph);
        Assert.Equal(Race.SessionKey, runner.State.Session?.SessionKey);

        playSecondSample();
        await WaitForPhaseAsync(runner, ReplayPhase.Ended);
        var final = Assert.Single(Read(runner, generation));
        Assert.Equal(44, final.DriverNumber);
        Assert.Equal(302, final.SpeedKph);
    }

    [Fact]
    public async Task SameKeyReplacementMakesPreviousGenerationUnreadable()
    {
        var responses = EnqueueReplay(new StubHttpHandler());
        EnqueueReplay(responses);
        using var http = new HttpClient(responses);
        await using var runner = Create(http);
        var first = await runner.RequestReplayAsync(Race, CancellationToken.None);
        await WaitForPhaseAsync(runner, ReplayPhase.Ended);
        var next = await runner.RequestReplayAsync(Race, CancellationToken.None);
        await WaitForPhaseAsync(runner, ReplayPhase.Ended);

        Assert.True(next > first);
        Assert.Empty(Read(runner, first));
        Assert.Single(Read(runner, next));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "[]", "no GPS positions for that car in the outline window")]
    [InlineData(HttpStatusCode.TooManyRequests, "{}", "retry")]
    [InlineData(HttpStatusCode.Unauthorized, "{\"detail\":\"restricted to authenticated users until the session ends\"}", "OpenF1 restricts anonymous access")]
    public async Task FailedReplacementDoesNotReadOldFrames(HttpStatusCode status, string body, string expected)
    {
        var responses = EnqueueReplay(new StubHttpHandler()).Enqueue(status, body);
        using var http = new HttpClient(responses);
        await using var runner = Create(http);
        Assert.Null(await runner.SwitchToAsync(Race, CancellationToken.None));
        var first = runner.State.Generation;
        Assert.Single(Read(runner, first));

        var reason = await runner.SwitchToAsync(Race, CancellationToken.None);

        Assert.Contains(expected, reason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ReplayPhase.Unavailable, runner.State.Phase);
        Assert.NotEqual(first, runner.State.Generation);
        Assert.Empty(Read(runner, null));
        Assert.Empty(Read(runner, first));
    }

    [Fact]
    public async Task TransportFailureSettlesWithoutPublishingFrames()
    {
        using var http = new HttpClient(new FailingTransport());
        await using var runner = Create(http);

        Assert.Equal("session load failed; see logs", await runner.SwitchToAsync(Race, CancellationToken.None));
        Assert.Equal(ReplayPhase.Unavailable, runner.State.Phase);
        Assert.Null(runner.State.Session);
        Assert.Empty(Read(runner, null));
    }

    [Fact]
    public async Task RejectedSamplesNeverBecomeDrawable()
    {
        using var http = new HttpClient(EnqueueReplay(new StubHttpHandler(), driver: 100));
        await using var runner = Create(http);

        Assert.Equal("no usable telemetry samples in the replay window",
            await runner.SwitchToAsync(Race, CancellationToken.None));

        Assert.Equal(ReplayPhase.Unavailable, runner.State.Phase);
        Assert.Empty(Read(runner, null));
    }

    [Fact]
    public async Task SupersededLoadIsDrainedBeforeReplacementAndDisposalIsRepeatable()
    {
        using var transport = new ResponseBarrier(EnqueueReplay(new StubHttpHandler()));
        using var http = new HttpClient(transport);
        await using var runner = Create(http);
        var waiting = runner.SwitchToAsync(Race, CancellationToken.None);
        await transport.Arrived.Task.WaitAsync(Timeout);
        var newer = await runner.RequestReplayAsync(Race with { Label = "Replacement" }, CancellationToken.None).WaitAsync(Timeout);

        Assert.NotNull(await waiting.WaitAsync(Timeout));
        await WaitForPhaseAsync(runner, ReplayPhase.Ended);
        Assert.Equal(newer, runner.State.Generation);
        Assert.Equal("Replacement", runner.State.Session?.Label);
        Assert.Single(Read(runner, newer));

        await runner.DisposeAsync();
        await runner.DisposeAsync();
        Assert.Empty(Read(runner, newer));
        Assert.Equal("replay is shutting down", await runner.SwitchToAsync(Race, CancellationToken.None));
    }

    [Fact]
    public async Task PauseHoldsFrameUntilResumeThenFinishes()
    {
        using var http = new HttpClient(EnqueueReplay(new StubHttpHandler(), includeSecondSample: true));
        await using var runner = Create(http);

        Assert.Null(await runner.SwitchToAsync(Race, CancellationToken.None));
        Assert.True(runner.Pause());
        await Task.Delay(100);

        Assert.Equal(ReplayPhase.Paused, runner.State.Phase);
        var held = Assert.Single(Read(runner, runner.State.Generation));
        Assert.Equal(301, held.SpeedKph);

        Assert.True(runner.Resume());
        await WaitForPhaseAsync(runner, ReplayPhase.Ended);
        Assert.Equal(302, Assert.Single(Read(runner, runner.State.Generation)).SpeedKph);
    }

    [Fact]
    public async Task ClearRemovesAcceptedReplayAndCannotResurrectItsFrames()
    {
        using var http = new HttpClient(EnqueueReplay(new StubHttpHandler()));
        await using var runner = Create(http);
        Assert.Null(await runner.SwitchToAsync(Race, CancellationToken.None));
        var generation = runner.State.Generation;

        await runner.ClearAsync("no replay selected for this race", CancellationToken.None);

        Assert.Equal(ReplayPhase.Unavailable, runner.State.Phase);
        Assert.NotEqual(generation, runner.State.Generation);
        Assert.Empty(Read(runner, generation));
        Assert.Empty(Read(runner, null));
        Assert.False(runner.Pause());
        Assert.False(runner.Resume());
    }

    private static async Task WaitForPhaseAsync(SessionRunner runner, ReplayPhase phase)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        while (runner.State.Phase != phase)
        {
            Assert.False(timeout.IsCancellationRequested, $"Replay is {runner.State.Phase}: {runner.State.Status}");
            await Task.Yield();
        }
    }

    private static TelemetryFrame[] Read(SessionRunner runner, long? generation)
    {
        Span<TelemetryFrame> frames = stackalloc TelemetryFrame[2];
        var drawable = runner.TryReadReplay(generation, frames, out _, out var count);
        Assert.Equal(count > 0, drawable);
        return frames[..count].ToArray();
    }

    private static SessionRunner Create(HttpClient http, TimeProvider? playbackTime = null)
    {
        var time = TimeProvider.System;
        var client = new OpenF1Client(http, RequestGate.ForRequestsPerMinute(6000, time, burst: 40));
        var blacktop = new BlacktopClient(http, RequestGate.ForRequestsPerMinute(60, time), string.Empty);
        var resolver = new DefaultSessionResolver(new TimetableComposer(new OpenF1WeekendLoader(client, time), blacktop, time),
            new(client), time);
        return new SessionRunner(new OpenF1ReplayLoader(client, new OpenF1TrackOutlineLoader(client)), resolver,
            new TelemetrySnapshotStore(), playbackTime ?? time, new FixedClock(), NullLogger<SessionRunner>.Instance);
    }

    private static StubHttpHandler EnqueueReplay(StubHttpHandler responses, int driver = 44, bool includeSecondSample = false)
    {
        var secondPosition = includeSecondSample ?
            $$""",{"driver_number":{{driver}},"date":"2024-03-02T15:29:01+00:00","x":1,"y":0}""" : string.Empty;
        var secondTelemetry = includeSecondSample ?
            $$""",{"driver_number":{{driver}},"date":"2024-03-02T15:29:01+00:00","speed":302}""" : string.Empty;
        return responses
            .Enqueue(HttpStatusCode.OK, OpenF1ReplayLoaderTests.OutlineJson(44))
            .Enqueue(HttpStatusCode.OK, $$"""[{"driver_number":{{driver}},"date":"2024-03-02T15:29:00+00:00","x":0,"y":0}{{secondPosition}}]""")
            .Enqueue(HttpStatusCode.OK, $$"""[{"driver_number":{{driver}},"date":"2024-03-02T15:29:00+00:00","speed":301}{{secondTelemetry}}]""")
            .Enqueue(HttpStatusCode.OK, "[]");
    }

    private sealed class PlaybackBarrier : TimeProvider
    {
        public TaskCompletionSource<Action> NextSample { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override DateTimeOffset GetUtcNow() => Race.From;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = System.CreateTimer(callback, state, global::System.Threading.Timeout.InfiniteTimeSpan, period);
            NextSample.SetResult(() => timer.Change(TimeSpan.Zero, period));
            return timer;
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => Race.From;
    }

    private sealed class FailingTransport : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("no network"));
    }

    private sealed class ResponseBarrier(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public TaskCompletionSource Arrived { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Arrived.TrySetResult())
            {
                await Release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }
}
