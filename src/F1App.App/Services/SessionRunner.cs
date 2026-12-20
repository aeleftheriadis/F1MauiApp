using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using Microsoft.Extensions.Logging;

namespace F1App.Services;

/// <summary>A session the app can replay.</summary>
/// <param name="SessionKey">OpenF1 session key.</param>
/// <param name="Label">Operator-facing identity, shown next to the data.</param>
/// <param name="From">Start of the replay window.</param>
/// <param name="CircuitId">Circuit slug, so the map can tell whether it belongs to this replay.</param>
/// <param name="MeetingName">Race name as published, e.g. <c>Qatar Grand Prix</c>, or null when unknown.</param>
/// <param name="RaceDate">Published race date, used to verify the session belongs to the selected race.</param>
/// <param name="CircuitImage">Provider track-layout icon URL for the meeting, when one was already loaded.</param>
public sealed record SessionRequest(
    int SessionKey,
    string Label,
    DateTimeOffset From,
    string CircuitId,
    string? MeetingName = null,
    DateOnly? RaceDate = null,
    string? CircuitImage = null);

/// <summary>
/// Loads the selected session from OpenF1 and streams it into the snapshot store.
/// </summary>
/// <remarks>
/// <para>
/// One runner owns one replay at a time. Switching sessions cancels the current load or stream, clears
/// the store and starts again, serialised by a semaphore so two quick taps cannot interleave two loads.
/// </para>
/// <para>
/// The loop is started without awaiting, so its failure path is explicit: anything thrown is logged and
/// surfaces as <see cref="FailureReason"/>. There is no fallback to invented data - if the load fails, the
/// screens say so.
/// </para>
/// </remarks>
public sealed class SessionRunner : IAsyncDisposable
{
    /// <summary>Car used to trace the circuit outline: any car that completed a lap works.</summary>
    public const int DefaultOutlineDriver = 44;

    /// <summary>Window replayed. Thirty seconds of real running is roughly 2 400 samples.</summary>
    public static readonly TimeSpan ReplayWindow = TimeSpan.FromSeconds(30);

    private const double ReplaySpeedFactor = 2d;

    private readonly OpenF1ReplayLoader _loader;
    private readonly DefaultSessionResolver _resolver;
    private readonly TelemetrySnapshotStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly IClock _clock;
    private readonly ILogger<SessionRunner> _logger;
    private readonly ReplayPauseGate _pause = new();
    // Keep the gate valid for queued callers during shutdown; it never creates a native wait handle.
    private readonly SemaphoreSlim _switchLock = new(1, 1);
    private bool _disposed;
    private CancellationTokenSource? _cancellation;
    private Task? _loop;
    private ReplayState _state = new(0, null, ReplayPhase.Idle, null, "resolving session");

    public SessionRunner(
        OpenF1ReplayLoader loader,
        DefaultSessionResolver resolver,
        TelemetrySnapshotStore store,
        TimeProvider timeProvider,
        IClock clock,
        ILogger<SessionRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);

        _loader = loader;
        _resolver = resolver;
        _store = store;
        _timeProvider = timeProvider;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>The current request, lifecycle and accepted recording, read together.</summary>
    public ReplayState State => Volatile.Read(ref _state);

    /// <summary>Circuit geometry for the session being replayed.</summary>
    public TrackOutline? Outline => State.Session?.Outline;

    /// <summary>Identity of the session being replayed.</summary>
    public string SessionLabel => State.Label;

    /// <summary>Circuit slug of the session being replayed.</summary>
    public string CircuitId => State.Request?.CircuitId ?? string.Empty;

    /// <summary>Race name as the feeds publish it, or empty when the request did not carry one.</summary>
    public string MeetingName => State.Request?.MeetingName ?? string.Empty;

    /// <summary>Provider track-layout icon URL carried by the request, or null when it carries none.</summary>
    public string? CircuitImage => State.Request?.CircuitImage;

    /// <summary>OpenF1 key of the requested session.</summary>
    public int SessionKey => State.Request?.SessionKey ?? 0;

    /// <summary>Samples of the loaded replay window, for charts.</summary>
    public ReplaySession? Loaded => State.Session;

