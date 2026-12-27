using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Timing;
using F1App.Theme;

namespace F1App.Features.PitWall;

/// <summary>One car on the pit wall.</summary>
/// <remarks>
/// Speed and gear are observable rather than positional: they change at 15 Hz while the classification
/// does not, so replacing the row would rebuild its view twenty times a second for two changed characters.
/// </remarks>
public sealed partial class PitWallRow : ObservableObject
{
    public PitWallRow(
        int driverNumber,
        string position,
        string driver,
        string gap,
        string interval,
        string tyre,
        string tyreAge,
        Color tyreColor,
        Color sector1,
        Color sector2,
        Color sector3,
        Color teamColor,
        string accessibleText)
    {
        DriverNumber = driverNumber;
        Position = position;
        Driver = driver;
        Gap = gap;
        Interval = interval;
        Tyre = tyre;
        TyreAge = tyreAge;
        TyreColor = tyreColor;
        Sector1 = sector1;
        Sector2 = sector2;
        Sector3 = sector3;
        TeamColor = teamColor;
        AccessibleText = accessibleText;
        Speed = "—";
        Gear = "—";
    }

    public int DriverNumber { get; }

    public string Position { get; }

    public string Driver { get; }

    public string Gap { get; }

    public string Interval { get; }

    public string Tyre { get; }

    public string TyreAge { get; }

    public Color TyreColor { get; }

    public Color Sector1 { get; }

    public Color Sector2 { get; }

    public Color Sector3 { get; }

    public Color TeamColor { get; }

    public string AccessibleText { get; }

    [ObservableProperty]
    public partial string Speed { get; set; }

    [ObservableProperty]
    public partial string Gear { get; set; }
}

/// <summary>
/// The pit-wall screen: classification from the published session timing, live speed and gear from the
/// replay that is currently running.
/// </summary>
/// <remarks>
/// Two sources, one row: the timing loader gives positions, gaps, sectors and tyres for the session, and
/// the snapshot store gives what each car is doing right now. Nothing is interpolated between them - a
/// row shows the published classification and the newest telemetry sample, and the two are labelled as
/// such in the status line.
/// </remarks>
public sealed partial class PitWallViewModel : ObservableObject
{
    private const double SectorGreenThresholdSeconds = 0.3;

