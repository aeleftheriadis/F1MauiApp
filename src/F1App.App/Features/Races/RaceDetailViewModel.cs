using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;
using F1App.Visuals;

namespace F1App.Features.Races;

/// <summary>One line of a race's classification, qualifying or pit-stop list.</summary>
public sealed record RaceDetailRow(string Lead, string Name, string Detail, string AccessibleText);

/// <summary>
/// One race in full: classification, qualifying and pit stops, loaded on demand.
/// </summary>
/// <remarks>
/// This is the archive's second level. Bulk-syncing every race's three endpoints would be thousands of
/// requests, so a race is fetched when it is opened and then kept in SQLite.
/// </remarks>
public sealed partial class RaceDetailViewModel : ObservableObject
{
    private readonly JolpicaRaceDetailClient _client;
    private readonly OpenF1RaceDetailSource _openF1;
    private readonly LapChartService _chartService;
    private readonly PositionChartService _positionChartService;
    private readonly RaceConditionsClient _conditions;
    private readonly RaceArchiveDetails _archiveDetails;
    private readonly TimeProvider _timeProvider;
    private long _detailLoad;
    private CancellationTokenSource? _positionCancellation;

    public RaceDetailViewModel(
        JolpicaRaceDetailClient client,
        OpenF1RaceDetailSource openF1,
        LapChartService chartService,
        PositionChartService positionChartService,
        RaceConditionsClient conditions,
        TimeProvider timeProvider,
        RaceArchiveDetails? archiveDetails = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(openF1);
        ArgumentNullException.ThrowIfNull(chartService);
        ArgumentNullException.ThrowIfNull(positionChartService);
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _client = client;
        _openF1 = openF1;
        _chartService = chartService;
        _positionChartService = positionChartService;
        _conditions = conditions;
        _timeProvider = timeProvider;
        _archiveDetails = archiveDetails ?? RaceArchiveDetails.Empty;
        Headline = "race";
        Subhead = string.Empty;
        Status = "loading";
        ChartStatus = "lap chart not built";
        PositionChartStatus = "position changes not loaded";
        PositionChartLegend = string.Empty;
        PitStopNote = string.Empty;
        Weather = string.Empty;
    }

    /// <summary>Selection, set by whoever navigates here: season and round.</summary>
    public int Season { get; private set; }

    /// <summary>Round within the season.</summary>
    public int Round { get; private set; }

    public ObservableCollection<RaceDetailRow> Classification { get; } = [];

    public ObservableCollection<RaceDetailRow> Qualifying { get; } = [];

    public ObservableCollection<RaceDetailRow> PitStops { get; } = [];

    /// <summary>Conditions the race was run in, or the reason there are none.</summary>
    [ObservableProperty]
    public partial string Weather { get; set; }

    /// <summary>The date the race was held, which is how a venue is resolved: no Jolpica circuit id is kept.</summary>
    [ObservableProperty]
    public partial DateOnly RaceDate { get; set; }

    private DateOnly? _expectedDate;
    private string? _raceName;
    private string? _circuitName;

    /// <summary>The pit-stop board: quickest stop first, unmeasured stops last.</summary>
    [ObservableProperty]
    public partial string PitStopNote { get; set; }

