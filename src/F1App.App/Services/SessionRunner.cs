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
public sealed record SessionRequest(
    int SessionKey,
    string Label,
    DateTimeOffset From,
    string CircuitId,
    string? MeetingName = null);

internal sealed record ReplayFailure(string SessionLabel, string Reason);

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
    // Keep the gate valid for queued callers during shutdown; it never creates a native wait handle.
    private readonly SemaphoreSlim _switchLock = new(1, 1);
    private bool _disposed;
    private CancellationTokenSource? _cancellation;
    private Task? _loop;
    private SessionRequest? _request;
    private volatile ReplaySession? _loaded;
    private volatile ReplayFailure? _failure;
    private long _generation;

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

    /// <summary>Circuit geometry for the session being replayed.</summary>
    public TrackOutline? Outline { get; private set; }

    /// <summary>Identity of the session being replayed.</summary>
    public string SessionLabel { get; private set; } = "resolving session";

    /// <summary>Circuit slug of the session being replayed.</summary>
    public string CircuitId { get; private set; } = string.Empty;

    /// <summary>Race name as the feeds publish it, or empty when the request did not carry one.</summary>
    public string MeetingName { get; private set; } = string.Empty;

    /// <summary>OpenF1 key of the session being replayed.</summary>
    public int SessionKey { get; private set; }

    /// <summary>Samples of the loaded replay window, for charts.</summary>
    public ReplaySession? Loaded => _loaded;

    internal long Generation => Interlocked.Read(ref _generation);

    /// <summary>Why there is no data, when there is none.</summary>
    public string? FailureReason => _failure?.Reason;

    internal ReplayFailure? Failure => _failure;

    /// <summary>Starts the initial replay if the runner is idle and not shutting down.</summary>
    public void Start()
    {
        if (!_switchLock.Wait(0))
        {
            return;
        }

        try
        {
            if (!_disposed)
            {
                Start(null);
            }
        }
        finally
        {
            _switchLock.Release();
        }
    }

    private void Start(TaskCompletionSource<string?>? ready)
    {
        if (_loop is not null)
        {
            return;
        }

        _cancellation = new CancellationTokenSource();
        _loop = RunAsync(ready, _cancellation.Token);
    }

    /// <summary>Replaces the current replay and waits for the first usable sample or terminal failure.</summary>
    /// <returns>Null on readiness, otherwise the reason this attempt did not become ready.</returns>
    public async Task<string?> SwitchToAsync(SessionRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ready = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        long generation;
        await _switchLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return "replay is shutting down";
            }

            if (_loop is not null)
            {
                await StopAsync().ConfigureAwait(false);
            }

            _request = request;
            _loaded = null;
            _store.Reset();
            Outline = null;
            _failure = null;
            SessionLabel = request.Label;
            CircuitId = request.CircuitId;
            MeetingName = request.MeetingName ?? string.Empty;
            SessionKey = request.SessionKey;
            generation = Interlocked.Increment(ref _generation);
            Start(ready);
        }
        finally
        {
            _switchLock.Release();
        }

        var reason = await ready.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        return generation == Generation ? reason : "a newer replay replaced this request";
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

    private async Task RunAsync(TaskCompletionSource<string?>? ready, CancellationToken cancellationToken)
    {
        try
        {
            // No pick yet: resolve the current weekend's latest finished session. There is no hardcoded
            // fallback: if nothing resolves, the replay does not start and the screens say so, rather than
            // presenting a two-year-old session as if it were current.
            var request = _request
                          ?? await _resolver.ResolveAsync(cancellationToken).ConfigureAwait(false);

            if (request is null)
            {
                SessionLabel = "no session";
                Fail("no finished session available to replay");
                return;
            }

            _request = request;
            SessionLabel = request.Label;
            CircuitId = request.CircuitId;
            MeetingName = request.MeetingName ?? string.Empty;
            SessionKey = request.SessionKey;

            var loaded = await _loader
                .LoadAsync(
                    request.SessionKey,
                    request.Label,
                    request.From,
                    ReplayWindow,
                    DefaultOutlineDriver,
                    cancellationToken)
                .ConfigureAwait(false);

            switch (loaded)
            {
                case ReplaySession session:
                    SessionLabel = session.Label;

                    _logger.LogInformation(
                        "Loaded {Label}: {Points} outline points, {Samples} samples.",
                        session.Label,
                        session.Outline.Points.Length,
                        session.Samples.Length);

                    var source = new ReplayTelemetrySource(session, ReplaySpeedFactor, _timeProvider);

                    await foreach (var frame in source.StreamAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (_store.TryApply(frame) && _loaded is null)
                        {
                            Outline = session.Outline;
                            _loaded = session;
                            ready?.TrySetResult(null);
                        }
                    }

                    if (_loaded is null)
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
        catch (OperationCanceledException)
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
            ready?.TrySetResult(FailureReason ?? "replay was cancelled before it became ready");
        }
    }

    private void Fail(string reason) => _failure = new ReplayFailure(SessionLabel, reason);
}
