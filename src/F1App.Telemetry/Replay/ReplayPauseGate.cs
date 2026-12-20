namespace F1App.Telemetry.Replay;

/// <summary>Pauses replay pacing without pausing the caller's cancellation or the clock itself.</summary>
public sealed class ReplayPauseGate
{
    private readonly object _sync = new();
    private bool _paused;
    private TaskCompletionSource _pauseSignal = NewSignal();
    private TaskCompletionSource _resumeSignal = NewSignal();

    /// <summary>True while the replay is held at its current frame.</summary>
    public bool IsPaused
    {
        get
        {
            lock (_sync)
            {
                return _paused;
            }
        }
    }

    /// <summary>Freezes the source before it yields another sample.</summary>
    public void Pause()
    {
        lock (_sync)
        {
            if (_paused)
            {
                return;
            }

            _paused = true;
            _pauseSignal.TrySetResult();
            _resumeSignal = NewSignal();
        }
    }

    /// <summary>Continues the source from the paused remainder.</summary>
    public void Resume()
    {
        lock (_sync)
        {
            if (!_paused)
            {
                return;
            }

            _paused = false;
            _resumeSignal.TrySetResult();
            _pauseSignal = NewSignal();
        }
    }

    /// <summary>Clears a previous pause before a replacement replay starts.</summary>
    public void Reset() => Resume();

    /// <summary>Waits until playback is not paused, or throws when cancelled.</summary>
    public async Task WaitWhilePausedAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            Task resume;
            lock (_sync)
            {
                if (!_paused)
                {
                    return;
                }

                resume = _resumeSignal.Task;
            }

            await resume.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Waits for the remaining playing time; a pause freezes that remainder.</summary>
    public async Task DelayPlayingAsync(TimeSpan delay, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var remaining = delay;
        while (remaining > TimeSpan.Zero)
        {
            await WaitWhilePausedAsync(cancellationToken).ConfigureAwait(false);

            Task pause;
            lock (_sync)
            {
                if (_paused)
                {
                    continue;
                }

                pause = _pauseSignal.Task;
            }

            using var delayCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var pauseStart = timeProvider.GetUtcNow();
            var wait = Task.Delay(remaining, timeProvider, delayCancellation.Token);
            var completed = await Task.WhenAny(wait, pause).ConfigureAwait(false);

            if (completed == wait)
            {
                await wait.ConfigureAwait(false);
                return;
            }

            delayCancellation.Cancel();
            remaining -= timeProvider.GetUtcNow() - pauseStart;
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }
        }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