    /// <summary>Each driver's fastest lap, fastest first, once the chart has been built.</summary>
    public ObservableCollection<RaceDetailRow> BestLaps { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBuildChart))]
    public partial bool IsBuildingChart { get; private set; }

    private long _chartLoad;

    public bool CanBuildChart => !IsBuildingChart;

    /// <summary>The plotted running order, null until someone asks for it.</summary>
    [ObservableProperty]
    public partial LapChartData? Chart { get; set; }

    /// <summary>Progress of the lap read: twelve paged requests is a wait worth reporting.</summary>
    [ObservableProperty]
    public partial string ChartStatus { get; set; }

    /// <summary>True when the visible detail came from the bundled F1DB asset rather than a provider.</summary>
    public bool IsBundledDetail { get; private set; }

    /// <summary>True when there is a chart to draw.</summary>
    public bool HasChart => Chart is { IsEmpty: false };

    partial void OnChartChanged(LapChartData? value) => OnPropertyChanged(nameof(HasChart));

    /// <summary>The plotted position changes over race time, null until someone asks for it.</summary>
    [ObservableProperty]
    public partial PositionChartData? PositionChart { get; set; }

    /// <summary>Progress, loaded summary or unavailable reason for the position-changes section.</summary>
    [ObservableProperty]
    public partial string PositionChartStatus { get; set; }

    /// <summary>Accessible legend rows: one per driver with line style, final place and covered race time.</summary>
    [ObservableProperty]
    public partial string PositionChartLegend { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBuildPositionChart))]
    public partial bool IsBuildingPositionChart { get; private set; }

    private long _positionLoad;

    public bool CanBuildPositionChart => !IsBuildingPositionChart;

    /// <summary>True when there is a position chart to draw.</summary>
    public bool HasPositionChart => PositionChart is { IsEmpty: false };

    partial void OnPositionChartChanged(PositionChartData? value) => OnPropertyChanged(nameof(HasPositionChart));

    /// <summary>Sets which race to show; the page calls this before loading.</summary>
    public void Select(
        int season,
        int round,
        DateOnly? expectedDate = null,
        string? raceName = null,
        string? circuitName = null)
    {
        ++_detailLoad;
        ++_chartLoad;
        ++_positionLoad;
        _positionCancellation?.Cancel();
        _positionCancellation = null;
        Chart = null;
        ChartStatus = "lap chart not built";
        PositionChart = null;
        PositionChartLegend = string.Empty;
        PositionChartStatus = "position changes not loaded";
        BestLaps.Clear();
        IsBuildingChart = false;
        IsBuildingPositionChart = false;
        Season = season;
        Round = round;
        RaceDate = default;
        _expectedDate = expectedDate;
        _raceName = raceName;
        _circuitName = circuitName;
    }

    /// <summary>Loads the race once. Safe to call again after a failure.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (Season == 0 || Round == 0)
        {
            Status = "no race selected";
            return;
        }

        var load = ++_detailLoad;
        var season = Season;
        var round = Round;
        Classification.Clear();
        Qualifying.Clear();
        PitStops.Clear();
        RaceDate = default;
        Headline = "race";
        Subhead = string.Empty;
        PitStopNote = string.Empty;
        Weather = string.Empty;
        IsBundledDetail = false;
        IsBusy = true;
        Status = string.Create(CultureInfo.InvariantCulture, $"loading {season} round {round}");

        try
        {
            DateTimeOffset? fetchedAt = null;
            RaceDetail? local = null;
            RaceDetail? bundled;
            if (_archiveDetails.Find(season, _expectedDate, round) is { } offline)
            {
                bundled = offline;
            }
            else
            {
                bundled = null;
                local = _expectedDate is { } expected && _raceName is { Length: > 0 } raceName
                    ? await _openF1.TryCachedAsync(
                        season,
                        round,
                        expected,
                        raceName,
                        _circuitName ?? string.Empty,
                        cancellationToken).ConfigureAwait(true)
                    : null;
                if (load != _detailLoad)
                {
                    return;
                }
            }

            RaceDetail detail;
            if (bundled is not null)
            {
                detail = bundled;
            }
            else if (local is not null)
            {
                detail = local;
            }
            else
            {
                var loaded = await _client.GetAsync(season, round, at => fetchedAt = at, cancellationToken).ConfigureAwait(true);
                if (load != _detailLoad)
                {
                    return;
                }

                if (loaded is not RaceDetail remote)
                {
                    Status = loaded is NothingPublished or HttpFailure or RateLimited
                        ? FetchStatus.Describe(loaded, "race") : "race unavailable";
                    return;
                }

                if (_expectedDate is { } expectedDate && remote.Date != expectedDate)
                {
                    Status = "race detail did not match the selected event";
                    return;
                }

                detail = remote;
            }

            IsBundledDetail = detail.Source.StartsWith("F1DB", StringComparison.Ordinal);
            Headline = detail.RaceName;
            RaceDate = detail.Date;
            Subhead = string.Create(CultureInfo.InvariantCulture,
                $"{detail.Season} · round {detail.Round} · {detail.CircuitName} · {detail.Date:dd MMM yyyy}");
            Fill(Classification, detail.Classification.Select(ToRow));
            Fill(Qualifying, detail.Qualifying.Select(ToQualifyingRow));
            var board = PitStopBoard.Order(detail.PitStops, out var fastest);
            Fill(PitStops, board.Select(row => ToPitStopRow(row, fastest)));
            PitStopNote = detail.PitStopsUnavailable ? "pit stops unavailable" : DescribePitStops(board, fastest);
            var qualifying = detail.QualifyingUnavailable ? "qualifying unavailable" : Describe(detail.Qualifying.Length, "qualifying");
            var stops = detail.PitStopsUnavailable ? "pit stops unavailable" : Describe(detail.PitStops.Length, "pit stops");
            Status = string.Create(CultureInfo.InvariantCulture, $"{detail.Classification.Length} classified · {qualifying} · {stops}")
                + (detail.Source == "Jolpica"
                    ? FetchStatus.DescribeJolpicaAge(fetchedAt, _timeProvider.GetUtcNow())
                    : $" · {detail.Source}");

            if (detail.Source != "Jolpica")
            {
                Weather = detail.Source.StartsWith("F1DB", StringComparison.Ordinal)
                    ? "weather is not part of the bundled F1DB detail"
                    : "weather is not part of the cached OpenF1 classification";
                return;
            }

            IsBusy = false;
            Weather = "reading conditions";
            var conditions = await _conditions.GetAsync(season, detail.Date, cancellationToken).ConfigureAwait(true);
            if (load == _detailLoad)
            {
                Weather = conditions switch
                {
                    RaceConditions read => read.Summary,
                    HttpFailure failure when OpenF1Access.IsSessionRestriction(failure) =>
                        "weather unavailable: OpenF1 restricts anonymous access while a session is live",
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(conditions, "weather"),
                    _ => "weather unavailable",
                };
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _detailLoad)
            {
                if (Classification.Count == 0)
                {
                    Status = $"race unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
                }
                else
                {
                    Weather = "weather unavailable";
                }
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "race detail");
        }
        finally
        {
            if (load == _detailLoad)
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>
    /// Reads the race's lap timings and builds the running order. Twelve paged requests, so this is a deliberate
    /// action rather than something the screen does on appear; a second call after success does nothing.
    /// </summary>
    public async Task BuildLapChartAsync(CancellationToken cancellationToken)
    {
        if (Season == 0 || Round == 0)
        {
            ChartStatus = "no race selected";
            return;
        }

        if (Chart is { IsEmpty: false })
        {
            ChartStatus = DescribeChart(Chart);
            return;
        }

        if (IsBuildingChart)
        {
            return;
        }

        var load = ++_chartLoad;
        IsBuildingChart = true;
        ChartStatus = "lap chart: starting";

        try
        {
            var fromCache = false;
            var chart = await _chartService.GetAsync(Season, Round, (done, expected) =>
            {
                if (load == _chartLoad)
                {
                    ChartStatus = string.Create(CultureInfo.InvariantCulture, $"lap chart: page {done} of {expected}");
                }
            }, cached => fromCache = cached, cancellationToken).ConfigureAwait(true);
            if (load != _chartLoad)
            {
                return;
            }

            if (chart is not LapChartData data)
            {
                ChartStatus = chart switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(chart, "lap chart"),
                    _ => "lap chart unavailable",
                };
                return;
            }

            Chart = data;
            Fill(BestLaps, data.BestLaps.Select(ToBestLapRow));
            ChartStatus = fromCache ? $"{DescribeChart(data)} · cached" : DescribeChart(data);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _chartLoad)
            {
                ChartStatus = $"lap chart unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "lap chart");
        }
        finally
        {
            if (load == _chartLoad)
            {
                IsBuildingChart = false;
            }
        }
    }

    private string DescribeChart(LapChartData chart)
    {
        var laps = string.Create(CultureInfo.InvariantCulture, $"{chart.LapCount} laps");

        return chart.SessionBestSeconds is { } best
            ? string.Create(CultureInfo.InvariantCulture, $"{laps} · fastest {FormatLap(best)}")
            : $"{laps} · no fastest lap published";
    }

    /// <summary>
    /// Reads the race's OpenF1 position samples and builds the position-changes chart on demand. The date resolves the
    /// OpenF1 race session; pre-2023 races, restricted or empty responses report why there is no chart.
    /// </summary>
    public async Task BuildPositionChartAsync(CancellationToken cancellationToken)
    {
        if (Season == 0 || Round == 0)
        {
            PositionChartStatus = "no race selected";
            return;
        }

        if (PositionChart is { IsEmpty: false })
        {
            PositionChartStatus = DescribePositionChart(PositionChart);
            return;
        }

        if (IsBuildingPositionChart)
        {
            return;
        }

        if (RaceDate == default)
        {
            PositionChartStatus = "position changes unavailable: race date is not loaded";
            return;
        }

        var load = ++_positionLoad;
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _positionCancellation = cancellation;
        IsBuildingPositionChart = true;
        PositionChartStatus = "position changes: reading OpenF1 positions";

        try
        {
            var chart = await _positionChartService
                .GetAsync(Season, RaceDate, cancellation.Token)
                .ConfigureAwait(true);

            if (load != _positionLoad)
            {
                return;
            }

            if (chart is not PositionChartData data)
            {
                PositionChartStatus = DescribePositionUnavailable(chart);
                return;
            }

            PositionChart = data;
            PositionChartLegend = PositionChartRenderer.DescribeLegend(data);
            PositionChartStatus = DescribePositionChart(data);
        }
        catch (OperationCanceledException) when (load != _positionLoad)
        {
            return;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _positionLoad)
            {
                PositionChartStatus = $"position changes unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "position changes");
        }
        finally
        {
            cancellation.Dispose();
            if (load == _positionLoad)
            {
                IsBuildingPositionChart = false;
                _positionCancellation = null;
            }
        }
    }

    private static string DescribePositionUnavailable(FetchResult<PositionChartData> result) => result switch
    {
        HttpFailure failure when OpenF1Access.IsSessionRestriction(failure) => OpenF1Access.RestrictedDuringSession,
        NothingPublished missing => missing.Reason,
        HttpFailure => FetchStatus.Describe(result, "position changes"),
        RateLimited => $"position changes unavailable: {FetchStatus.Describe(result, "position changes")}",
        _ => "position changes unavailable",
    };

    private static string DescribePositionChart(PositionChartData chart) => string.Create(
        CultureInfo.InvariantCulture,
        $"position changes: {chart.Traces.Length} drivers · {chart.SampleCount} samples · race time {PositionChartRenderer.FormatRaceTime(0)}–{PositionChartRenderer.FormatRaceTime(chart.DurationSeconds)} · OpenF1 2023+");

    private RaceDetailRow ToBestLapRow(BestLap lap)
    {
        var name = lap.Name;
        var gap = lap.GapToBest <= 0 ? "—" : string.Create(CultureInfo.InvariantCulture, $"+{lap.GapToBest:F3}");

        return new RaceDetailRow(
            gap,
            name,
            string.Create(CultureInfo.InvariantCulture, $"lap {lap.Lap} · {FormatLap(lap.Seconds)}"),
            string.Create(CultureInfo.InvariantCulture,
                $"{name}, lap {lap.Lap}, {FormatLap(lap.Seconds)}, {gap} behind the fastest"));
    }

    /// <summary>Formats seconds the way a timing screen does: m:ss.mmm.</summary>
    private static string FormatLap(double seconds)
    {
        var minutes = (int)(seconds / 60);
        var rest = seconds - (minutes * 60);

        return string.Create(CultureInfo.InvariantCulture, $"{minutes}:{rest:00.000}");
    }

    /// <summary>"12 rows" or "not published" - an empty section is a gap in the source, not an empty race.</summary>
    private static string Describe(int count, string what) =>
        count == 0 ? $"{what} not published" : string.Create(CultureInfo.InvariantCulture, $"{count} {what}");

    private static void Fill(ObservableCollection<RaceDetailRow> target, IEnumerable<RaceDetailRow> rows)
    {
        target.Clear();

        foreach (var row in rows)
        {
            target.Add(row);
        }
    }

    private static RaceDetailRow ToRow(RaceClassificationRow row)
    {
        var detail = string.Create(
            CultureInfo.InvariantCulture,
            $"{row.Constructor} · {row.Status} · {row.Laps} laps");

        if (row.Points > 0)
        {
            detail = string.Create(
                CultureInfo.InvariantCulture,
                $"{detail} · {row.Points:0.#} pts");
        }

        return new RaceDetailRow(
            row.Position,
            row.DriverName,
            detail,
            $"{row.Position}. {row.DriverName}, {detail}");
    }

    private static RaceDetailRow ToQualifyingRow(RaceQualifyingRow row)
    {
        var times = string.Join(
            " · ",
            new[] { ("Q1", row.Q1), ("Q2", row.Q2), ("Q3", row.Q3) }
                .Where(static part => !string.IsNullOrWhiteSpace(part.Item2))
                .Select(static part => $"{part.Item1} {part.Item2}"));

        return new RaceDetailRow(
            row.Position,
            row.DriverName,
            times.Length == 0 ? "no time set" : times,
            $"{row.Position}. {row.DriverName}, {times}");
    }

    private static RaceDetailRow ToPitStopRow(RacePitStopRow row, double? fastest)
    {
        var detail = string.Create(
            CultureInfo.InvariantCulture,
            $"lap {row.Lap} · stop {row.StopNumber}");

        var lead = row.DurationSeconds is { } seconds
            ? string.Create(CultureInfo.InvariantCulture, $"{seconds:F1}s")
            : "—";

        // A tie is not "the" fastest stop, so the label is only given to the single quickest when it is unique.
        var isFastest = fastest is { } best
                        && row.DurationSeconds is { } own
                        && own == best;

        if (isFastest)
        {
            detail = $"fastest · {detail}";
        }

        return new RaceDetailRow(
            lead,
            row.DriverName,
            detail,
            $"{row.DriverName}, {detail}, {lead}");
    }

    /// <summary>One line above the board: the quickest stop, or why there are no times.</summary>
    private static string DescribePitStops(ImmutableArray<RacePitStopRow> rows, double? fastest)
    {
        if (rows.IsDefaultOrEmpty)
        {
            // Measured 2026-11-28: the archive holds no pit stops at all before 2011 (sampled 1950-2010, every decade),
            // and every stop from 2011 onwards carries a duration. An empty list is an era statement, not a gap in one
            // race, so it says which era.
            return "no pit stops published - the archive's pit-stop data begins in 2011";
        }

        if (fastest is { } best)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"quickest pit-lane stop {best:F1}s · {rows.Length} stops");
        }

        // Kept as a guard even though the audit found no season shaped like this: if the provider ever publishes stops
        // without times, a column of dashes needs a sentence beside it.
        return string.Create(CultureInfo.InvariantCulture, $"{rows.Length} stops · durations not published");
    }
}
