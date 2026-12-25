using System.Collections.Immutable;
using System.Globalization;
using Android.App;
using Android.Content;
using Android.Content.PM;
using F1App.Domain;
using F1App.Services;

namespace F1App.Platforms.Android;

/// <summary>
/// Android scheduler for local 15-minute session reminders: <c>AlarmManager</c> plus a notification channel.
/// </summary>
/// <remarks>
/// The plan always comes from <see cref="SessionReminderCalculator"/> over the loaded timetable. The persisted
/// plan lets a reboot, clock change or timezone change restore the exact same absolute reminder instants;
/// stale reminders are cancelled through the pure reconciler before new ones are set. Nothing is fetched here.
/// </remarks>
public sealed class AndroidSessionNotificationScheduler : ISessionNotificationScheduler
{
    private readonly Context _context;
    private readonly TimeProvider _timeProvider;

    public AndroidSessionNotificationScheduler(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;
        _context = global::Android.App.Application.Context;
    }

    public bool IsSupported => true;

    public async Task<SessionNotificationPermission> RequestPermissionAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                return SessionNotificationPermission.Granted;
            }

            if (HasPostNotificationsPermission())
            {
                return SessionNotificationPermission.Granted;
            }

            var status = await MainThread.InvokeOnMainThreadAsync(async () =>
                await Permissions.RequestAsync<Permissions.PostNotifications>()).ConfigureAwait(false);

            return status == PermissionStatus.Granted && HasPostNotificationsPermission()
                ? SessionNotificationPermission.Granted
                : SessionNotificationPermission.Denied;
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "request notification permission");
            return SessionNotificationPermission.Denied;
        }
    }

    public SessionNotificationPermission CheckPermission()
    {
        try
        {
            if (!HasPostNotificationsPermission())
            {
                return SessionNotificationPermission.Denied;
            }

            var manager = _context.GetSystemService(Context.NotificationService) as NotificationManager;
            return manager is not null && !manager.AreNotificationsEnabled()
                ? SessionNotificationPermission.NotificationsDisabled
                : SessionNotificationPermission.Granted;
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "check notification permission");
            return SessionNotificationPermission.Denied;
        }
    }

    public Task<SessionNotificationStatus> ApplyAsync(WeekendSchedule? schedule, CancellationToken cancellationToken)
    {
        try
        {
            var permission = CheckPermission();
            if (permission == SessionNotificationPermission.Denied)
            {
                CancelPersisted(_context);
                return Task.FromResult(new SessionNotificationStatus(
                    permission,
                    0,
                    ExactAlarmAllowed(_context),
                    SessionNotificationText.PermissionDenied));
            }

            var desired = schedule is null
                ? ImmutableArray<SessionReminder>.Empty
                : SessionReminderCalculator.Plan(schedule, _timeProvider.GetUtcNow());
            var previous = SessionReminderStorage.Read(_context);
            var changes = SessionReminderCalculator.Reconcile(previous, desired);
            var alarmManager = _context.GetSystemService(Context.AlarmService) as AlarmManager;
            if (alarmManager is null)
            {
                return Task.FromResult(new SessionNotificationStatus(
                    permission,
                    0,
                    ExactAlarmAllowed: false,
                    SessionNotificationText.AlarmUnavailable));
            }

            foreach (var reminder in changes.ToCancel)
            {
                CancelAlarm(_context, alarmManager, reminder.Identity);
            }

            var exact = ExactAlarmAllowed(alarmManager);
            // shortcut: unchanged reminders are not re-armed when exact-alarm access is granted while the app stays
            // open; toggling reminders off/on or a timetable change upgrades them.
            foreach (var reminder in changes.ToSchedule)
            {
                exact &= ScheduleAlarm(_context, alarmManager, reminder);
            }

            SessionReminderStorage.Write(_context, desired);

            var message = BuildStatusMessage(permission, schedule, desired.Length, exact);
            return Task.FromResult(new SessionNotificationStatus(permission, desired.Length, exact, message));
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "apply session reminders");
            return Task.FromResult(new SessionNotificationStatus(
                SessionNotificationPermission.Denied,
                0,
                ExactAlarmAllowed: false,
                SessionNotificationText.ApplyFailed));
        }
    }

    public Task<SessionNotificationStatus> CancelAllAsync(CancellationToken cancellationToken)
    {
        try
        {
            CancelPersisted(_context);
            return Task.FromResult(new SessionNotificationStatus(
                CheckPermission(),
                0,
                ExactAlarmAllowed(_context),
                SessionNotificationText.Cancelled));
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "cancel session reminders");
            return Task.FromResult(new SessionNotificationStatus(
                SessionNotificationPermission.Denied,
                0,
                ExactAlarmAllowed: false,
                SessionNotificationText.ApplyFailed));
        }
    }

    /// <summary>
    /// Re-arms persisted reminders after boot or a clock/timezone change, dropping ones whose reminder time
    /// has already passed. Must only use Android APIs that work without the MAUI app being alive.
    /// </summary>
    internal static void RestoreAlarms(Context context)
    {
        var persisted = SessionReminderStorage.Read(context);
        if (persisted.IsDefaultOrEmpty)
        {
            return;
        }

        var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
        if (alarmManager is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var keep = persisted.Where(reminder => reminder.RemindAt > now).ToImmutableArray();

        foreach (var reminder in persisted.Where(reminder => reminder.RemindAt <= now))
        {
            CancelAlarm(context, alarmManager, reminder.Identity);
        }

        foreach (var reminder in keep)
        {
            ScheduleAlarm(context, alarmManager, reminder);
        }

        SessionReminderStorage.Write(context, keep);
    }

    private static string BuildStatusMessage(
        SessionNotificationPermission permission,
        WeekendSchedule? schedule,
        int scheduledCount,
        bool exact)
    {
        if (schedule is null)
        {
            return permission == SessionNotificationPermission.NotificationsDisabled
                ? SessionNotificationText.NotificationsDisabled
                : SessionNotificationText.NoTimetable;
        }

        if (permission == SessionNotificationPermission.NotificationsDisabled)
        {
            return SessionNotificationText.DisabledWithScheduled(scheduledCount)
                + (exact ? string.Empty : SessionNotificationText.ExactAlarmNote);
        }

        if (scheduledCount == 0)
        {
            return SessionNotificationText.NoUpcoming;
        }

        return SessionNotificationText.Scheduled(scheduledCount)
            + (exact ? string.Empty : SessionNotificationText.ExactAlarmNote);
    }

    private bool HasPostNotificationsPermission() =>
        !OperatingSystem.IsAndroidVersionAtLeast(33)
        || _context.CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications) == Permission.Granted;

    private static bool ExactAlarmAllowed(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            return true;
        }

        var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
        return alarmManager is not null && alarmManager.CanScheduleExactAlarms();
    }

    private static bool ExactAlarmAllowed(AlarmManager alarmManager) =>
        !OperatingSystem.IsAndroidVersionAtLeast(31) || alarmManager.CanScheduleExactAlarms();

    private static bool ScheduleAlarm(Context context, AlarmManager alarmManager, SessionReminder reminder)
    {
        var operation = SessionReminderIntents.AlarmPendingIntent(context, reminder);
        if (operation is null)
        {
            return false;
        }

        var triggerAtMillis = reminder.RemindAt.ToUnixTimeMilliseconds();

        try
        {
            if (!ExactAlarmAllowed(alarmManager))
            {
                alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, operation);
                return false;
            }

            alarmManager.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, operation);
            return true;
        }
        catch (Java.Lang.SecurityException)
        {
            // Android 12+ can refuse exact alarms after the user revokes the special access.
            alarmManager.SetAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAtMillis, operation);
            return false;
        }
    }

    private static void CancelAlarm(Context context, AlarmManager alarmManager, string identity)
    {
        var operation = SessionReminderIntents.CancelPendingIntent(context, identity);
        if (operation is not null)
        {
            alarmManager.Cancel(operation);
        }
    }

    private static void CancelPersisted(Context context)
    {
        var previous = SessionReminderStorage.Read(context);
        var alarmManager = context.GetSystemService(Context.AlarmService) as AlarmManager;
        if (alarmManager is not null)
        {
            foreach (var reminder in previous)
            {
                CancelAlarm(context, alarmManager, reminder.Identity);
            }
        }

        SessionReminderStorage.Clear(context);
    }
}

