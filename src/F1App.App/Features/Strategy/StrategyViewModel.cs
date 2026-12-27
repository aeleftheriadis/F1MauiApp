using System.Collections.Immutable;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Strategy;
using F1App.Theme;

namespace F1App.Features.Strategy;

/// <summary>One stint, sized and coloured for the strip.</summary>
public sealed record StintBlock(string Compound, double Width, Color Colour, string Label, string Description);

/// <summary>One driver's row on the strategy board.</summary>
public sealed record StrategyRow(string Code, IReadOnlyList<StintBlock> Blocks, string Summary, string AccessibleText);

/// <summary>Tyre strategy for a chosen session.</summary>
public sealed partial class StrategyViewModel : ObservableObject
{
    /// <summary>Width the strip column is given by the page; the lap scale is derived from it.</summary>
    /// <remarks>
    /// A fixed 5 dp per lap used 42 % of the column on a 31-lap session and pushed the last stints of a long race past
    /// the column edge, where a horizontal stack clips them. Scale is computed per session instead: the longest stint
    /// run fills the column, so a lap is as wide as the screen allows.
    /// </remarks>
    private double _stripWidth = 320d;
    private ImmutableArray<DriverStrategy> _drivers = [];
    private int _lastLongest;

    private readonly RaceSelectionService _selection;
    private readonly OpenF1StrategyLoader _strategyLoader;
    private readonly TimeProvider _timeProvider;
    private WeekendSchedule? _schedule;
    private SessionSlot? _loadedSlot;
    private string _stintSummary = string.Empty;
    private long _selectionLoad;
    private long _appliedRevision;

    public StrategyViewModel(RaceSelectionService selection, OpenF1StrategyLoader strategyLoader, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(strategyLoader);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _selection = selection;
        _strategyLoader = strategyLoader;
        _timeProvider = timeProvider;
        _selection.Changed += (_, _) => ApplySelection();

        Headline = "strategy";
        Status = "select a race";
    }

    /// <summary>Session labels for the picker.</summary>
    public ObservableCollection<string> SessionNames { get; } = [];