    private readonly SessionRunner _runner;
    private readonly RaceSelectionService _selection;
    private readonly OpenF1SessionTimingLoader _timing;
    private readonly OpenF1Client _client;
    private readonly TelemetrySnapshotStore _store;
    private readonly SessionContextService _context;
    private readonly IClock _clock;
    private readonly TelemetryFrame[] _frames = new TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber];
    private SessionTiming? _timingData;
    private int _loadedSessionKey;
    private long _loadedGeneration;
    private int _loadSerial;

    public PitWallViewModel(SessionRunner runner, RaceSelectionService selection, OpenF1SessionTimingLoader timing, OpenF1Client client, TelemetrySnapshotStore store, SessionContextService context, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(timing);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(clock);

        _runner = runner;
        _selection = selection;
        _timing = timing;
        _client = client;
        _store = store;
        _context = context;
        _clock = clock;
        _selection.Changed += (_, _) => OnRaceChanged();

        Headline = "pit wall";
        Subhead = "waiting for the replay";
        SelectedRace = "no race selected";
        SessionState = "no replay";
        Status = "no session loaded";
        FocusDriver = "—";
        FocusDetail = string.Empty;
        LiveSpeed = "—";
        LiveGear = "—";
        LiveDrs = "—";
        LiveThrottle = "—";
        Cars = "—";
        Fastest = "—";
        DrsOpen = "—";
        Window = "—";
    }

    /// <summary>Every car, in published classification order.</summary>
    public ObservableCollection<PitWallRow> Rows { get; } = [];

    /// <summary>The race's published name, for the header's circuit card. Empty when the replay carries none.</summary>
    public string MeetingName => _selection.IsReplayForSelection(_runner.State.Request)
        ? _runner.MeetingName
        : _selection.Current?.Race.Name ?? string.Empty;

    /// <summary>Provider track-layout icon URL for the meeting, from the replay or selected timetable.</summary>
    public string? MeetingCircuitImage => _selection.IsReplayForSelection(_runner.State.Request)
        ? _runner.CircuitImage
        : _selection.Current?.Schedule?.CircuitImage;

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string SelectedRace { get; set; }

    [ObservableProperty]
    public partial string SessionState { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial string Cars { get; set; }

    [ObservableProperty]
    public partial string Fastest { get; set; }

    [ObservableProperty]
    public partial string DrsOpen { get; set; }

    [ObservableProperty]
    public partial string Window { get; set; }

    [ObservableProperty]
    public partial string FocusDriver { get; set; }

    [ObservableProperty]
    public partial string FocusDetail { get; set; }

    [ObservableProperty]
    public partial Color FocusColor { get; set; } = Colors.Transparent;

    /// <summary>Car number of the focused row, so the focus pane can trace it.</summary>
    [ObservableProperty]
    public partial int FocusDriverNumber { get; set; }

    [ObservableProperty]
    public partial string LiveSpeed { get; set; }

    [ObservableProperty]
    public partial string LiveGear { get; set; }

    [ObservableProperty]
    public partial string LiveDrs { get; set; }

    [ObservableProperty]
    public partial string LiveThrottle { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPreparingTiming))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPreparingTiming))]
    public partial bool IsReplayLoading { get; set; }

    public bool IsPreparingTiming => IsBusy || IsReplayLoading;

    [ObservableProperty]
    public partial bool IsLoaded { get; set; }

    /// <summary>Track conditions for the session, or empty when the provider published none.</summary>
    [ObservableProperty]
    public partial string Conditions { get; set; } = string.Empty;

    /// <summary>The last few race-control messages, newest first, one per line.</summary>
    [ObservableProperty]
    public partial string RaceControl { get; set; } = string.Empty;

    /// <summary>Loads the classification for the session the runner is replaying.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var runner = _runner.State;
        var selected = _selection.Current;
        var key = runner.Request?.SessionKey ?? 0;
        if (!string.IsNullOrWhiteSpace(selected?.Race.Label))
        {
            SelectedRace = selected.Title;
        }

        if (key == 0 || !_selection.IsReplayForSelection(runner.Request))
        {
            _loadSerial++;
            ClearLoadedState();
            IsBusy = false;
            RefreshReplayState();
            Headline = "No session selected";
            Status = selected?.Problem ?? "This race has no replay selected. Open Results or Season to replay a session.";
            return;
        }

        var generation = runner.Generation;
        if (IsLoaded && _loadedGeneration == generation && _loadedSessionKey == key && _timingData is not null)
        {
            return;
        }

        var serial = ++_loadSerial;
        ClearLoadedState();
        _loadedGeneration = generation;
        IsBusy = true;
        Headline = runner.Label;
        Status = "loading classification";

        var sessionKey = key;
        FetchResult<SessionTiming> loaded;
        try
        {
            loaded = await _timing.LoadAsync(sessionKey, runner.Label, _clock.UtcNow, cancellationToken)
                .ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            if (serial == _loadSerial && generation == _runner.State.Generation)
            {
                Status = exception is OperationCanceledException
                    ? "classification load cancelled"
                    : $"pit wall unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            throw;
        }
        finally
        {
            if (serial == _loadSerial && generation == _runner.State.Generation)
            {
                IsBusy = false;
            }
        }

        if (serial != _loadSerial || generation != _runner.State.Generation || sessionKey != _runner.SessionKey)
        {
            return;
        }

        switch (loaded)
        {
            case SessionTiming timing:
                _timingData = timing;
                _loadedSessionKey = sessionKey;
                BuildRows(timing);
                IsLoaded = true;
                Status = $"{timing.Entries.Length} cars · classification from OpenF1 · speeds from the recorded replay";
                break;

            case NothingPublished or HttpFailure:
                _loadedSessionKey = 0;
                Status = loaded is HttpFailure failure && OpenF1Access.IsSessionRestriction(failure)
                    ? OpenF1Access.RestrictedDuringSession
                    : FetchStatus.Describe(loaded, "classification");
                if (_runner.State.Generation == generation
                    && _runner.Loaded?.SessionKey == sessionKey
                    && BuildRowsFromStore(generation) > 0)
                {
                    Status += " · showing recorded samples only";
                    IsLoaded = true;
                    _loadedSessionKey = sessionKey;
                }

                break;

            case RateLimited:
                Status = FetchStatus.Describe(loaded, "classification");
                break;
        }

        RefreshReplayState();

        await LoadContextAsync(generation, sessionKey, cancellationToken).ConfigureAwait(true);
    }

    private void ClearLoadedState()
    {
        Rows.Clear();
        _timingData = null;
        IsLoaded = false;
        _loadedSessionKey = 0;
        _loadedGeneration = 0;
        Conditions = string.Empty;
        RaceControl = string.Empty;
        Cars = Fastest = DrsOpen = Window = "—";
        FocusDriver = "—";
        FocusDetail = string.Empty;
        FocusColor = Colors.Transparent;
        FocusDriverNumber = 0;
        LiveSpeed = LiveGear = LiveDrs = LiveThrottle = "—";
    }

    private void OnRaceChanged()
    {
        var snapshot = _selection.Current;
        _loadSerial++;
        ClearLoadedState();
        IsBusy = false;
        SelectedRace = snapshot?.Title ?? "no race selected";
        Headline = "No session selected";
        Subhead = "no replay selected";
        SessionState = snapshot?.IsResolvingSchedule == true ? "resolving timetable" : "no replay";
        Status = snapshot?.Problem ?? "choose a session to replay";
    }

    /// <summary>Refreshes the visible replay state independent of the classification load.</summary>
    public void RefreshReplayState()
    {
        var state = _runner.State;
        var matches = _selection.IsReplayForSelection(state.Request);
        var resolving = _selection.Current?.IsResolvingSchedule == true;
        IsReplayLoading = resolving || (matches && state.Phase == ReplayPhase.Loading);
        SessionState = resolving ? "Loading the race timetable…"
            : !matches ? "No replay selected"
            : state.Phase switch
            {
                ReplayPhase.Loading => "Loading replay",
                ReplayPhase.Ready => "Recorded replay",
                ReplayPhase.Paused => "Replay paused",
                ReplayPhase.Ended => "Replay ended",
                ReplayPhase.Unavailable => state.Status,
                _ => "No replay selected",
            };
        Subhead = matches ? state.Label : "no replay for selected race";
    }

    /// <summary>
    /// Reads the session's conditions and race-control messages.
    /// </summary>
    /// <remarks>
    /// Four messages here: this screen has the room, and the strip is context for the numbers beside it - a yellow
    /// explains a slow sector, a safety car explains a compressed gap - not a transcript. The ordering and the
    /// formatting live in <see cref="SessionContextService"/>, which the Timing tower uses too.
    /// </remarks>
    private async Task LoadContextAsync(long generation, int sessionKey, CancellationToken cancellationToken)
    {
        var context = await _context
            .GetAsync(sessionKey, maxMessages: 4, cancellationToken)
            .ConfigureAwait(true);

        if (_runner.State.Generation != generation || _runner.SessionKey != sessionKey)
        {
            return;
        }

        Conditions = context.Conditions;
        RaceControl = context.RaceControl;
    }

    /// <summary>Refreshes the live columns. Called from the page tick.</summary>
    public void Tick()
    {
        var state = _runner.State;
        if (!_selection.IsReplayForSelection(state.Request))
        {
            ClearLoadedState();
            return;
        }

        if (_loadedGeneration == 0 || _loadedGeneration != state.Generation)
        {
            _loadSerial++;
            ClearLoadedState();
            return;
        }

        if (!_runner.TryReadReplay(_loadedGeneration, _frames, out var replayState, out var count) || count == 0)
        {
            ClearLiveReadouts();
            return;
        }

        var fastest = 0;
        var drsOpen = 0;
        var speedByDriver = new Dictionary<int, (short Speed, byte Gear, string Drs)>();

        for (var i = 0; i < count; i++)
        {
            ref readonly var frame = ref _frames[i];
            fastest = Math.Max(fastest, frame.SpeedKph);

            if (frame.Drs == DrsState.Active)
            {
                drsOpen++;
            }

            speedByDriver[frame.DriverNumber] = (frame.SpeedKph, frame.Gear, frame.Drs == DrsState.Active ? "DRS" : "—");
        }

        Cars = count.ToString(CultureInfo.InvariantCulture);
        Fastest = string.Create(CultureInfo.InvariantCulture, $"{fastest} kph");
        DrsOpen = drsOpen.ToString(CultureInfo.InvariantCulture);
        Window = replayState.Session is { } session
            ? string.Create(CultureInfo.InvariantCulture, $"{(session.To - session.From).TotalSeconds:F0}s")
            : "—";

        foreach (var row in Rows)
        {
            if (speedByDriver.TryGetValue(row.DriverNumber, out var live))
            {
                row.Speed = live.Speed.ToString(CultureInfo.InvariantCulture);
                row.Gear = live.Gear.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                row.Speed = "—";
                row.Gear = "—";
            }
        }

        UpdateFocus(speedByDriver);
    }

    private void ClearLiveReadouts()
    {
        Cars = Fastest = DrsOpen = Window = "—";
        LiveSpeed = LiveGear = LiveDrs = LiveThrottle = "—";
    }

    private void BuildRows(SessionTiming timing)
    {
        Rows.Clear();

        var best1 = Min(timing.Entries, static entry => entry.BestSector1);
        var best2 = Min(timing.Entries, static entry => entry.BestSector2);
        var best3 = Min(timing.Entries, static entry => entry.BestSector3);

        double? previousGap = null;

        foreach (var entry in timing.Entries)
        {
            var interval = entry.GapToLeaderSeconds is { } gap && previousGap is { } previous
                ? RaceFormat.Gap(gap - previous)
                : "—";

            if (entry.GapToLeaderSeconds is { } current)
            {
                previousGap = current;
            }

            Rows.Add(new PitWallRow(
                driverNumber: entry.DriverNumber,
                position: entry.Position == 0 ? "—" : entry.Position.ToString(CultureInfo.InvariantCulture),
                driver: entry.Code,
                gap: RaceFormat.Gap(entry.GapToLeaderSeconds),
                interval: interval,
                tyre: entry.Compound.Length > 0 ? entry.Compound[..1] : "?",
                tyreAge: string.Create(CultureInfo.InvariantCulture, $"{entry.TyreAgeLaps}L"),
                tyreColor: TyreColour(entry.Compound),
                sector1: SectorColour(entry.BestSector1, best1),
                sector2: SectorColour(entry.BestSector2, best2),
                sector3: SectorColour(entry.BestSector3, best3),
                teamColor: Parse(entry.TeamColourHex),
                accessibleText:
                    $"{entry.Code}, position {entry.Position}, gap {RaceFormat.Gap(entry.GapToLeaderSeconds)}, " +
                    $"{entry.Compound} tyres {entry.TyreAgeLaps} laps old"));
        }
    }

    private int BuildRowsFromStore(long generation)
    {
        Rows.Clear();
        if (!_runner.TryReadReplay(generation, _frames, out var replayState, out var count))
        {
            return 0;
        }

        for (var i = 0; i < count; i++)
        {
            ref readonly var frame = ref _frames[i];
            var identity = replayState.Session?.DriverFor(frame.DriverNumber);

            Rows.Add(new PitWallRow(
                driverNumber: frame.DriverNumber,
                position: "—",
                driver: identity?.Code ?? $"CAR {frame.DriverNumber}",
                gap: "—",
                interval: "—",
                tyre: "?",
                tyreAge: "—",
                tyreColor: Themes.Current.SurfaceMuted,
                sector1: Themes.Current.SurfaceMuted,
                sector2: Themes.Current.SurfaceMuted,
                sector3: Themes.Current.SurfaceMuted,
                teamColor: identity is null ? Themes.Current.TextSecondary : Parse(identity.TeamColorHex),
                accessibleText: $"{identity?.Code ?? frame.DriverNumber.ToString()}, recorded replay"));
        }

        return count;
    }

    private void UpdateFocus(Dictionary<int, (short Speed, byte Gear, string Drs)> live)
    {
        var focused = Rows.FirstOrDefault();

        if (focused is null)
        {
            return;
        }

        FocusDriver = focused.Driver;
        FocusDriverNumber = focused.DriverNumber;
        FocusColor = focused.TeamColor;
        FocusDetail = $"{focused.Position} · {focused.Gap}";

        if (live.TryGetValue(focused.DriverNumber, out var sample))
        {
            LiveSpeed = sample.Speed.ToString(CultureInfo.InvariantCulture);
            LiveGear = sample.Gear.ToString(CultureInfo.InvariantCulture);
            LiveDrs = sample.Drs;
        }
        else
        {
            LiveSpeed = LiveGear = LiveDrs = "—";
        }
    }


    private static TimeSpan Min(
        System.Collections.Immutable.ImmutableArray<DriverTiming> entries,
        Func<DriverTiming, TimeSpan?> selector)
    {
        var best = TimeSpan.MaxValue;

        foreach (var entry in entries)
        {
            if (selector(entry) is { } value && value < best)
            {
                best = value;
            }
        }

        return best;
    }

    private static Color SectorColour(TimeSpan? value, TimeSpan best) => value switch
    {
        null => Themes.Current.SurfaceMuted,
        { } time when time == best => Themes.Current.TelePurple,
        { } time when (time - best).TotalSeconds <= SectorGreenThresholdSeconds => Themes.Current.TeleLime,
        _ => Themes.Current.TeleYellow,
    };

    private static Color TyreColour(string compound) => compound.ToUpperInvariant() switch
    {
        "SOFT" => Themes.Current.Live,
        "MEDIUM" => Themes.Current.TeleYellow,
        "HARD" => Themes.Current.TextPrimary,
        "INTERMEDIATE" => Themes.Current.TeleLime,
        "WET" => Themes.Current.TeleCyan,
        _ => Themes.Current.SurfaceMuted,
    };

    private static Color Parse(string hex)
    {
        try
        {
            return Color.FromArgb(hex);
        }
        catch (ArgumentException)
        {
            return Themes.Current.TextSecondary;
        }
    }
}