/// <summary>Fires the notification for one scheduled alarm or restores alarms after boot/time changes.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
[IntentFilter(new[]
{
    Intent.ActionBootCompleted,
    Intent.ActionTimeChanged,
    Intent.ActionTimezoneChanged,
})]
public sealed class SessionReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
        {
            return;
        }

        try
        {
            if (string.Equals(intent.Action, SessionReminderIntents.Action, StringComparison.Ordinal))
            {
                SessionReminderNotifications.Show(context, intent);
                return;
            }

            if (string.Equals(intent.Action, Intent.ActionBootCompleted, StringComparison.Ordinal)
                || string.Equals(intent.Action, Intent.ActionTimeChanged, StringComparison.Ordinal)
                || string.Equals(intent.Action, Intent.ActionTimezoneChanged, StringComparison.Ordinal))
            {
                AndroidSessionNotificationScheduler.RestoreAlarms(context);
            }
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "session reminder receiver");
        }
    }
}

/// <summary>Builds the notification channel and posts the accessible reminder text.</summary>
internal static class SessionReminderNotifications
{
    internal const string ChannelId = "session-reminders";

    internal static void Show(Context context, Intent intent)
    {
        var name = intent.GetStringExtra(SessionReminderIntents.ExtraName);
        var startText = intent.GetStringExtra(SessionReminderIntents.ExtraStart);
        if (string.IsNullOrWhiteSpace(name)
            || !DateTimeOffset.TryParseExact(
                startText,
                "O",
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var start))
        {
            return;
        }

        var identity = intent.GetStringExtra(SessionReminderIntents.ExtraIdentity) ?? name;
        var meeting = intent.GetStringExtra(SessionReminderIntents.ExtraMeeting);
        var localStart = start.ToLocalTime().ToString("ddd dd MMM · HH:mm", CultureInfo.InvariantCulture);
        var title = $"Session reminder: {name}";
        var body = string.IsNullOrWhiteSpace(meeting)
            ? $"{name} starts at {localStart} in your timezone."
            : $"{meeting} · {name} starts at {localStart} in your timezone.";

        var manager = context.GetSystemService(Context.NotificationService) as NotificationManager;
        if (manager is null)
        {
            return;
        }

        EnsureChannel(manager);

        var launch = new Intent(context, typeof(F1App.MainActivity));
        launch.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        var contentIntent = PendingIntent.GetActivity(
            context,
            SessionReminderIntents.NotificationId(identity),
            launch,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(context, ChannelId)
            : new Notification.Builder(context);

        builder
            .SetContentTitle(title)
            .SetContentText(body)
            .SetStyle(new Notification.BigTextStyle().BigText(body))
            .SetSmallIcon(F1App.Resource.Drawable.ic_weekend)
            .SetAutoCancel(true)
            .SetCategory(Notification.CategoryEvent);
        if (contentIntent is not null)
        {
            builder.SetContentIntent(contentIntent);
        }

        manager.Notify(SessionReminderIntents.NotificationId(identity), builder.Build());
    }

    private static void EnsureChannel(NotificationManager manager)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return;
        }