    internal long Generation => State.Generation;

    /// <summary>Why there is no data, when there is none.</summary>
    public string? FailureReason => State is { Phase: ReplayPhase.Unavailable } state ? state.Status : null;

    /// <summary>Copies frames only when they still belong to the requested drawable generation.</summary>
    public bool TryReadReplay(long? expectedGeneration, Span<TelemetryFrame> frames, out ReplayState state, out int count)
    {
        state = State;
        count = 0;
        if (!state.IsDrawable || (expectedGeneration is { } expected && state.Generation != expected))
        {
            return false;
        }

        var read = _store.ReadInto(frames);
        var after = State;
        if (after.Generation == state.Generation && after.IsDrawable)
        {
            count = read;
        }

        state = after;
        return count != 0;
    }

    /// <summary>Stops the current replay and leaves the store empty without resolving another one.</summary>
    public async Task ClearAsync(string reason, CancellationToken cancellationToken = default)
    {
        await _switchLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return;
            }

            await StopAsync().ConfigureAwait(false);
            _pause.Reset();
            var state = new ReplayState(Generation + 1, null, ReplayPhase.Unavailable, null, reason);
            _store.Reset();
            Volatile.Write(ref _state, state);
        }
        finally
        {
            _switchLock.Release();
        }
    }

    /// <summary>Freezes the loaded recording at its current frame; false when there is nothing to pause.</summary>
    public bool Pause()
    {
        var state = State;
        if (state.Phase != ReplayPhase.Ready)
        {
            return false;
        }

        _pause.Pause();
        Volatile.Write(ref _state, state with { Phase = ReplayPhase.Paused, Status = "replay paused · recorded frame" });
        return true;
    }

    /// <summary>Continues the same recording from its paused frame without catching up.</summary>
    public bool Resume()
    {
        var state = State;
        if (state.Phase != ReplayPhase.Paused)
        {
            return false;
        }

        _pause.Resume();
        Volatile.Write(ref _state, state with { Phase = ReplayPhase.Ready, Status = "recorded replay" });
        return true;
    }

    /// <summary>Starts the initial replay if the runner is idle and not shutting down.</summary>
    public void Start()
    {
        if (!_switchLock.Wait(0))
        {
            return;
        }

        try
        {
            if (!_disposed && _loop is null)
            {
                StartReplay(null, null);
            }
        }
        finally
        {
            _switchLock.Release();
        }
    }

    private long StartReplay(SessionRequest? request, TaskCompletionSource<string?>? ready)
    {
        _pause.Reset();
        var state = new ReplayState(Generation + 1, request, ReplayPhase.Loading, null,
            request is null ? "resolving session" : "loading recorded session");
        Volatile.Write(ref _state, state);
        _store.Reset();
        _cancellation = new CancellationTokenSource();
        _loop = RunAsync(state, ready, _cancellation.Token);
        return state.Generation;
    }

    /// <summary>Accepts a replay and returns its generation without waiting for data; zero during shutdown.</summary>
    public Task<long> RequestReplayAsync(SessionRequest request, CancellationToken cancellationToken) =>
        SwitchAsync(request, ready: null, cancellationToken);

    /// <summary>Replaces the current replay and waits for the first usable sample or terminal failure.</summary>
    /// <returns>Null on readiness, otherwise the reason this attempt did not become ready.</returns>
    public async Task<string?> SwitchToAsync(SessionRequest request, CancellationToken cancellationToken)
    {
        var ready = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var generation = await SwitchAsync(request, ready, cancellationToken).ConfigureAwait(false);
        if (generation == 0)
        {
            return "replay is shutting down";
        }

        var reason = await ready.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        return generation == Generation ? reason : "a newer replay replaced this request";
    }

    private async Task<long> SwitchAsync(
        SessionRequest request, TaskCompletionSource<string?>? ready, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _switchLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return 0;
            }

            await StopAsync().ConfigureAwait(false);
            return StartReplay(request, ready);
        }
        finally
        {
            _switchLock.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _switchLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            await StopAsync().ConfigureAwait(false);
            _pause.Reset();
            Volatile.Write(ref _state, State with
            {
                Phase = ReplayPhase.Unavailable,
                Session = null,
                Status = "replay is shutting down",
            });
            _store.Reset();
        }
        finally
        {
            _switchLock.Release();
        }
    }

    private async Task StopAsync()
    {
        if (_cancellation is null || _loop is null)
        {
            return;
        }

        await _cancellation.CancelAsync().ConfigureAwait(false);

        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected when the user switches sessions or the app shuts down.
        }

        _cancellation.Dispose();
        _cancellation = null;
        _loop = null;
    }

    private async Task RunAsync(ReplayState state, TaskCompletionSource<string?>? ready, CancellationToken cancellationToken)
    {
        try
        {
            // No pick yet: resolve the current weekend's latest finished session. There is no hardcoded
            // fallback: if nothing resolves, the replay does not start and the screens say so, rather than
            // presenting a two-year-old session as if it were current.
            var request = state.Request ?? await _resolver.ResolveAsync(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            if (request is null)
            {
                Fail("no finished session available to replay");
                return;
            }

            if (state.Request is null)
            {
                Publish(state with { Request = request, Status = "loading recorded session" });
            }

            var loaded = await _loader
                .LoadAsync(
                    request.SessionKey,
                    request.Label,
                    request.From,
                    ReplayWindow,
                    DefaultOutlineDriver,
                    cancellationToken)
                .ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            switch (loaded)
            {
                case ReplaySession session:
                    _logger.LogInformation(
                        "Loaded {Label}: {Points} outline points, {Samples} samples.",
                        session.Label,
                        session.Outline.Points.Length,
                        session.Samples.Length);

                    var source = new ReplayTelemetrySource(session, ReplaySpeedFactor, _timeProvider, _pause);
                    var hasSample = false;
                    await foreach (var frame in source.StreamAsync(cancellationToken).ConfigureAwait(false))
                    {
                        await _pause.WaitWhilePausedAsync(cancellationToken).ConfigureAwait(false);
                        if (_store.TryApply(frame) && !hasSample)
                        {
                            hasSample = true;
                            Publish(state with { Phase = ReplayPhase.Ready, Session = session, Status = "recorded replay" });
                            ready?.TrySetResult(null);
                        }
                    }

                    if (hasSample)
                    {
                        _pause.Resume();
                        Publish(state with { Phase = ReplayPhase.Ended, Status = "replay ended · last recorded frame" });
                    }
                    else
                    {
                        Fail("no usable telemetry samples in the replay window");
                    }

                    _logger.LogInformation(
                        "Replay of {Label} finished at {Time}: {Applied} applied, {Rejected} rejected.",
                        session.Label,
                        _clock.UtcNow,
                        _store.AppliedCount,
                        _store.RejectedCount);
                    break;

                case NothingPublished:
                    Fail(FetchStatus.Describe(loaded, "replay"));
                    break;

                case HttpFailure failure:
                    var reason = OpenF1Access.IsSessionRestriction(failure)
                        ? OpenF1Access.RestrictedDuringSession
                        : FetchStatus.Describe(loaded, "replay");
                    Fail(reason);
                    _logger.LogWarning("Session {Key} failed to load: {Reason}", request.SessionKey, reason);
                    break;

                case RateLimited:
                    Fail(FetchStatus.Describe(loaded, "replay"));
                    _logger.LogWarning("Session {Key} was rate limited.", request.SessionKey);
                    break;

                case null:
                    Fail("OpenF1 returned no value");
                    break;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Replay cancelled after {Applied} frames.", _store.AppliedCount);
        }
        catch (Exception exception)
        {
            Fail("session load failed; see logs");
            _logger.LogError(exception, "Session load failed after {Applied} frames.", _store.AppliedCount);
        }
        finally
        {
            ready?.TrySetResult(state.Phase == ReplayPhase.Unavailable
                ? state.Status : "replay was cancelled before it became ready");
        }

        void Fail(string reason) => Publish(state with { Phase = ReplayPhase.Unavailable, Session = null, Status = reason });

        void Publish(ReplayState next)
        {
            // Switches drain the old loop before publishing the replacement; late results must not reopen it.
            if (Generation == next.Generation)
            {
                state = next;
                Volatile.Write(ref _state, next);
            }
        }
    }
}
