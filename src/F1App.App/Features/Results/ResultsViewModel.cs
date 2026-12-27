using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Timing;
using F1App.Theme;

namespace F1App.Features.Results;

/// <summary>A timing row, pre-formatted for the list.</summary>
public sealed record TimingDisplayRow(
    string Position,
    string Code,
    string BestLap,
    string Sector1,
    string Sector2,
    string Sector3,
    Color Sector1Color,
    Color Sector2Color,
    Color Sector3Color,
    string Gap,
    string Tyre,
    string Pits,
    Color TeamColor,
    string AccessibleText,
    // Official points and classified status, empty when the FIA result is not published yet.
    string Official)
{
    /// <summary>The columns the phone table hides, kept visible on a second line instead of dropped.</summary>
    public string PhoneDetail
    {
        get
        {
            var parts = new List<string>(5);
            if (Sector1.Length > 0)
                parts.Add($"S1 {Sector1}");
            if (Sector2.Length > 0)
                parts.Add($"S2 {Sector2}");
            if (Sector3.Length > 0)
                parts.Add($"S3 {Sector3}");
            if (Tyre.Length > 0)
                parts.Add(Tyre);
            if (Pits.Length > 0)
                parts.Add($"PIT {Pits}");
            if (Official.Length > 0)
                parts.Add(Official);
            return string.Join(" · ", parts);
        }
    }
}

/// <summary>Picks a session from the current weekend and shows its published timing table.</summary>
public sealed partial class ResultsViewModel : ObservableObject
{
    private readonly RaceSelectionService _selection;
    private readonly OpenF1SessionTimingLoader _timingLoader;
    private readonly SessionRunner _runner;
    private readonly OpenF1Client _client;
    private readonly JolpicaRaceDetailClient _jolpica;
    private readonly TimeProvider _timeProvider;
    private RaceReference? _race;
    private WeekendSchedule? _schedule;
    private string _classificationStatus = string.Empty;
    private SessionSlot? _selected;
    private long _selectionLoad;
    private long _appliedRevision;
    private bool _isContextual;
    private WeekendSchedule? _contextSchedule;
    private SessionSlot? _contextSlot;

    public ResultsViewModel(
        RaceSelectionService selection,
        OpenF1SessionTimingLoader timingLoader,
        SessionRunner runner,
        OpenF1Client client,
        JolpicaRaceDetailClient jolpica,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(timingLoader);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(jolpica);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _selection = selection;
        _timingLoader = timingLoader;
        _runner = runner;
        _client = client;
        _jolpica = jolpica;
        _timeProvider = timeProvider;
        _selection.Changed += OnSelectionChanged;

        Headline = "results";
        Status = "select a race";
        ReplayStatus = string.Empty;
        SelectedSession = -1;

        // Shown until a timetable says otherwise, so the screen before the first load is what it always was.
        CanReplay = true;
    }

    /// <summary>Session labels for the picker.</summary>
    public ObservableCollection<string> SessionNames { get; } = [];

