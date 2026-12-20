using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Weekend;

namespace F1App.Services;

/// <summary>Identity of one race weekend, independent of any timetable or replay.</summary>
public sealed record RaceReference(
    int Season,
    int Round,
    string Name,
    string CircuitId,
    string CircuitName,
    string Country,
    DateOnly Date,
    int? MeetingKey)
{
    /// <summary>Stable label containing the season and round when known.</summary>
    public string Label => Round > 0
        ? $"{Season} R{Round:00} {Name}"
        : $"{Season} {Name}";
}

/// <summary>The single selected race and the state of its timetable resolution.</summary>
public sealed record RaceSelectionSnapshot(
    long Revision,
    RaceReference Race,
    WeekendSchedule? Schedule,
    bool IsResolvingSchedule,
    string? Problem,
    string? Source = null,
    bool TelemetryAvailable = true)
{
    /// <summary>Short selected-race label for headers.</summary>
    public string Label => Race.Label;

    /// <summary>Published meeting title and season.</summary>
    public string Title => Schedule is { } schedule ? $"{schedule.MeetingName} · {Race.Season}" : Label;
}

/// <summary>
/// Owns the race every race-scoped screen reads. Selection changes are immediate; a missing or failed
/// timetable never rolls the selected race back to the previous one.
/// </summary>
public sealed class RaceSelectionService
{
    private readonly RaceVaultService _vault;
    private readonly TimetableComposer _composer;
    private readonly SessionRunner _runner;
    private readonly TimeProvider _timeProvider;
    private Task? _initializing;
    private ImmutableArray<RaceReference> _options = [];
    private WeekendSchedule? _initialSchedule;
    private string? _initialSource;
    private bool _initialTelemetryAvailable = true;
    private RaceSelectionSnapshot? _current;

    public RaceSelectionService(
        RaceVaultService vault,
        TimetableComposer composer,
        SessionRunner runner,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(vault);
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _vault = vault;
        _composer = composer;
        _runner = runner;
        _timeProvider = timeProvider;
    }

    /// <summary>The current selection, or null until the first initialization finishes.</summary>
    public RaceSelectionSnapshot? Current => _current;

    /// <summary>Raised after a selection or its timetable changes; subscribers must treat it as an invalidating event.</summary>
    public event EventHandler? Changed;