        var channel = new NotificationChannel(
            ChannelId,
            "Session reminders",
            NotificationImportance.High)
        {
            Description = "Alerts 15 minutes before a published Formula 1 session start.",
        };

        manager.CreateNotificationChannel(channel);
    }
}

/// <summary>Stable alarm/notification identities and the persisted plan codec.</summary>
internal static class SessionReminderIntents
{
    internal const string Action = "org.f1telemetry.companion.action.SESSION_REMINDER";
    internal const string ExtraIdentity = "session_identity";
    internal const string ExtraName = "session_name";
    internal const string ExtraMeeting = "meeting_name";
    internal const string ExtraStart = "session_start";

    internal static int RequestCode(string identity)
    {
        // shortcut: FNV-1a 32-bit request codes can collide, switch to a persisted identity-to-code table if a
        // timetable ever holds enough sessions for collisions to matter (a weekend has five).
        uint hash = 2166136261;
        foreach (var character in identity)
        {
            hash ^= character;
            hash *= 16777619;
        }

        return unchecked((int)hash);
    }

    internal static int NotificationId(string identity) => RequestCode(identity) & 0x7FFFFFFF;

    internal static PendingIntent? AlarmPendingIntent(Context context, SessionReminder reminder)
    {
        var intent = AlarmIntent(context);
        intent.PutExtra(ExtraIdentity, reminder.Identity);
        intent.PutExtra(ExtraName, reminder.Name);
        intent.PutExtra(ExtraMeeting, reminder.MeetingName);
        intent.PutExtra(ExtraStart, reminder.Start.ToString("O", CultureInfo.InvariantCulture));
        return PendingIntent.GetBroadcast(
            context,
            RequestCode(reminder.Identity),
            intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
    }

    internal static PendingIntent? CancelPendingIntent(Context context, string identity) =>
        PendingIntent.GetBroadcast(
            context,
            RequestCode(identity),
            AlarmIntent(context),
            PendingIntentFlags.Immutable | PendingIntentFlags.NoCreate);

    private static Intent AlarmIntent(Context context) =>
        new Intent(context, typeof(SessionReminderReceiver)).SetAction(Action);
}

/// <summary>
/// Persists the scheduled plan in app-private shared preferences, so a reboot or clock change can restore
/// the same absolute reminders and the scheduler can cancel stale ones. The plan is display names and
/// published times only - never fetched or invented data.
/// </summary>
internal static class SessionReminderStorage
{
    private const string PreferencesName = "f1app_session_reminders";
    private const string Key = "scheduled_v1";

