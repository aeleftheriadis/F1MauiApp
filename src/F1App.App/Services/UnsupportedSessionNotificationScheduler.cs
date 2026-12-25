using F1App.Domain;

namespace F1App.Services;

/// <summary>
/// The scheduler for platform builds without local notification support, including unpackaged Windows.
/// </summary>
/// <remarks>
/// Returning a plain unsupported status keeps every caller branch-free: Settings shows the switch disabled
/// with the reason, and no attempt is made to invent a Windows notification path.
/// </remarks>
public sealed class UnsupportedSessionNotificationScheduler : ISessionNotificationScheduler
{
    public bool IsSupported => false;

    public Task<SessionNotificationPermission> RequestPermissionAsync(CancellationToken cancellationToken) =>
        Task.FromResult(SessionNotificationPermission.Unsupported);

    public SessionNotificationPermission CheckPermission() => SessionNotificationPermission.Unsupported;

    public Task<SessionNotificationStatus> ApplyAsync(WeekendSchedule? schedule, CancellationToken cancellationToken) =>
        Task.FromResult(Unsupported());

    public Task<SessionNotificationStatus> CancelAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Unsupported());

    private static SessionNotificationStatus Unsupported() =>
        new(SessionNotificationPermission.Unsupported, 0, ExactAlarmAllowed: false, SessionNotificationText.Unsupported);
}
