using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;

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
    private readonly JolpicaLapTimesClient _lapClient;
    private readonly TimeProvider _timeProvider;
    private ImmutableDictionary<string, DriverLabel>? _labels;

    public RaceDetailViewModel(
        JolpicaRaceDetailClient client,
        JolpicaLapTimesClient lapClient,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(lapClient);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _client = client;
        _lapClient = lapClient;
        _timeProvider = timeProvider;
        Headline = "race";
        Subhead = string.Empty;
        Status = "loading";
        ChartStatus = "lap chart not built";
    }

    /// <summary>Selection, set by whoever navigates here: season and round.</summary>
    public int Season { get; private set; }

    /// <summary>Round within the season.</summary>
    public int Round { get; private set; }

    public ObservableCollection<RaceDetailRow> Classification { get; } = [];

    public ObservableCollection<RaceDetailRow> Qualifying { get; } = [];

    public ObservableCollection<RaceDetailRow> PitStops { get; } = [];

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

    /// <summary>The plotted running order, null until someone asks for it.</summary>
    [ObservableProperty]
    public partial LapChartData? Chart { get; set; }

    /// <summary>Progress of the lap read: twelve paged requests is a wait worth reporting.</summary>
    [ObservableProperty]
    public partial string ChartStatus { get; set; }

    /// <summary>True when there is a chart to draw.</summary>
    public bool HasChart => Chart is { IsEmpty: false };

    partial void OnChartChanged(LapChartData? value) => OnPropertyChanged(nameof(HasChart));

    /// <summary>Sets which race to show; the page calls this before loading.</summary>
    public void Select(int season, int round)
    {
        Season = season;
        Round = round;
    }

    /// <summary>Loads the race once. Safe to call again after a failure.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (Season == 0 || Round == 0)
        {
            Status = "no race selected";
            return;
        }

        IsBusy = true;
        Status = string.Create(CultureInfo.InvariantCulture, $"loading {Season} round {Round}");

        var loaded = await _client.GetAsync(Season, Round, cancellationToken).ConfigureAwait(true);

        switch (loaded)
        {
            case RaceDetail detail:
                Headline = detail.RaceName;
                Subhead = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{detail.Season} · round {detail.Round} · {detail.CircuitName} · {detail.Date:dd MMM yyyy}");

                Fill(Classification, detail.Classification.Select(ToRow));
                Fill(Qualifying, detail.Qualifying.Select(ToQualifyingRow));
                Fill(PitStops, detail.PitStops.Select(ToPitStopRow));

                Status = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{detail.Classification.Length} classified · {Describe(detail.Qualifying.Length, "qualifying")} · {Describe(detail.PitStops.Length, "pit stops")}");
                break;

            case HttpFailure failure:
                Status = $"race unavailable ({failure.StatusCode}): {failure.Reason}";
                break;

            case RateLimited limited:
                Status = $"rate limited, retry in {limited.RetryAfterSeconds}s";
                break;
        }

        IsBusy = false;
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

        IsBusy = true;
        ChartStatus = "lap chart: starting";

        var laps = await _lapClient
            .GetRaceLapsAsync(Season, Round, ReportProgress, cancellationToken)
            .ConfigureAwait(true);

        if (laps is not ImmutableArray<LapTimeRow> rows)
        {
            ChartStatus = laps switch
            {
                HttpFailure failure => $"lap chart unavailable ({failure.StatusCode}): {failure.Reason}",
                RateLimited limited => $"rate limited, retry in {limited.RetryAfterSeconds}s",
                _ => "lap chart not published",
            };
            IsBusy = false;
            return;
        }

        _labels ??= await LoadLabelsAsync(cancellationToken).ConfigureAwait(true);

        var chart = LapChartBuilder.Build(rows, _labels);
        Chart = chart;
        Fill(BestLaps, chart.BestLaps.Select(ToBestLapRow));
        ChartStatus = DescribeChart(chart);
        IsBusy = false;
    }

    private void ReportProgress(int done, int expected) =>
        ChartStatus = string.Create(CultureInfo.InvariantCulture, $"lap chart: page {done} of {expected}");

    private async Task<ImmutableDictionary<string, DriverLabel>> LoadLabelsAsync(CancellationToken cancellationToken)
    {
        var labels = await _lapClient.GetDriverLabelsAsync(Season, cancellationToken).ConfigureAwait(true);

        // A season's codes are a nicety: without them the chart still plots, labelled by first letters of the id.
        return labels is ImmutableDictionary<string, DriverLabel> known
            ? known
            : ImmutableDictionary<string, DriverLabel>.Empty;
    }

    private string DescribeChart(LapChartData chart)
    {
        var laps = string.Create(CultureInfo.InvariantCulture, $"{chart.LapCount} laps");

        return chart.SessionBestSeconds is { } best
            ? string.Create(CultureInfo.InvariantCulture, $"{laps} · fastest {FormatLap(best)}")
            : $"{laps} · no fastest lap published";
    }

    private RaceDetailRow ToBestLapRow(BestLap lap)
    {
        var name = _labels is not null && _labels.TryGetValue(lap.DriverId, out var label)
            ? label.FamilyName
            : lap.DriverId;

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

    private static RaceDetailRow ToPitStopRow(RacePitStopRow row)
    {
        var detail = string.Create(
            CultureInfo.InvariantCulture,
            $"lap {row.Lap} · stop {row.StopNumber}");

        if (row.DurationSeconds is { } seconds)
        {
            detail = string.Create(CultureInfo.InvariantCulture, $"{detail} · {seconds:F1}s");
        }

        return new RaceDetailRow(
            "PIT",
            row.DriverName,
            detail,
            $"{row.DriverName}, {detail}");
    }
}
