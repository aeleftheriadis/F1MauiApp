using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Weekend;

/// <summary>A weekend timetable with the provider that supplied it, and what that provider cannot do.</summary>
/// <param name="Schedule">The meeting and its sessions.</param>
/// <param name="Source">Who published this timetable: <c>OpenF1</c> or <c>Blacktop</c>.</param>
/// <param name="TelemetryAvailable">False when the source publishes times but no telemetry for them.</param>
public sealed record WeekendTimetable(WeekendSchedule Schedule, string Source, bool TelemetryAvailable);

/// <summary>
/// Builds one weekend timetable out of whichever provider can answer, and says which one did.
/// </summary>
/// <remarks>
/// <para>
/// The three sources are not interchangeable and the order is not arbitrary. OpenF1 is tried first because it is the
/// only one that publishes a session key, and a key is what the Timing tower, the Track map and the Pit wall need.
/// Since 2026-11-28 OpenF1 answers <c>401</c> to anonymous callers for the whole duration of a session, so during the
/// hours this app exists for, the timetable comes from Blacktop instead: it publishes names, types, start and end
/// times for every session on the calendar, and nothing else that can be replayed.
/// </para>
/// <para>
/// Jolpica is not a timetable source and is not tried as one: it publishes race dates without sessions, so a
/// "timetable" from it would be an invention. It stays the authority for classification, qualifying and standings -
/// the screens that show those reach it directly.
/// </para>
/// <para>
/// Every returned timetable carries its source. A screen that shows <c>Blacktop</c> timings must not offer replay,
/// because there is no telemetry behind them and a button that does nothing is worse than a sentence saying why.
/// </para>
/// </remarks>
public sealed class TimetableComposer
{
    private readonly OpenF1WeekendLoader _openF1;
    private readonly Providers.BlacktopClient _blacktop;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates the composer.</summary>
    public TimetableComposer(
        OpenF1WeekendLoader openF1,
        Providers.BlacktopClient blacktop,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(openF1);
        ArgumentNullException.ThrowIfNull(blacktop);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _openF1 = openF1;
        _blacktop = blacktop;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Returns the running or next meeting of <paramref name="year"/>, from OpenF1 when it answers and from Blacktop
    /// when it does not.
    /// </summary>
    public Task<FetchResult<WeekendTimetable>> LoadAsync(int year, CancellationToken cancellationToken) =>
        LoadAsync(year, refresh: false, cancellationToken);

    /// <summary>Loads the timetable, optionally skipping cached OpenF1 season data for an explicit retry.</summary>
    public async Task<FetchResult<WeekendTimetable>> LoadAsync(int year, bool refresh, CancellationToken cancellationToken)
    {
        var openF1 = await _openF1.LoadAsync(year, refresh, cancellationToken).ConfigureAwait(false);

        if (openF1 is WeekendSchedule schedule)
        {
            return new WeekendTimetable(schedule, "OpenF1", TelemetryAvailable: true);
        }

        if (!_blacktop.HasKey)
        {
            // No fallback configured: report the first provider's own reason rather than inventing a generic one.
            return Providers.FetchResultForwarding.ForwardNonValue<WeekendSchedule, WeekendTimetable>(openF1);
        }

        var events = await _blacktop.GetFormulaOneEventsAsync(year, cancellationToken).ConfigureAwait(false);

        if (events is not ImmutableArray<Providers.BlacktopEvent> rounds)
        {
            return Providers.FetchResultForwarding.ForwardNonValue<ImmutableArray<Providers.BlacktopEvent>, WeekendTimetable>(events);
        }

        if (rounds.IsEmpty)
        {
            return new NothingPublished($"no timetable for {year}");
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var chosen = PickMeeting(rounds, today);

        if (chosen is null)
        {
            return new NothingPublished($"no published round of {year} has a session schedule");
        }

        return BuildBlacktopTimetable(chosen);
    }

    /// <summary>
    /// Loads the timetable for one selected race, using the same OpenF1 → Blacktop precedence as the current
    /// weekend. A season load is used here because a race the user picked can be any round, not only the running
    /// or next meeting.
    /// </summary>
    public async Task<FetchResult<WeekendTimetable>> LoadForRaceAsync(
        int year,
        DateOnly raceDate,
        int? meetingKey,
        CancellationToken cancellationToken)
    {
        if (year < 2023)
        {
            return new NothingPublished("no timetable is published for that season");
        }

        var openF1 = await _openF1.LoadSeasonAsync(year, cancellationToken).ConfigureAwait(false);

        if (openF1 is ImmutableArray<WeekendSchedule> schedules)
        {
            var matches = schedules.Where(schedule => Matches(schedule, raceDate, meetingKey)).ToArray();
            if (matches.Length == 1)
            {
                return new WeekendTimetable(matches[0], "OpenF1", TelemetryAvailable: true);
            }
        }

        if (!_blacktop.HasKey)
        {
            return openF1 is ImmutableArray<WeekendSchedule>
                ? new NothingPublished("no timetable is published for that race")
                : Providers.FetchResultForwarding.ForwardNonValue<ImmutableArray<WeekendSchedule>, WeekendTimetable>(openF1);
        }

        var events = await _blacktop.GetFormulaOneEventsAsync(year, cancellationToken).ConfigureAwait(false);
        if (events is not ImmutableArray<Providers.BlacktopEvent> rounds)
        {
            return Providers.FetchResultForwarding.ForwardNonValue<ImmutableArray<Providers.BlacktopEvent>, WeekendTimetable>(events);
        }

        var chosen = PickRace(rounds, raceDate);
        return chosen is null
            ? new NothingPublished("no timetable is published for that race")
            : BuildBlacktopTimetable(chosen);
    }

    private static FetchResult<WeekendTimetable> BuildBlacktopTimetable(Providers.BlacktopEvent meeting)
    {
        // A slot needs the window the provider published, and SessionSlot.End is not nullable: a session Blacktop
        // left without an endTime would otherwise be built as Start == End, and WeekendPhaseCalculator reads that as
        // finished the moment it starts. So the rule is: no window, no timetable. The names go into the reason rather
        // than into a zero-length row, because a screen that draws an invented window cannot tell it from a real one.
        var untimed = meeting.Sessions
            .Where(static session => !HasWindow(session))
            .Select(static session => session.Name)
            .ToArray();

        if (untimed.Length > 0)
        {
            return new HttpFailure(
                502,
                $"Blacktop published no session window for {string.Join(", ", untimed)} of {meeting.Name}");
        }

        var sessions = meeting.Sessions
            .Select(static session => new SessionSlot(
                SessionKey: null,
                session.Name,
                session.Type,
                session.StartsAt!.Value,
                session.EndsAt!.Value,
                Source: "Blacktop"))
            .ToImmutableArray();

        return new WeekendTimetable(
            new WeekendSchedule(
                MeetingKey: 0,
                meeting.Name,
                new Circuit(Slug(meeting.CircuitName), meeting.City, meeting.CircuitName, meeting.Country),
                sessions),
            "Blacktop",
            TelemetryAvailable: false);
    }

    /// <summary>
    /// Picks the round matching a selected race date. The race session's own date wins; the event's published
    /// range is only a fallback when a provider omitted session-level dates.
    /// </summary>
    public static Providers.BlacktopEvent? PickRace(
        ImmutableArray<Providers.BlacktopEvent> rounds,
        DateOnly raceDate)
    {
        var schedulable = rounds.Where(static round => round.Sessions.Length > 0).ToImmutableArray();
        if (schedulable.IsEmpty)
        {
            return null;
        }

        var exact = schedulable.FirstOrDefault(round => round.Sessions.Any(session =>
            session.Type.Contains("Race", StringComparison.OrdinalIgnoreCase)
            && session.StartsAt is { } start
            && DateOnly.FromDateTime(start.UtcDateTime) == raceDate));

        return exact ?? schedulable.FirstOrDefault(round => round.StartsOn <= raceDate && raceDate <= round.EndsOn);
    }

    private static bool Matches(WeekendSchedule schedule, DateOnly raceDate, int? meetingKey)
    {
        if (meetingKey is { } key && key != schedule.MeetingKey)
        {
            return false;
        }

        var raceSlot = schedule.Sessions.LastOrDefault(static slot =>
            slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase));

        return raceSlot is not null && DateOnly.FromDateTime(raceSlot.Start.UtcDateTime) == raceDate;
    }

    /// <summary>
    /// The meeting that is running now, else the next one, else the most recent one that has a schedule.
    /// </summary>
    /// <remarks>
    /// Pure so the choice can be tested without a network: a calendar is a list of date ranges, and "now" is a date.
    /// Rounds without sessions are skipped - on Blacktop the future rounds carry an empty schedule until it is
    /// published, and a timetable with no sessions is not a timetable.
    /// </remarks>
    public static Providers.BlacktopEvent? PickMeeting(
        ImmutableArray<Providers.BlacktopEvent> rounds,
        DateOnly today)
    {
        var schedulable = rounds.Where(static round => round.Sessions.Length > 0).ToImmutableArray();

        if (schedulable.Length == 0)
        {
            return null;
        }

        foreach (var round in schedulable)
        {
            if (today >= round.StartsOn && today <= round.EndsOn)
            {
                return round;
            }
        }

        foreach (var round in schedulable)
        {
            if (round.StartsOn > today)
            {
                return round;
            }
        }

        return schedulable[^1];
    }

    /// <summary>True when the session carries a start and an end that is after it, so a slot can be built from it.</summary>
    private static bool HasWindow(Providers.BlacktopSession session) =>
        session.StartsAt is { } start && session.EndsAt is { } end && end > start;

    /// <summary>Slug for a circuit name, in the same shape OpenF1's ids take.</summary>
    private static string Slug(string name)
    {
        var buffer = new char[name.Length];
        var length = 0;

        foreach (var character in name)
        {
            if (char.IsLetterOrDigit(character))
            {
                buffer[length++] = char.ToLowerInvariant(character);
            }
        }

        return length == 0 ? "unknown" : new string(buffer[..length]);
    }
}