    /// <summary>Classified drivers, in order.</summary>
    public ObservableCollection<TimingDisplayRow> Rows { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial string ReplayStatus { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsColdLoading), nameof(ShowResults))]
    public partial bool IsBusy { get; set; }

    public bool IsColdLoading => IsBusy && Rows.Count == 0;

    public bool ShowResults => !IsColdLoading;

    [ObservableProperty]
    public partial int SelectedSession { get; set; }

    /// <summary>False when the timetable publishes times but no telemetry, so there is nothing to replay.</summary>
    [ObservableProperty]
    public partial bool CanReplay { get; set; }

    /// <summary>True when this page was pushed for one fixed Weekend session.</summary>
    public bool IsContextual => _isContextual;

    /// <summary>The accepted replay generation owned by this contextual visit, or zero.</summary>
    [ObservableProperty]
    public partial long ReplayGeneration { get; set; }

    /// <summary>True when Timing/Map links can open the owned drawable generation.</summary>
    [ObservableProperty]
    public partial bool HasReplayLinks { get; set; }

    /// <summary>Fixes this visit to one Weekend schedule/slot without touching the shared selection.</summary>
    public void SetSessionContext(WeekendSchedule schedule, SessionSlot slot)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(slot);

        _isContextual = true;
        _contextSchedule = schedule;
        _contextSlot = slot;
        _selectionLoad++;
        _appliedRevision = long.MinValue;
        _schedule = schedule;
        _selected = slot;
        ClearClassification();
        SessionNames.Clear();
        ReplayStatus = string.Empty;
        ReplayGeneration = 0;
        HasReplayLinks = false;
        SelectedSession = -1;
        CanReplay = slot.HasTelemetry();
        Headline = $"{schedule.MeetingName} · {slot.Name}";
        Status = $"{schedule.Circuit.Name}, {schedule.Circuit.Country}";
        IsBusy = false;
    }

    /// <summary>Loads the fixed contextual slot exactly once per explicit visit.</summary>
    public Task LoadContextAsync(WeekendSchedule schedule, SessionSlot slot, CancellationToken cancellationToken)
    {
        if (!_isContextual || _contextSchedule != schedule || _contextSlot != slot)
        {
            SetSessionContext(schedule, slot);
        }

        return LoadSessionAsync(slot, cancellationToken);
    }

    /// <summary>Loads the selected race's timetable once and fills the picker.</summary>
    /// <returns>The index that should be selected by default, or -1.</returns>
    public async Task<int> EnsureScheduleAsync(bool refresh, CancellationToken cancellationToken)
    {
        if (_selection.Current is null)
        {
            IsBusy = true;
            Status = "loading timetable";
            try
            {
                await _selection.EnsureInitializedAsync(cancellationToken).ConfigureAwait(true);
            }
            finally
            {
                if (_selection.Current is null)
                {
                    IsBusy = false;
                }
            }
        }
        if (refresh && _selection.Current is { } current)
        {
            await _selection.SelectAsync(current.Race, cancellationToken, refresh: true).ConfigureAwait(true);
        }

        ApplySelection();

        if (_schedule is null || _selection.Current?.Schedule is null)
        {
            return -1;
        }

        return DefaultIndex(_schedule);
    }

    private void OnSelectionChanged(object? sender, EventArgs args)
    {
        if (_isContextual)
        {
            return;
        }

        ApplySelection();
    }

    private void ApplySelection()
    {
        if (_isContextual)
        {
            return;
        }

        var snapshot = _selection.Current;
        if (snapshot is null || snapshot.Revision == _appliedRevision)
        {
            return;
        }

        _appliedRevision = snapshot.Revision;
        _selectionLoad++;
        var sameRace = _race == snapshot.Race;
        _race = snapshot.Race;

        if (sameRace && _schedule is not null)
        {
            if (snapshot.Schedule is null)
            {
                Status = WithClassification(snapshot.Problem ?? "loading timetable for this race",
                    retained: !snapshot.IsResolvingSchedule);
                IsBusy = snapshot.IsResolvingSchedule;
                return;
            }

            if (_schedule.Sessions.SequenceEqual(snapshot.Schedule.Sessions))
            {
                _schedule = snapshot.Schedule;
                Headline = snapshot.Title;
                Status = Rows.Count > 0 ? _classificationStatus : $"{_schedule.Circuit.Name}, {_schedule.Circuit.Country}";
                IsBusy = false;
                return;
            }
        }

        var refreshedSlot = sameRace && _selected?.SessionKey is { } key
            ? snapshot.Schedule?.Sessions.FirstOrDefault(slot => slot.SessionKey == key)
            : null;
        _selected = refreshedSlot;
        _schedule = snapshot.Schedule;
        if (refreshedSlot is null)
        {
            ClearClassification();
        }
        SessionNames.Clear();
        ReplayStatus = string.Empty;
        SelectedSession = -1;
        IsBusy = snapshot.IsResolvingSchedule;

        if (_schedule is null)
        {
            Headline = snapshot.Title;
            Status = snapshot.Problem ?? "loading timetable for this race";
            CanReplay = false;
            return;
        }

        Headline = snapshot.Title;
        CanReplay = _schedule.Sessions.Any(static slot => slot.HasTelemetry());
        foreach (var slot in _schedule.Sessions)
        {
            SessionNames.Add($"{slot.Name} · {Dates.DayTime(slot.Start)}");
        }

        Status = Rows.Count > 0 ? _classificationStatus : $"{_schedule.Circuit.Name}, {_schedule.Circuit.Country}";
    }

    /// <summary>Loads the timing table for the session at <paramref name="index"/>.</summary>
    public async Task SelectSessionAsync(int index, CancellationToken cancellationToken)
    {
        if (_schedule is null || index < 0 || index >= _schedule.Sessions.Length)
        {
            return;
        }

        await LoadSessionAsync(_schedule.Sessions[index], cancellationToken).ConfigureAwait(true);
    }

    private async Task LoadSessionAsync(SessionSlot slot, CancellationToken cancellationToken)
    {
        var load = ++_selectionLoad;
        if (_selected != slot)
        {
            ReplayStatus = string.Empty;
            ClearClassification();
        }

        _selected = slot;
        CanReplay = slot.HasTelemetry();
        IsBusy = true;

        try
        {
            if (slot.SessionKey is not { } sessionKey)
            {
                Status = $"no telemetry for {slot.Name} ({slot.Source}) · {TimetableNotice.TimingsOnly}";
                return;
            }

            Status = WithClassification($"loading {slot.Name}");
            var loaded = await _timingLoader
                .LoadAsync(sessionKey, slot.Name, slot.Start, cancellationToken)
                .WaitAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();

            if (load != _selectionLoad)
            {
                return;
            }

            if (loaded is not SessionTiming timing)
            {
                if (loaded is HttpFailure restriction
                    && OpenF1Access.IsSessionRestriction(restriction)
                    && TryResolveJolpicaRace(slot, out var race))
                {
                    await LoadJolpicaClassificationAsync(slot, race, load, cancellationToken).ConfigureAwait(true);
                    return;
                }

                Status = WithClassification(loaded switch
                {
                    HttpFailure failure when OpenF1Access.IsSessionRestriction(failure) => OpenF1Access.RestrictedDuringSession,
                    NothingPublished or HttpFailure { StatusCode: 404 } when slot.Start > _timeProvider.GetUtcNow() =>
                        "no classification published for this session yet",
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "results"),
                    _ => "results unavailable",
                }, retained: true);
                return;
            }

            // Session bests are what the purple sector in a timing tower means.
            var best1 = timing.Entries.Min(static entry => entry.BestSector1 ?? TimeSpan.MaxValue);
            var best2 = timing.Entries.Min(static entry => entry.BestSector2 ?? TimeSpan.MaxValue);
            var best3 = timing.Entries.Min(static entry => entry.BestSector3 ?? TimeSpan.MaxValue);

            var (official, officialStatus) = await LoadOfficialAsync(sessionKey, cancellationToken)
                .WaitAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            if (load != _selectionLoad)
            {
                return;
            }

            var grid = await LoadGridAsync(slot, cancellationToken)
                .WaitAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            if (load != _selectionLoad)
            {
                return;
            }

            var passes = await LoadOvertakesAsync(sessionKey, cancellationToken)
                .WaitAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            if (load != _selectionLoad)
            {
                return;
            }

            var rows = timing.Entries.Select(entry => ToRow(entry, best1, best2, best3, official, grid, passes)).ToArray();
            Rows.Clear();
            foreach (var row in rows)
            {
                Rows.Add(row);
            }

            _classificationStatus = $"{timing.Entries.Length} drivers · {timing.Start.ToLocalTime().ToString("ddd dd MMM HH:mm", Dates.Culture)} · {officialStatus}";
            Status = _classificationStatus;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (load == _selectionLoad)
            {
                Status = WithClassification($"{slot.Name} results load cancelled", retained: true);
            }
        }
        catch (Exception exception)
        {
            if (load == _selectionLoad)
            {
                Status = WithClassification($"could not load session results: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}", retained: true);
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "session results");
        }
        finally
        {
            if (load == _selectionLoad)
            {
                IsBusy = false;
            }
        }
    }

    private void ClearClassification()
    {
        Rows.Clear();
        _classificationStatus = string.Empty;
        OnPropertyChanged(nameof(IsColdLoading));
        OnPropertyChanged(nameof(ShowResults));
    }

    /// <summary>Maps a restricted OpenF1 race session back to the date-verified Jolpica season/round.</summary>
    private bool TryResolveJolpicaRace(SessionSlot slot, out RaceReference race)
    {
        race = null!;
        if (!slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase)
            || _selection.Current?.Race is not { Round: > 0, Season: >= 1950 } current)
        {
            return false;
        }

        var raceDate = DateOnly.FromDateTime(slot.Start.UtcDateTime);
        if (current.Season != slot.Start.UtcDateTime.Year
            || current.Date != raceDate
            || (_schedule is not null && current.MeetingKey is { } meetingKey && _schedule.MeetingKey != meetingKey))
        {
            return false;
        }

        race = current;
        return true;
    }

    /// <summary>Shows Jolpica's classification when OpenF1 refuses a live-session race request.</summary>
    private async Task LoadJolpicaClassificationAsync(
        SessionSlot slot,
        RaceReference race,
        long load,
        CancellationToken cancellationToken)
    {
        Status = WithClassification($"OpenF1 restricted · loading {slot.Name} classification from Jolpica");
        var loaded = await _jolpica
            .GetClassificationAsync(race.Season, race.Round, cancellationToken)
            .WaitAsync(cancellationToken)
            .ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();
        if (load != _selectionLoad)
        {
            return;
        }

        if (loaded is not RaceDetail detail || detail.Classification.IsEmpty)
        {
            var reason = loaded is RaceDetail
                ? "no Jolpica classification rows published for this race"
                : FetchStatus.Describe(loaded, "Jolpica classification");
            Status = WithClassification($"{OpenF1Access.RestrictedDuringSession} · {reason}", retained: true);
            return;
        }

        if (detail.Date != race.Date)
        {
            Status = WithClassification(
                $"{OpenF1Access.RestrictedDuringSession} · Jolpica classification did not match this race date",
                retained: true);
            return;
        }

        Rows.Clear();
        foreach (var row in detail.Classification)
        {
            Rows.Add(ToFallbackRow(row));
        }

        _classificationStatus = $"{detail.Classification.Length} drivers · {slot.Start.ToLocalTime().ToString("ddd dd MMM HH:mm", Dates.Culture)} · Jolpica classification · OpenF1 restricted";
        Status = _classificationStatus;
    }

    private static TimingDisplayRow ToFallbackRow(RaceClassificationRow row)
    {
        var neutral = Color.FromArgb("#94A3B8");
        var position = string.IsNullOrWhiteSpace(row.Position) ? "—" : row.Position;
        var code = string.IsNullOrWhiteSpace(row.DriverCode) ? row.DriverName : row.DriverCode;
        var official = DescribeFallbackOfficial(row);
        var accessible = string.IsNullOrWhiteSpace(official)
            ? $"{row.DriverName}, position {position}, {row.Constructor}"
            : $"{row.DriverName}, position {position}, {row.Constructor}, {official}";

        return new TimingDisplayRow(
            position,
            code,
            "—",
            "—",
            "—",
            "—",
            neutral,
            neutral,
            neutral,
            "—",
            "—",
            "—",
            neutral,
            accessible,
            official);
    }

    private static string DescribeFallbackOfficial(RaceClassificationRow row)
    {
        var parts = new List<string>();
        if (row.Points > 0)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{row.Points:0.#} pts"));
        }

        if (!string.IsNullOrWhiteSpace(row.Status))
        {
            parts.Add(row.Status);
        }

        if (row.Grid is { } grid && grid > 0
            && int.TryParse(row.Position, NumberStyles.Integer, CultureInfo.InvariantCulture, out var finish)
            && finish > 0)
        {
            parts.Add($"places {new PlacesGained(grid, finish).Describe()}");
        }

        return string.Join(" · ", parts);
    }

    private string WithClassification(string message, bool retained = false) => Rows.Count == 0
        ? message
        : $"{message} · {(retained ? "showing previous classification · " : string.Empty)}{_classificationStatus}";

    /// <summary>Switches the app's replay to the session on screen.</summary>
    public async Task ReplaySelectedAsync(CancellationToken cancellationToken)
    {
        if (_selected is not { } slot || _schedule is null)
        {
            return;
        }

        if (slot.SessionKey is not { } sessionKey)
        {
            ReplayStatus = $"cannot replay {slot.Name}: {slot.Source} publishes the timetable, not telemetry";
            return;
        }

        ReplayStatus = $"loading {slot.Name} replay";
        ReplayGeneration = 0;
        HasReplayLinks = false;
        var reason = await _runner
            .SwitchToAsync(
                new SessionRequest(
                    sessionKey,
                    slot.Name,
                    slot.Start.AddMinutes(10),
                    _schedule.Circuit.Id,
                    _schedule.MeetingName,
                    _selection.Current?.Race.Date ?? DateOnly.FromDateTime(slot.Start.UtcDateTime),
                    _schedule.CircuitImage),
                cancellationToken)
            .ConfigureAwait(true);

        if (_selected == slot)
        {
            var state = _runner.State;
            ReplayGeneration = reason is null && state.IsDrawable ? state.Generation : 0;
            HasReplayLinks = ReplayGeneration != 0;
            ReplayStatus = reason is null
                ? $"recorded {slot.Name} ready in Timing"
                : $"could not replay {slot.Name}: {reason}";
        }
    }

    private int DefaultIndex(WeekendSchedule schedule)
    {
        var now = _timeProvider.GetUtcNow();
        var index = -1;

        for (var i = 0; i < schedule.Sessions.Length; i++)
        {
            if (schedule.Sessions[i].End < now)
            {
                index = i;
            }
        }

        return index >= 0 ? index : 0;
    }

    /// <summary>The optional official FIA classification; its status does not suppress usable timing rows.</summary>
    private async Task<(Dictionary<int, OpenF1SessionResult> Rows, string Status)> LoadOfficialAsync(
        int sessionKey,
        CancellationToken cancellationToken)
    {
        var loaded = await _client.GetSessionResultAsync(sessionKey, cancellationToken).ConfigureAwait(true);

        return loaded switch
        {
            System.Collections.Immutable.ImmutableArray<OpenF1SessionResult> { IsEmpty: false } results =>
                (results.GroupBy(static row => row.DriverNumber).ToDictionary(static g => g.Key, static g => g.First()), "published data"),
            System.Collections.Immutable.ImmutableArray<OpenF1SessionResult> or NothingPublished =>
                ([], "official points not published yet"),
            _ => ([], "official results unavailable"),
        };
    }

    /// <summary>
    /// Grid positions for a race, keyed by driver number.
    /// </summary>
    /// <remarks>
    /// The grid is published against the qualifying session, not the race (measured: the race key answers an
    /// empty list), so the sibling session is resolved from the same weekend before asking. No qualifying slot
    /// means no grid and no delta - never an invented one.
    /// </remarks>
    private async Task<Dictionary<int, int>> LoadGridAsync(
        SessionSlot slot,
        CancellationToken cancellationToken)
    {
        if (_schedule is null || !slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        var qualifying = _schedule.Sessions.FirstOrDefault(
            session => session.Type.Contains("Qualifying", StringComparison.OrdinalIgnoreCase)
                       || session.Name.Contains("Qualifying", StringComparison.OrdinalIgnoreCase));

        if (qualifying is null)
        {
            return [];
        }

        var loaded = await _client
            .GetStartingGridAsync(qualifying.SessionKey!.Value, cancellationToken)
            .ConfigureAwait(true);

        if (loaded is not System.Collections.Immutable.ImmutableArray<OpenF1StartingGrid> rows)
        {
            return [];
        }

        return rows
            .Where(static row => row.DriverNumber is not null && row.Position is not null)
            .GroupBy(static row => row.DriverNumber!.Value)
            .ToDictionary(static group => group.Key, static group => group.First().Position!.Value);
    }

    /// <summary>
    /// Passes per driver, keyed by driver number, made and suffered.
    /// </summary>
    /// <remarks>
    /// The provider warns the list may be incomplete, so this is reported as "overtakes", never as "on-track
    /// passes" - a position change from a pit stop or a penalty is in the same list.
    /// </remarks>
    private async Task<Dictionary<int, OvertakeTally>> LoadOvertakesAsync(
        int sessionKey,
        CancellationToken cancellationToken)
    {
        var loaded = await _client.GetOvertakesAsync(sessionKey, cancellationToken).ConfigureAwait(true);

        if (loaded is not System.Collections.Immutable.ImmutableArray<OpenF1Overtake> passes)
        {
            return [];
        }

        var made = new Dictionary<int, int>();
        var lost = new Dictionary<int, int>();

        foreach (var pass in passes)
        {
            if (pass.OvertakingDriverNumber is { } attacker)
            {
                made[attacker] = made.GetValueOrDefault(attacker) + 1;
            }

            if (pass.OvertakenDriverNumber is { } victim)
            {
                lost[victim] = lost.GetValueOrDefault(victim) + 1;
            }
        }

        return made.Keys
            .Union(lost.Keys)
            .ToDictionary(
                static driver => driver,
                driver => new OvertakeTally(made.GetValueOrDefault(driver), lost.GetValueOrDefault(driver)));
    }

    private static string DescribeOfficial(OpenF1SessionResult? official)
    {
        if (official is null)
        {
            return string.Empty;
        }

        var status = official switch
        {
            { Disqualified: true } => "DSQ",
            { DidNotStart: true } => "DNS",
            { DidNotFinish: true } => "DNF",
            _ => string.Empty,
        };

        var points = official.Points is { } value and > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{value:0.#} pts")
            : string.Empty;

        return (points, status) switch
        {
            ("", "") => string.Empty,
            ("", _) => status,
            (_, "") => points,
            _ => $"{points} · {status}",
        };
    }

    private static TimingDisplayRow ToRow(
        DriverTiming entry,
        TimeSpan best1,
        TimeSpan best2,
        TimeSpan best3,
        Dictionary<int, OpenF1SessionResult> official,
        Dictionary<int, int> grid,
        Dictionary<int, OvertakeTally> passes)
    {
        var position = entry.Position == 0 ? "—" : entry.Position.ToString(CultureInfo.InvariantCulture);
        var gap = RaceFormat.Gap(entry.GapToLeaderSeconds);

        var accessible =
            $"{entry.Code}, position {position}, best lap {RaceFormat.Lap(entry.BestLap)}, gap {gap}, " +
            $"{entry.Compound} tyres {entry.TyreAgeLaps} laps old, {entry.PitStops} pit stops";

        return new TimingDisplayRow(
            position,
            entry.Code,
            RaceFormat.Lap(entry.BestLap),
            RaceFormat.Sector(entry.BestSector1),
            RaceFormat.Sector(entry.BestSector2),
            RaceFormat.Sector(entry.BestSector3),
            SectorColour(entry.BestSector1, best1),
            SectorColour(entry.BestSector2, best2),
            SectorColour(entry.BestSector3, best3),
            gap,
            RaceFormat.Tyre(entry.Compound, entry.TyreAgeLaps),
            entry.PitStops.ToString(CultureInfo.InvariantCulture),
            ParseColour(entry.TeamColourHex),
            accessible,
            WithOvertakes(
                WithPlaces(
                    DescribeOfficial(official.GetValueOrDefault(entry.DriverNumber)),
                    grid.GetValueOrDefault(entry.DriverNumber),
                    entry.Position),
                passes.GetValueOrDefault(entry.DriverNumber)));
    }

    /// <summary>Adds "+2 places" to the official text when both the grid slot and the finish are known.</summary>
    private static string WithPlaces(string official, int gridPosition, int finishPosition)
    {
        if (gridPosition <= 0 || finishPosition <= 0)
        {
            return official;
        }

        var places = new PlacesGained(gridPosition, finishPosition).Describe();
        return official.Length == 0 ? $"places {places}" : $"{official} · places {places}";
    }

    /// <summary>Appends the pass tally when the provider published any.</summary>
    private static string WithOvertakes(string official, OvertakeTally passes)
    {
        var described = passes.Describe();

        if (described.Length == 0)
        {
            return official;
        }

        return official.Length == 0 ? described : $"{official} · {described}";
    }

    private static Color SectorColour(TimeSpan? value, TimeSpan best) =>
        value is not null && value == best ? Color.FromArgb("#A855F7") : Color.FromArgb("#94A3B8");

    private static Color ParseColour(string hex)
    {
        try
        {
            return Color.FromArgb(hex);
        }
        catch (ArgumentException)
        {
            return Theme.Themes.Current.TextSecondary;
        }
    }
}
