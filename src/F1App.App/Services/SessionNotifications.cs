using F1App.Domain;

namespace F1App.Services;

/// <summary>Whether the platform can post a session reminder and whether the user has allowed it.</summary>
public enum SessionNotificationPermission
{
    /// <summary>Notifications may be posted.</summary>
    Granted,

    /// <summary>Notification permission was denied or revoked.</summary>
    Denied,

    /// <summary>Permission is granted but notifications are disabled for this app in system settings.</summary>
    NotificationsDisabled,

    /// <summary>This platform build has no notification scheduler.</summary>
    Unsupported,
}

/// <summary>The outcome of applying or cancelling a reminder plan, with plain status text.</summary>
/// <param name="Permission">The permission state observed while applying the plan.</param>
/// <param name="ScheduledCount">Reminders currently scheduled for the loaded timetable.</param>
/// <param name="ExactAlarmAllowed">False when the platform could only schedule inexact alarms.</param>
/// <param name="Message">Plain sentence shown on screen and announced to screen readers.</param>
public sealed record SessionNotificationStatus(
    SessionNotificationPermission Permission,
    int ScheduledCount,
    bool ExactAlarmAllowed,
    string Message);

/// <summary>Platform seam for local session reminders.</summary>
public interface ISessionNotificationScheduler
{
    /// <summary>True when this platform build can schedule local reminders.</summary>
    bool IsSupported { get; }

    /// <summary>Requests notification permission when needed, without throwing on denial.</summary>
    Task<SessionNotificationPermission> RequestPermissionAsync(CancellationToken cancellationToken);

    /// <summary>Reads the current permission and system-notification state without prompting.</summary>
    SessionNotificationPermission CheckPermission();

    /// <summary>Replaces persisted reminders with the plan for <paramref name="schedule"/>, removing stale ones.</summary>
    Task<SessionNotificationStatus> ApplyAsync(WeekendSchedule? schedule, CancellationToken cancellationToken);

    /// <summary>Cancels every scheduled reminder and clears the persisted plan.</summary>
    Task<SessionNotificationStatus> CancelAllAsync(CancellationToken cancellationToken);
}

/// <summary>One spelling for the status sentences shown in Settings and returned by adapters.</summary>
public static class SessionNotificationText
{
    /// <summary>Shown on platforms without a scheduler, including this unpackaged Windows build.</summary>
    public const string Unsupported =
        "Session reminders are not supported on this platform build. They are implemented for Android; " +
        "Windows desktop notifications are not available in this unpackaged build.";

    /// <summary>Shown while the opt-in is off.</summary>
    public const string Off = "Session reminders are off.";

    /// <summary>Shown when the app has no loaded timetable yet.</summary>
    public const string WaitingForTimetable =
        "No published timetable is loaded yet. Reminders will be scheduled when one loads.";

    /// <summary>Shown when the selected race resolved with no published timetable.</summary>
    public const string NoTimetable =
        "No published timetable is loaded, so no reminders are scheduled.";

    /// <summary>Shown when the permission request was denied.</summary>
    public const string PermissionDenied =
        "Notification permission is not granted. Allow notifications for this app in Android settings, " +
        "then turn session reminders on again.";

    /// <summary>Shown when permission is granted but the app's notifications are disabled in the OS.</summary>
    public const string NotificationsDisabled =
        "Notifications are turned off for this app in Android settings. Turn them on to receive session reminders.";

    /// <summary>Shown when a previously reported permission problem is no longer present.</summary>
    public const string PermissionGranted =
        "Notification permission is granted. Turn session reminders off and on to refresh scheduled reminders.";

    /// <summary>Shown when no future session in the timetable still has a valid reminder time.</summary>
    public const string NoUpcoming =
        "Enabled, but no upcoming session in the loaded timetable has a reminder time still in the future.";

    /// <summary>Shown after the opt-in cancels every scheduled reminder.</summary>
    public const string Cancelled = "Session reminders are off. Scheduled reminders were cancelled.";

    /// <summary>Shown when the platform scheduler refuses an update.</summary>
    public const string ApplyFailed = "Could not update session reminders on this device.";

    /// <summary>Shown when Android's alarm service cannot be resolved.</summary>
    public const string AlarmUnavailable =
        "Android's alarm service is unavailable, so reminders could not be scheduled.";

    /// <summary>Appended when Android only allowed inexact alarms.</summary>
    public const string ExactAlarmNote =
        " Android has not allowed exact alarms, so reminders may arrive a few minutes late; allow " +
        "'Alarms & reminders' for this app in Android settings to make them exact.";

    /// <summary>Plain status sentence for a successful plan application.</summary>
    public static string Scheduled(int count) =>
        count == 1
            ? "1 upcoming session is scheduled 15 minutes before its published start, shown in your device timezone."
            : string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{count} upcoming sessions are scheduled 15 minutes before their published start, shown in your device timezone.");

    /// <summary>Plain status sentence when notifications are scheduled but disabled in the OS.</summary>
    public static string DisabledWithScheduled(int count) =>
        count == 0
            ? NotificationsDisabled
            : NotificationsDisabled + " " + Scheduled(count);
}
