namespace F1App.Services;

/// <summary>
/// Owns the session-reminder opt-in and keeps scheduled reminders in step with the loaded timetable.
/// </summary>
/// <remarks>
/// The timetable comes only from <see cref="RaceSelectionService"/>, which is the shared loaded selection used
/// by the Weekend hub: toggling on does not fetch anything itself. Every change to that selection is applied
/// through <see cref="ISessionNotificationScheduler"/>, so stale reminders are removed and a disabled opt-in
/// cancels everything.
/// </remarks>
public sealed class SessionNotificationCoordinator
{
    private readonly ISessionNotificationScheduler _scheduler;
    private readonly RaceSelectionService _selection;
    private readonly AppSettings _settings;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string _status;

    public SessionNotificationCoordinator(
        ISessionNotificationScheduler scheduler,
        RaceSelectionService selection,
        AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(settings);

        _scheduler = scheduler;
        _selection = selection;
        _settings = settings;
        _status = InitialStatus();
        _selection.Changed += OnSelectionChanged;
    }

    /// <summary>True when the platform adapter can schedule reminders.</summary>
    public bool IsSupported => _scheduler.IsSupported;

    /// <summary>Whether the reader opted in; false by default.</summary>
    public bool IsEnabled => _settings.SessionNotificationsEnabled;

    /// <summary>Plain status text for the Settings section and screen readers.</summary>
    public string Status => _status;

    /// <summary>Raised when enabled state or status may have changed.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Re-reads the current permission and OS notification state without prompting, scheduling or fetching.
    /// </summary>
    public void RefreshStatus()
    {
        if (!_scheduler.IsSupported)
        {
            Publish(SessionNotificationText.Unsupported);
            return;
        }

        if (!_settings.SessionNotificationsEnabled)
        {
            Publish(SessionNotificationText.Off);
            return;
        }

        switch (_scheduler.CheckPermission())
        {
            case SessionNotificationPermission.Granted:
                if (_status == SessionNotificationText.PermissionDenied
                    || _status.StartsWith(SessionNotificationText.NotificationsDisabled, StringComparison.Ordinal))
                {
                    Publish(SessionNotificationText.PermissionGranted);
                }

                break;

            case SessionNotificationPermission.NotificationsDisabled:
                Publish(SessionNotificationText.NotificationsDisabled);
                break;

            case SessionNotificationPermission.Denied:
                Publish(SessionNotificationText.PermissionDenied);
                break;

            default:
                Publish(SessionNotificationText.Unsupported);
                break;
        }
    }

    /// <summary>Applies an opt-in or opt-out, requesting notification permission first when enabling.</summary>
    public async Task SetEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        try
        {
            if (!_scheduler.IsSupported)
            {
                Publish(SessionNotificationText.Unsupported);
                return;
            }

            if (!enabled)
            {
                _settings.SessionNotificationsEnabled = false;
                await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    var result = await _scheduler.CancelAllAsync(cancellationToken).ConfigureAwait(false);
                    Publish(result.Message);
                }
                finally
                {
                    _gate.Release();
                }

                return;
            }

            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var permission = await _scheduler.RequestPermissionAsync(cancellationToken).ConfigureAwait(false);
                if (permission != SessionNotificationPermission.Granted)
                {
                    _settings.SessionNotificationsEnabled = false;
                    Publish(permission == SessionNotificationPermission.Denied
                        ? SessionNotificationText.PermissionDenied
                        : SessionNotificationText.Unsupported);
                    return;
                }

                _settings.SessionNotificationsEnabled = true;
                await ApplyCurrentAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (OperationCanceledException)
        {
            Publish(_settings.SessionNotificationsEnabled
                ? SessionNotificationText.WaitingForTimetable
                : SessionNotificationText.Off);
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "toggle session reminders");
            Publish(SessionNotificationText.ApplyFailed);
        }
    }

    private void OnSelectionChanged(object? sender, EventArgs args)
    {
        if (!_scheduler.IsSupported || !_settings.SessionNotificationsEnabled)
        {
            return;
        }

        _ = RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        try
        {
            await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            try
            {
                if (!_scheduler.IsSupported || !_settings.SessionNotificationsEnabled)
                {
                    return;
                }

                await ApplyCurrentAsync(CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "refresh session reminders");
            Publish(SessionNotificationText.ApplyFailed);
        }
    }

    private async Task ApplyCurrentAsync(CancellationToken cancellationToken)
    {
        var snapshot = _selection.Current;
        if (snapshot is null || (snapshot.Schedule is null && snapshot.IsResolvingSchedule))
        {
            Publish(SessionNotificationText.WaitingForTimetable);
            return;
        }

        var result = await _scheduler.ApplyAsync(snapshot.Schedule, cancellationToken).ConfigureAwait(false);
        if (!_settings.SessionNotificationsEnabled)
        {
            return;
        }

        Publish(result.Message);
    }

    private string InitialStatus()
    {
        if (!_scheduler.IsSupported)
        {
            return SessionNotificationText.Unsupported;
        }

        return _settings.SessionNotificationsEnabled
            ? SessionNotificationText.WaitingForTimetable
            : SessionNotificationText.Off;
    }

    private void Publish(string status)
    {
        _status = status;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
