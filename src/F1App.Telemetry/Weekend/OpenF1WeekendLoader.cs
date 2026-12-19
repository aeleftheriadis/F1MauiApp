using System.Collections.Immutable;
using System.Globalization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Weekend;

/// <summary>
/// Picks the current-or-next meeting from the season timetable and turns it into a
/// <see cref="WeekendSchedule"/>.
/// </summary>
/// <remarks>
/// The meeting is chosen by comparing published session times with the clock, so a delayed schedule
/// shows the real next session instead of assuming a Sunday afternoon race. If the season has not
/// started, the meeting containing <c>now</c> wins; if the season is over, the last one does.
/// </remarks>
public sealed class OpenF1WeekendLoader
{
    private readonly OpenF1Client _client;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates a loader.</summary>
    /// <param name="client">Anonymous OpenF1 client.</param>
    /// <param name="timeProvider">Clock used to choose the meeting.</param>
    public OpenF1WeekendLoader(OpenF1Client client, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _client = client;
        _timeProvider = timeProvider;
    }

    /// <summary>Loads the timetable of the meeting that is running now, or the next one.</summary>
    public Task<FetchResult<WeekendSchedule>> LoadAsync(int year, CancellationToken cancellationToken) =>
        LoadAsync(year, refresh: false, cancellationToken);

    /// <summary>Loads every published meeting of a season, in running order.</summary>
    public Task<FetchResult<ImmutableArray<WeekendSchedule>>> LoadSeasonAsync(
        int year,
        CancellationToken cancellationToken) =>
        LoadSeasonAsync(year, refresh: false, cancellationToken);

    internal async Task<FetchResult<WeekendSchedule>> LoadAsync(int year, bool refresh, CancellationToken cancellationToken)
    {
        var meetings = await LoadSeasonAsync(year, refresh, cancellationToken).ConfigureAwait(false);

        if (meetings is not ImmutableArray<WeekendSchedule> published || published.IsEmpty)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<WeekendSchedule>, WeekendSchedule>(meetings);
        }

        var now = _timeProvider.GetUtcNow();
        return published.FirstOrDefault(meeting => meeting.Sessions[0].Start <= now && meeting.Sessions[^1].End >= now)
               ?? published.FirstOrDefault(meeting => meeting.Sessions[0].Start > now)
               ?? published[^1];
    }

    internal async Task<FetchResult<ImmutableArray<WeekendSchedule>>> LoadSeasonAsync(
        int year,
        bool refresh,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 2023);

        var rows = await _client.GetSeasonSessionsAsync(year, refresh, cancellationToken).ConfigureAwait(false);

        if (rows is not ImmutableArray<OpenF1Session> sessions)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<OpenF1Session>, ImmutableArray<WeekendSchedule>>(rows);
        }

        if (sessions.IsEmpty)
        {
            return new NothingPublished("no sessions published for that season");
        }

        // OpenF1 keeps a cancelled round in the calendar with all five of its sessions still published and an
        // is_cancelled flag beside it (measured 2026-11-28: Bahrain and Saudi Arabia 2026 are both cancelled and
        // both still list a Race). Without this filter the hub offers a race that will not happen. A failed
        // meetings request leaves the set empty, which is the old behaviour rather than a blank hub.
        var published = await _client.GetMeetingsAsync(year, refresh, cancellationToken).ConfigureAwait(false);
        var cancelled = published is ImmutableArray<OpenF1Meeting> announced
            ? announced.Where(static meeting => meeting.IsCancelled == true)
                .Select(static meeting => meeting.MeetingKey)
                .ToHashSet()
            : [];

        var meetings = sessions
            .Where(static session => session.DateStart is not null && session.DateEnd is not null)
            .Where(session => !cancelled.Contains(session.MeetingKey))
            .GroupBy(static session => session.MeetingKey)
            .Select(static group => group.OrderBy(static session => session.DateStart).ToArray())
            .OrderBy(static group => group[0].DateStart)
            .ToArray();

        if (meetings.Length == 0)
        {
            return new NothingPublished("no meeting in that season has a published timetable");
        }

        var result = ImmutableArray.CreateBuilder<WeekendSchedule>(meetings.Length);

        foreach (var meeting in meetings)
        {
            var head = meeting[0];
            var shortName = head.CircuitShortName ?? head.Location ?? "Unknown circuit";
            var circuit = Circuit.FromProvider(shortName, head.Location, head.CountryName);

            // The sessions payload carries a meeting key but not its name, so the meetings list is joined in.
            // It is one request per season and already cached, and "Qatar Grand Prix" is what the screens and the
            // F1 media catalogue key on - "Lusail 2026" is a circuit and a year, not a race.
            var name = head.MeetingKey.ToString(CultureInfo.InvariantCulture);
            string? circuitImage = null;
            if (published is ImmutableArray<OpenF1Meeting> known)
            {
                var match = known.FirstOrDefault(entry => entry.MeetingKey == head.MeetingKey);
                if (!string.IsNullOrWhiteSpace(match?.MeetingName))
                {
                    name = match.MeetingName;
                }

                circuitImage = match?.CircuitImage;
            }

            var slots = meeting
                .Select(static session => new SessionSlot(
                    session.SessionKey,
                    session.SessionName ?? session.SessionType ?? "Session",
                    session.SessionType ?? session.SessionName ?? "Session",
                    session.DateStart!.Value,
                    session.DateEnd!.Value,
                    Source: "OpenF1"))
                .ToImmutableArray();

            result.Add(new WeekendSchedule(
                head.MeetingKey,
                string.IsNullOrWhiteSpace(name)
                    ? string.Create(CultureInfo.InvariantCulture, $"{circuit.ShortName} {head.Year}")
                    : name,
                circuit,
                slots,
                circuitImage));
        }

        return result.ToImmutable();
    }

}
