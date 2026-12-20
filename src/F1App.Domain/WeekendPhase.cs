using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One session on a weekend timetable, with the provider it came from.</summary>
/// <param name="Name">Session name as the provider publishes it, e.g. <c>FP3</c>.</param>
/// <param name="Type">Practice, qualifying, sprint or race.</param>
/// <param name="Start">Scheduled start, UTC.</param>
/// <param name="End">Scheduled end, UTC.</param>
/// <param name="SessionKey">
/// OpenF1's key for the session, or <see langword="null"/> when the timetable came from a source that publishes
/// times but no telemetry - a Blacktop session is a uuid, not an OpenF1 key. Null means "no telemetry for this
/// session", and every consumer has to say so rather than ask for a key that does not exist.
/// </param>
/// <param name="Source">Who published this row: <c>OpenF1</c>, <c>Blacktop</c>, or <c>cached</c>.</param>
public sealed record SessionSlot(
    int? SessionKey,
    string Name,
    string Type,
    DateTimeOffset Start,
    DateTimeOffset End,
    string Source);

/// <summary>True when a session can be replayed or streamed, which needs an OpenF1 key.</summary>
public static class SessionSlotExtensions
{
    /// <summary>Whether telemetry exists for this session at all.</summary>
    public static bool HasTelemetry(this SessionSlot slot) => slot.SessionKey is not null;
}

/// <summary>A meeting and every session it contains, in running order.</summary>
/// <remarks><c>CircuitImage</c> is the provider's track-layout icon URL, or null when the source published none.</remarks>
public sealed record WeekendSchedule(
    int MeetingKey,
    string MeetingName,
    Circuit Circuit,
    ImmutableArray<SessionSlot> Sessions,
    string? CircuitImage = null);

/// <summary>
/// Where a race weekend is right now.
/// </summary>
/// <remarks>
/// Another closed hierarchy: the home screen switches on it, so a new state cannot fall through to a
/// blank page. Every value here is derived from the published timetable - nothing is inferred from
/// "it is usually a Sunday".
/// </remarks>
public closed record class WeekendPhase;

/// <summary>More than a day before the first session.</summary>
public sealed record class PreWeekend(WeekendSchedule Schedule, TimeSpan UntilFirstSession) : WeekendPhase;

/// <summary>Race weekend, between or before sessions.</summary>
public sealed record class SessionDay(WeekendSchedule Schedule, SessionSlot Next, TimeSpan UntilNext) : WeekendPhase;

/// <summary>A session is running.</summary>
public sealed record class InSession(WeekendSchedule Schedule, SessionSlot Session) : WeekendPhase;

/// <summary>The session has ended and its data is not published yet.</summary>
public sealed record class ResultsPending(WeekendSchedule Schedule, SessionSlot Session, DateTimeOffset ExpectedBy) : WeekendPhase;

/// <summary>Everything finished.</summary>
public sealed record class PostWeekend(WeekendSchedule Schedule) : WeekendPhase;