    /// <summary>Resolves the initial race if the app has not selected one yet.</summary>
    public async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_current is not null)
        {
            return;
        }

        if (_initializing is not null)
        {
            await _initializing.WaitAsync(cancellationToken).ConfigureAwait(true);
            return;
        }

        _initializing = InitializeAsync(cancellationToken);
        try
        {
            await _initializing.ConfigureAwait(true);
        }
        finally
        {
            _initializing = null;
        }
    }

    /// <summary>Races available in the shared picker, newest first.</summary>
    public async Task<ImmutableArray<RaceReference>> GetOptionsAsync(CancellationToken cancellationToken)
    {
        await EnsureInitializedAsync(cancellationToken).ConfigureAwait(true);

        if (!_options.IsEmpty)
        {
            return _options;
        }

        var snapshot = await _vault.LoadAsync(cancellationToken).ConfigureAwait(true);
        _options = OptionsFrom(snapshot.Races);
        if (_current?.Race is { } current
            && !_options.Any(option => option.Season == current.Season && option.Date == current.Date))
        {
            _options = _options.Add(current).OrderByDescending(static race => race.Date).ToImmutableArray();
        }

        return _options;
    }

    /// <summary>Selects a race immediately, clears the old replay and resolves its timetable.</summary>
    public async Task<bool> SelectAsync(RaceReference race, CancellationToken cancellationToken, bool refresh = false)
    {
        ArgumentNullException.ThrowIfNull(race);

        if (!refresh && _current is { Schedule: not null } current && current.Race == race)
        {
            return true;
        }

        var revision = (_current?.Revision ?? 0) + 1;
        Publish(new RaceSelectionSnapshot(revision, race, null, true, null));

        try
        {
            await _runner.ClearAsync("no replay selected for this race", cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        var resolved = await ResolveScheduleAsync(race, cancellationToken).ConfigureAwait(true);

        if (_current?.Revision != revision)
        {
            return false;
        }

        var schedule = resolved?.Schedule;
        Publish(new RaceSelectionSnapshot(
            revision + 1,
            race,
            schedule,
            IsResolvingSchedule: false,
            Problem: schedule is null ? "No timetable is published for this race. Race-specific data is unavailable." : null,
            Source: resolved?.Source,
            TelemetryAvailable: resolved?.TelemetryAvailable ?? false));
        return schedule is not null;
    }

    /// <summary>True when this replay request belongs to the selected race, when one is selected.</summary>
    public bool IsReplayForSelection(SessionRequest? request)
    {
        if (request is null)
        {
            return false;
        }

        if (_current?.Schedule is { } schedule
            && schedule.Sessions.Any(session => session.SessionKey == request.SessionKey))
        {
            return true;
        }

        return _current?.Race is { } race
            && request.RaceDate == race.Date
            && string.Equals(request.MeetingName, race.Name, StringComparison.OrdinalIgnoreCase);
    }

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var vault = await _vault.LoadAsync(cancellationToken).ConfigureAwait(true);
        _options = OptionsFrom(vault.Races);

        var year = _timeProvider.GetUtcNow().Year;
        var loaded = await _composer.LoadAsync(year, cancellationToken).ConfigureAwait(true);

        if (loaded is WeekendTimetable timetable && timetable.Schedule.Sessions.Length > 0)
        {
            _initialSchedule = timetable.Schedule;
            _initialSource = timetable.Source;
            _initialTelemetryAvailable = timetable.TelemetryAvailable;
            var schedule = timetable.Schedule;
            var raceSlot = schedule.Sessions.LastOrDefault(static slot =>
                slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase))
                ?? schedule.Sessions[^1];
            var date = DateOnly.FromDateTime(raceSlot.Start.UtcDateTime);

            var matching = _options.FirstOrDefault(option => option.Season == year && option.Date == date);
            var race = matching ?? new RaceReference(
                year,
                0,
                schedule.MeetingName,
                schedule.Circuit.Id,
                schedule.Circuit.ShortName,
                schedule.Circuit.Country,
                date,
                schedule.MeetingKey);

            Publish(new RaceSelectionSnapshot(1, race, schedule, false, null, timetable.Source, timetable.TelemetryAvailable));
            return;
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var fallback = _options.LastOrDefault(option => option.Date <= today) ?? _options.LastOrDefault()
            ?? new RaceReference(
                year,
                0,
                "No race selected",
                string.Empty,
                "Unknown circuit",
                string.Empty,
                today,
                null);

        Publish(new RaceSelectionSnapshot(
            1,
            fallback,
            null,
            false,
            "No current timetable is published. Pick a race to see which data is available."));
    }

    private async Task<WeekendTimetable?> ResolveScheduleAsync(RaceReference race, CancellationToken cancellationToken)
    {
        if (_initialSchedule is { } initial && Matches(initial, race))
        {
            return new WeekendTimetable(initial, _initialSource ?? "OpenF1", _initialTelemetryAvailable);
        }

        if (race.Season < 2023)
        {
            return null;
        }

        var loaded = await _composer
            .LoadForRaceAsync(race.Season, race.Date, race.MeetingKey, cancellationToken)
            .ConfigureAwait(true);

        return loaded is WeekendTimetable timetable ? timetable : null;
    }

    private static bool Matches(WeekendSchedule schedule, RaceReference race)
    {
        if (race.MeetingKey is { } key && key != schedule.MeetingKey)
        {
            return false;
        }

        var raceSlot = schedule.Sessions.LastOrDefault(static slot =>
            slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase));
        if (raceSlot is null)
        {
            return false;
        }

        return DateOnly.FromDateTime(raceSlot.Start.UtcDateTime) == race.Date;
    }

    private void Publish(RaceSelectionSnapshot snapshot, bool notify = true)
    {
        _current = snapshot;
        if (notify)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private static ImmutableArray<RaceReference> OptionsFrom(ImmutableArray<ArchivedRace> races)
    {
        if (races.IsDefaultOrEmpty)
        {
            return [];
        }

        var ordered = races.OrderByDescending(static race => race.Date);
        var builder = ImmutableArray.CreateBuilder<RaceReference>(races.Length);
        foreach (var race in ordered)
        {
            builder.Add(new RaceReference(
                race.Season,
                race.Round,
                race.RaceName,
                race.CircuitId,
                race.CircuitName,
                race.Country,
                race.Date,
                null));
        }

        return builder.ToImmutable();
    }
}