    /// <summary>One row per driver, in code order.</summary>
    public ObservableCollection<StrategyRow> Rows { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LapAxisMid))]
    [NotifyPropertyChangedFor(nameof(LapAxisEnd))]
    public partial int LapCount { get; set; }

    public string LapAxisMid => LapCount <= 1 ? string.Empty : (LapCount / 2).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public string LapAxisEnd => LapCount <= 1 ? string.Empty : $"Lap {LapCount}";

    /// <summary>Loads the selected race's timetable and returns the index to select.</summary>
    public async Task<int> EnsureScheduleAsync(CancellationToken cancellationToken)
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

        if (_schedule is null)
        {
            return -1;
        }

        return 0;
    }

    private void ApplySelection()
    {
        var snapshot = _selection.Current;
        if (snapshot is null || snapshot.Revision == _appliedRevision)
        {
            return;
        }

        _appliedRevision = snapshot.Revision;
        _selectionLoad++;
        _schedule = snapshot.Schedule;
        SessionNames.Clear();
        Rows.Clear();
        LapCount = 0;
        _loadedSlot = null;
        IsBusy = snapshot.IsResolvingSchedule;

        if (_schedule is null)
        {
            Headline = snapshot.Title;
            Status = snapshot.Problem ?? "loading timetable for this race";
            return;
        }

        Headline = snapshot.Title;
        foreach (var slot in _schedule.Sessions)
        {
            SessionNames.Add(slot.Name);
        }

        Status = "pick a session";
    }

    /// <summary>Loads the strategy of the session at <paramref name="index"/>.</summary>
    public async Task SelectAsync(int index, CancellationToken cancellationToken)
    {
        if (_schedule is null || index < 0 || index >= _schedule.Sessions.Length)
        {
            return;
        }

        var slot = _schedule.Sessions[index];
        var load = ++_selectionLoad;
        if (slot != _loadedSlot)
        {
            Rows.Clear();
            LapCount = 0;
            _drivers = [];
            _stintSummary = string.Empty;
        }

        _loadedSlot = slot;
        IsBusy = true;

        try
        {
            if (slot.SessionKey is not { } sessionKey)
            {
                Status = $"no stint data for {slot.Name} ({slot.Source}) · {TimetableNotice.TimingsOnly}";
                return;
            }

            Status = Rows.Count == 0 ? $"loading {slot.Name}" : $"loading {slot.Name} · {_stintSummary}";
            var loaded = await _strategyLoader
                .LoadAsync(sessionKey, slot.Name, cancellationToken)
                .ConfigureAwait(true);
            if (load != _selectionLoad)
            {
                return;
            }

            if (loaded is not StrategyTimeline timeline)
            {
                var problem = loaded switch
                {
                    HttpFailure failure when OpenF1Access.IsSessionRestriction(failure) => OpenF1Access.RestrictedDuringSession,
                    NothingPublished or HttpFailure { StatusCode: 404 } when slot.Start > _timeProvider.GetUtcNow() =>
                        "no stint data published for this session yet",
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "strategy"),
                    _ => "strategy unavailable",
                };
                Status = Rows.Count == 0 ? problem : $"showing previous stints · {problem} · {_stintSummary}";
                return;
            }

            _lastLongest = timeline.Drivers.Length == 0
                ? 1
                : timeline.Drivers.Max(static driver => driver.Stints.Sum(
                    static stint => Math.Max(1, stint.LapEnd - stint.LapStart + 1)));
            _drivers = timeline.Drivers;
            RebuildRows();

            LapCount = timeline.LastLap;
            _stintSummary = $"{timeline.Drivers.Length} drivers · {timeline.LastLap} laps";
            Status = _stintSummary;
        }
        finally
        {
            if (load == _selectionLoad)
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>Pirelli's compound colours, so the strip reads the way a fan expects.</summary>
    /// <summary>dp per lap: the strip column divided by the longest row, so the widest strip fits exactly.</summary>
    private double _pixelsPerLap = 5d;

    /// <summary>
    /// Tells the board how wide its strip column is; the scale is recomputed on the next read.
    /// </summary>
    /// <param name="width">Width of the strip column in dp.</param>
    /// <remarks>
    /// A fixed 5 dp per lap used 42 % of the column on a 31-lap session, and pushed the closing stints of a long race
    /// past the column edge, where a horizontal stack clips them without a word. Derived from the width instead, a lap
    /// is as wide as the screen allows and the whole race always fits.
    /// </remarks>
    public void SetStripWidth(double width)
    {
        if (width <= 0 || Math.Abs(width - _stripWidth) < 8)
        {
            return;
        }

        _stripWidth = width;
        if (_drivers.Length > 0)
        {
            RebuildRows();
        }
    }

    private void RebuildRows()
    {
        _pixelsPerLap = Math.Clamp(_stripWidth / Math.Max(1, _lastLongest), 1d, 64d);
        Rows.Clear();
        foreach (var driver in _drivers)
        {
            Rows.Add(ToRow(driver));
        }
    }

    internal static Color CompoundColour(string compound) => compound.ToUpperInvariant() switch
    {
        "SOFT" => Color.FromArgb("#EF4444"),
        "MEDIUM" => Color.FromArgb("#FBBF24"),
        "HARD" => Themes.Current.TyreHard,
        "INTERMEDIATE" => Color.FromArgb("#22C55E"),
        "WET" => Color.FromArgb("#3B82F6"),
        _ => Themes.Current.TyreUnknown,
    };

    private StrategyRow ToRow(DriverStrategy driver)
    {
        var blocks = new List<StintBlock>(driver.Stints.Length);
        var summary = new List<string>(driver.Stints.Length);

        foreach (var stint in driver.Stints)
        {
            var laps = Math.Max(1, stint.LapEnd - stint.LapStart + 1);
            blocks.Add(new StintBlock(
                stint.Compound,
                laps * _pixelsPerLap,
                CompoundColour(stint.Compound),
                stint.Compound.Length > 0 ? stint.Compound[..1] : "?",
                $"{stint.Compound}, laps {stint.LapStart} to {stint.LapEnd}"));
            summary.Add($"{stint.Compound} {stint.LapStart}-{stint.LapEnd}");
        }

        return new StrategyRow(
            driver.Code,
            blocks,
            string.Join(" · ", summary),
            $"{driver.Code}: {string.Join(", then ", summary)}");
    }
}
