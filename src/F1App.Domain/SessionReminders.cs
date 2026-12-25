using System.Collections.Immutable;
using System.Globalization;

namespace F1App.Domain;

/// <summary>One published session considered for a local reminder.</summary>
/// <param name="Identity">Stable session identity used to deduplicate and reconcile reminders.</param>
/// <param name="MeetingName">Published meeting name, e.g. <c>Qatar Grand Prix</c>.</param>
/// <param name="Name">Session name as published, e.g. <c>FP3</c>.</param>
/// <param name="Type">Practice, qualifying, sprint or race.</param>
/// <param name="Start">Published absolute start, or <see langword="null"/> when the time is unknown.</param>
/// <param name="IsCancelled">True when the provider marked the session or meeting cancelled.</param>
public sealed record SessionReminderCandidate(
    string Identity,
    string MeetingName,
    string Name,
    string Type,
    DateTimeOffset? Start,
    bool IsCancelled = false);

/// <summary>A reminder that should fire 15 minutes before a published session starts.</summary>
/// <param name="Identity">Stable session identity.</param>
/// <param name="MeetingName">Published meeting name.</param>
/// <param name="Name">Published session name.</param>
/// <param name="Type">Published session type.</param>
/// <param name="Start">Published absolute start, retaining its source offset.</param>
/// <param name="RemindAt"><paramref name="Start"/> minus 15 minutes, in the same offset.</param>
public sealed record SessionReminder(
    string Identity,
    string MeetingName,
    string Name,
    string Type,
    DateTimeOffset Start,
    DateTimeOffset RemindAt);

/// <summary>Reminders to add and drop when a timetable replaces the previous plan.</summary>
/// <param name="ToSchedule">Reminders not already scheduled with the same session details and instants.</param>
/// <param name="ToCancel">Previously scheduled reminders no longer in the current plan.</param>
public sealed record SessionReminderChanges(
    ImmutableArray<SessionReminder> ToSchedule,
    ImmutableArray<SessionReminder> ToCancel);

/// <summary>Pure 15-minute session-reminder planner and reconciler.</summary>
/// <remarks>
/// All comparisons are absolute instants taken from the published <see cref="DateTimeOffset"/> values, so a
/// device timezone or DST change never moves a reminder relative to the session start. Display converts to
/// the device timezone only when the notification is composed. Nothing here fetches or invents a session time.
/// </remarks>
public static class SessionReminderCalculator
{
    /// <summary>How far before the published start a reminder fires.</summary>
    public static readonly TimeSpan LeadTime = TimeSpan.FromMinutes(15);

    /// <summary>Plans reminders from a loaded timetable, skipping sessions that are no longer remindable.</summary>
    public static ImmutableArray<SessionReminder> Plan(WeekendSchedule schedule, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(schedule);

        // WeekendSchedule carries no cancelled flag: OpenF1WeekendLoader removes cancelled meetings before
        // building rows, so every slot in a loaded schedule is published. The candidate overload keeps the
        // cancelled and unknown-time rules explicit for any source that publishes them.
        var candidates = new List<SessionReminderCandidate>(schedule.Sessions.Length);
        foreach (var session in schedule.Sessions)
        {
            candidates.Add(new SessionReminderCandidate(
                IdentityFor(schedule, session),
                schedule.MeetingName,
                session.Name,
                session.Type,
                session.Start));
        }

        return Plan(candidates, now);
    }

    /// <summary>Plans reminders for every known, published, still-remindable session, deduplicated by identity.</summary>
    public static ImmutableArray<SessionReminder> Plan(IEnumerable<SessionReminderCandidate> sessions, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(sessions);

        var ordered = new List<SessionReminder>();
        foreach (var session in sessions)
        {
            if (session is null || session.IsCancelled || session.Start is not { } start)
            {
                continue;
            }

            var remindAt = start - LeadTime;

            // The reminder must still be strictly in the future: a session at or inside the 15-minute
            // boundary has already reached (or passed) its reminder time and would otherwise fire at once.
            if (start <= now || remindAt <= now)
            {
                continue;
            }

            ordered.Add(new SessionReminder(
                session.Identity,
                session.MeetingName,
                session.Name,
                session.Type,
                start,
                remindAt));
        }

        ordered.Sort(static (left, right) =>
        {
            var byStart = left.Start.CompareTo(right.Start);
            if (byStart != 0)
            {
                return byStart;
            }

            var byIdentity = string.CompareOrdinal(left.Identity, right.Identity);
            return byIdentity != 0 ? byIdentity : string.CompareOrdinal(left.Name, right.Name);
        });

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = ImmutableArray.CreateBuilder<SessionReminder>(ordered.Count);
        foreach (var reminder in ordered)
        {
            if (seen.Add(reminder.Identity))
            {
                result.Add(reminder);
            }
        }

        return result.ToImmutable();
    }

    /// <summary>Returns the stable identity used for one session row of a loaded timetable.</summary>
    public static string IdentityFor(WeekendSchedule schedule, SessionSlot session)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(session);

        return session.SessionKey is { } key
            ? "session:" + key.ToString(CultureInfo.InvariantCulture)
            : string.Join(
                ':',
                "slot",
                schedule.MeetingName,
                session.Type,
                session.Name,
                session.Start.UtcDateTime.Ticks.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Diffs the previously scheduled reminders against the current plan.</summary>
    public static SessionReminderChanges Reconcile(
        IEnumerable<SessionReminder> previouslyScheduled,
        ImmutableArray<SessionReminder> current)
    {
        ArgumentNullException.ThrowIfNull(previouslyScheduled);

        var previous = previouslyScheduled
            .Distinct()
            .OrderBy(static reminder => reminder.Start)
            .ThenBy(static reminder => reminder.Identity, StringComparer.Ordinal)
            .ThenBy(static reminder => reminder.Name, StringComparer.Ordinal)
            .ToImmutableArray();

        var desired = current.IsDefault ? ImmutableArray<SessionReminder>.Empty : current;
        var desiredSet = new HashSet<SessionReminder>(desired);
        var previousSet = new HashSet<SessionReminder>(previous);

        var toCancel = previous.Where(reminder => !desiredSet.Contains(reminder)).ToImmutableArray();
        var toSchedule = desired
            .Where(reminder => !previousSet.Contains(reminder))
            .Distinct()
            .OrderBy(static reminder => reminder.Start)
            .ThenBy(static reminder => reminder.Identity, StringComparer.Ordinal)
            .ThenBy(static reminder => reminder.Name, StringComparer.Ordinal)
            .ToImmutableArray();

        return new SessionReminderChanges(toSchedule, toCancel);
    }
}
