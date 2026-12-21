using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Weekend;

/// <summary>One row of the weekend timetable.</summary>
public sealed partial class SessionRow : ObservableObject
{
    public SessionRow(WeekendSchedule schedule, SessionSlot slot)
    {
        Schedule = schedule;
        Slot = slot;
        Name = slot.Name;
        Type = slot.Type;
        Start = slot.Start;
        End = slot.End;
        When = Dates.DayTime(Start) +
               $"–{End.ToLocalTime():HH:mm}";
    }

    public WeekendSchedule Schedule { get; }

    public SessionSlot Slot { get; }

    public bool HasResults => Slot.HasTelemetry();

    public bool ShowTimingsOnly => !HasResults;

    public string ResultsAutomationId => Slot.SessionKey is { } key ? $"weekend.results.{key}" : string.Empty;

    public string Name { get; }

    public string Type { get; }

    public DateTimeOffset Start { get; }

    public DateTimeOffset End { get; }

    /// <summary>Pre-formatted so the cell needs no converter.</summary>
    public string When { get; }

    [ObservableProperty]
    public partial bool IsNext { get; set; }

    [ObservableProperty]
    public partial string Marker { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowMarker { get; set; }
}

/// <summary>Drives the weekend hub: which meeting, which session, how long until it.</summary>
public sealed partial class WeekendViewModel : ObservableObject
{
    private readonly RaceSelectionService _selection;
    private readonly TimeProvider _timeProvider;
    private WeekendSchedule? _schedule;
    private RaceSelectionSnapshot? _selected;

    public WeekendViewModel(RaceSelectionService selection, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _selection = selection;
        _timeProvider = timeProvider;
        _selection.Changed += (_, _) => ApplySelection();

        Headline = "race weekend";
        PhaseLabel = "loading timetable";
        Countdown = string.Empty;
        Status = string.Empty;
    }

    /// <summary>Timetable rows in running order.</summary>
    public ObservableCollection<SessionRow> Sessions { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string PhaseLabel { get; set; }

    [ObservableProperty]
    public partial string Countdown { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Loads the shared race selection when needed, then recomputes the phase against the clock.</summary>
    public async Task RefreshAsync(bool force, CancellationToken cancellationToken)
    {
        if (_selection.Current is null)
        {
            IsBusy = true;
            Status = "loading timetable";
        }

        try
        {
            await _selection.EnsureInitializedAsync(cancellationToken).ConfigureAwait(true);
            ApplySelection();
        }
        finally
        {
            if (_selection.Current is null)
            {
                IsBusy = false;
            }
        }
    }

    private void ApplySelection()
    {
        var snapshot = _selection.Current;
        var previous = _selected;
        var schedule = snapshot?.Schedule;
        if (schedule is null && _schedule is not null && snapshot is not null && previous?.Race == snapshot.Race)
        {
            var previousSource = previous.Source is { Length: > 0 } name ? $" · source {name}" : string.Empty;
            Status = (snapshot.Problem is { } problem ? $"showing previous timetable · {problem}" : "refreshing timetable")
                + previousSource + (previous.TelemetryAvailable ? string.Empty : $" · {TimetableNotice.TimingsOnly}");
            IsBusy = snapshot.IsResolvingSchedule;
            return;
        }

        _selected = snapshot;

        if (!ReferenceEquals(schedule, _schedule) || _schedule is null)
        {
            _schedule = schedule;
            Sessions.Clear();

            if (schedule is not null)
            {
                foreach (var session in schedule.Sessions)
                {
                    Sessions.Add(new SessionRow(schedule, session));
                }
            }
        }

        if (schedule is null)
        {
            Headline = snapshot?.Title ?? "race weekend";
            PhaseLabel = snapshot?.IsResolvingSchedule == true ? "loading race" : "no timetable";
            Countdown = string.Empty;
            Status = snapshot?.Problem ?? (snapshot is null ? "loading timetable" : "loading timetable for this race");
            IsBusy = snapshot?.IsResolvingSchedule == true;
            return;
        }

        Headline = snapshot?.Title ?? schedule.MeetingName;
        var where = $"{schedule.Circuit.Name}, {schedule.Circuit.Country} · times shown in your timezone";
        var sourceNote = snapshot?.Source is { Length: > 0 } source
            ? $" · source {source}" + (snapshot.TelemetryAvailable ? string.Empty : $" · {TimetableNotice.TimingsOnly}")
            : string.Empty;
        Status = (snapshot?.Problem ?? where) + sourceNote;
        IsBusy = false;
        Recompute();
    }

    /// <summary>Recomputes the phase without touching the network. Safe to call on a timer.</summary>
    public void Recompute()
    {
        if (_schedule is null)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();
        var phase = WeekendPhaseCalculator.Evaluate(_schedule, now);
        var states = WeekendSessionStates.Evaluate(_schedule, now);

        for (var index = 0; index < Sessions.Count && index < states.Length; index++)
        {
            var state = states[index];
            Sessions[index].IsNext = state == WeekendSessionStatus.Next;
            Sessions[index].Marker = WeekendSessionStates.Label(state);
            Sessions[index].ShowMarker = true;
        }

        switch (phase)
        {
            case PreWeekend pre:
                PhaseLabel = "before the weekend";
                Countdown = $"first session in {Describe(pre.UntilFirstSession)}";
                break;

            case SessionDay day:
                PhaseLabel = $"next: {day.Next.Name}";
                Countdown = $"in {Describe(day.UntilNext)}";
                break;

            case InSession running:
                PhaseLabel = $"{running.Session.Name} in progress";
                Countdown = "live timing is not available in this build";
                break;

            case ResultsPending pending:
                PhaseLabel = $"{pending.Session.Name} finished";
                Countdown = "timing data publishes shortly after the session";
                break;

            case PostWeekend:
                PhaseLabel = "weekend complete";
                Countdown = string.Empty;
                break;
        }
    }

    private static string Describe(TimeSpan span) =>
        span.TotalDays >= 1
            ? $"{(int)span.TotalDays}d {span.Hours}h"
            : $"{span.Hours}h {Math.Max(0, span.Minutes)}m";
}