    internal static ImmutableArray<SessionReminder> Read(Context context)
    {
        try
        {
            var preferences = context.GetSharedPreferences(PreferencesName, FileCreationMode.Private);
            var text = preferences?.GetString(Key, null);
            if (string.IsNullOrEmpty(text))
            {
                return [];
            }

            var builder = ImmutableArray.CreateBuilder<SessionReminder>();
            foreach (var line in text!.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split('|');
                if (parts.Length != 6)
                {
                    continue;
                }

                var startText = parts[4];
                var remindText = parts[5];
                if (!DateTimeOffset.TryParseExact(
                        startText,
                        "O",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var start)
                    || !DateTimeOffset.TryParseExact(
                        remindText,
                        "O",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out var remindAt))
                {
                    continue;
                }

                builder.Add(new SessionReminder(
                    Uri.UnescapeDataString(parts[0]),
                    Uri.UnescapeDataString(parts[1]),
                    Uri.UnescapeDataString(parts[2]),
                    Uri.UnescapeDataString(parts[3]),
                    start,
                    remindAt));
            }

            return builder.ToImmutable();
        }
        catch (Exception exception)
        {
            Diagnostics.Write("NOTIFY", exception, "read session reminder plan");
            return [];
        }
    }

    internal static void Write(Context context, ImmutableArray<SessionReminder> reminders)
    {
        var preferences = context.GetSharedPreferences(PreferencesName, FileCreationMode.Private);
        var editor = preferences?.Edit();
        if (editor is null)
        {
            return;
        }

        if (reminders.IsDefaultOrEmpty)
        {
            editor.Remove(Key);
        }
        else
        {
            var lines = reminders.Select(static reminder => string.Join(
                "|",
                Uri.EscapeDataString(reminder.Identity),
                Uri.EscapeDataString(reminder.MeetingName),
                Uri.EscapeDataString(reminder.Name),
                Uri.EscapeDataString(reminder.Type),
                reminder.Start.ToString("O", CultureInfo.InvariantCulture),
                reminder.RemindAt.ToString("O", CultureInfo.InvariantCulture)));
            editor.PutString(Key, string.Join("\n", lines));
        }

        editor.Apply();
    }

    internal static void Clear(Context context)
    {
        var preferences = context.GetSharedPreferences(PreferencesName, FileCreationMode.Private);
        var editor = preferences?.Edit();
        editor?.Remove(Key);
        editor?.Apply();
    }
}
