using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Theme;

namespace F1App.Features.Archive;

/// <summary>One race of the vault, pre-formatted for the list.</summary>
public sealed record ArchiveRaceRow(
    int SeasonNumber,
    int RoundNumber,
    string Season,
    string Round,
    string RaceName,
    string Circuit,
    string Date,
    string Winner,
    string Detail,
    string AccessibleText,
    DateOnly RaceDate,
    bool IsSeeded,
    string? FlagUrl = null);

/// <summary>One line of the record book. Section titles carry <see cref="IsSection"/>.</summary>
public sealed record RecordRow(string Rank, string Name, string Numbers, string AccessibleText, bool IsSection);

/// <summary>
/// The archive: every world-championship race since 1950, searchable, with the all-time record book
/// computed from the same cached rows.
/// </summary>
/// <remarks>
/// Opening the screen renders the bundled index and any newer SQLite rows before checking for updates.
/// If the index is unavailable, the existing SQLite-only path still works.
/// </remarks>
public sealed partial class ArchiveViewModel : ObservableObject
{
    private readonly RaceVaultService _service;
    private readonly SeasonRecordsBackfill? _backfill;
    private readonly TimeProvider _timeProvider;
    private IReadOnlyList<ArchivedRace> _all = [];
    private bool _hasReadVault;
    private Progress<VaultSyncProgress>? _progress;

    public ArchiveViewModel(RaceVaultService service, SeasonRecordsBackfill? backfill, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _service = service;
        _backfill = backfill;
        _timeProvider = timeProvider;
        Status = string.Empty;
        DownloadCommand = new Command(async () => await LoadAsync(CancellationToken.None));
        BackfillCommand = new Command(async () => await BackfillAsync());
        ShowRaces = true;
        Decades.Add("ALL");
        DecadeIndex = 0;
    }

    /// <summary>Races that pass the current search and decade filter, newest first.</summary>
    public ObservableCollection<ArchiveRaceRow> Races { get; } = [];

    /// <summary>The record book: section titles and win tables, one scroll.</summary>
    public ObservableCollection<RecordRow> Records { get; } = [];

    /// <summary>Driver totals under the current-points rule, built from cached classifications only.</summary>
    public ObservableCollection<RecordRow> NormalisedRecords { get; } = [];

    /// <summary>Starts the archive download, for the empty state's button.</summary>
    public Command DownloadCommand { get; }

    /// <summary>Fills in the classifications behind the podium and fastest-lap tables.</summary>
    public Command BackfillCommand { get; }

    /// <summary>
    /// How much of the sport the classification-based records cover, e.g. "24 of 77 seasons".
    /// </summary>
    /// <remarks>
    /// Those two tables are computed from season results, which are cached per season only once something opens it.
    /// A reader who has looked at two races has records over two seasons, and a ranked table that does not say so
    /// reads as if it covered the whole sport.
    /// </remarks>
    [ObservableProperty]
    public partial string CoverageCaption { get; set; } = string.Empty;

    /// <summary>True when there are vault seasons whose classifications are not stored.</summary>
    [ObservableProperty]
    public partial bool HasMissingClassifications { get; set; }

    /// <summary>True when the record book shows normalised points instead of the official tables.</summary>
    [ObservableProperty]
    public partial bool IsNormalisedPoints { get; set; }

    /// <summary>The current-points rule and coverage limit shown with the normalised view.</summary>
    public string NormalisedRuleCaption => NormalisedPoints.RuleDescription;

    /// <summary>
    /// Which seasons and races the normalised totals cover, or the explicit unavailable reason.
    /// </summary>
    [ObservableProperty]
    public partial string NormalisedCoverageCaption { get; set; } = "normalised points unavailable until the archive is read";

    /// <summary>True while the classification backfill runs.</summary>
    [ObservableProperty]
    public partial bool IsBackfilling { get; set; }

    /// <summary>"season 2019 of 53 · 12 400 rows so far", while the backfill runs.</summary>
    [ObservableProperty]
    public partial string BackfillCaption { get; set; } = string.Empty;

    /// <summary>Decade filter: "ALL" plus one entry per decade the vault holds.</summary>
    public ObservableCollection<string> Decades { get; } = [];

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int DecadeIndex { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial string SeedCredit { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SyncTitle { get; set; } = "Downloading the archive";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool ShowRaces { get; set; }

    /// <summary>Heading over the empty list.</summary>
    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = string.Empty;

    /// <summary>Explains a confirmed empty vault or filters that excluded all its races.</summary>
    [ObservableProperty]
    public partial string EmptyMessage { get; set; } = string.Empty;

    /// <summary>True while the archive itself is downloading, as distinct from a search or a pull-to-refresh.</summary>
    [ObservableProperty]
    public partial bool IsSyncing { get; set; }

    /// <summary>Seasons downloaded so far as a 0..1 fraction, for the progress bar.</summary>
    [ObservableProperty]
    public partial double SyncFraction { get; set; }

    /// <summary>"4 of 77 seasons · 28 races so far".</summary>
    [ObservableProperty]
    public partial string SyncCaption { get; set; } = string.Empty;

    /// <summary>True when the read confirmed an empty vault and no download is running.</summary>
    [ObservableProperty]
    public partial bool CanDownload { get; set; }

    /// <summary>"On this day" line, empty when no race in the vault shares today's date.</summary>
    [ObservableProperty]
    public partial string OnThisDay { get; set; } = string.Empty;

    /// <summary>Loads the vault from the cache, then syncs in the background when seasons are missing.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        // The page, the empty state's button and pull-to-refresh all land here; one download at a time.
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;

        try
        {
            if (!_hasReadVault)
            {
                Status = "Reading the archive…";
            }

            _progress = new Progress<VaultSyncProgress>(p =>
            {
                SyncFraction = p.SeasonsTotal > 0 ? (double)p.SeasonsDone / p.SeasonsTotal : 0;
                SyncCaption = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{p.SeasonsDone} of {p.SeasonsTotal} seasons · {p.Races} races so far");
                RefreshEmptyState();
            });

            var snapshot = await _service.LoadAsync(cancellationToken).ConfigureAwait(true);
            Render(snapshot);

            if (await _service.NeedsSyncAsync(cancellationToken).ConfigureAwait(true))
            {
                IsSyncing = true;
                IsBusy = true;
                RefreshEmptyState();

                var problem = await _service.SyncAsync(_progress, cancellationToken).ConfigureAwait(true);

                var refreshed = await _service.LoadAsync(cancellationToken).ConfigureAwait(true);
                Render(refreshed);
                Status = problem ?? $"{Races.Count} races · records computed from the archive";
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Status = $"archive unreachable: {exception.GetType().Name}";
        }
        finally
        {
            IsSyncing = false;
            IsBusy = false;
            RefreshEmptyState();
        }
    }

    private void RefreshEmptyState()
    {
        if (!_hasReadVault)
        {
            return;
        }

        CanDownload = _all.Count == 0 && !IsSyncing;

        if (_all.Count == 0 && IsSyncing)
        {
            // The panel above the list says exactly this; repeating it in the empty state read as two messages.
            // Only the download's own emptiness stands down — a search that matches nothing still says so.
            EmptyTitle = string.Empty;
            EmptyMessage = string.Empty;
        }
        else if (_all.Count == 0)
        {
            EmptyTitle = "The archive is empty";
            EmptyMessage = "Every championship race since 1950 is downloaded once, then kept on this device. "
                + "It takes about ten minutes the first time.";
        }
        else
        {
            EmptyTitle = "No races match";
            EmptyMessage = "Try another search, or a different decade.";
        }
    }

    /// <summary>States how much of the sport the two classification-based tables cover, and whether more is reachable.</summary>
    private void UpdateCoverage(VaultRecords records)
    {
        var total = records.Seasons;
        var covered = records.ClassifiedSeasons;

        CoverageCaption = total == 0
            ? string.Empty
            : string.Create(CultureInfo.InvariantCulture, $"classifications cover {covered} of {total} seasons");
        HasMissingClassifications = _backfill is not null && covered < total;
    }

    /// <summary>
    /// Rebuilds the normalised totals from the snapshot's cached rows only; the official record book stays untouched.
    /// </summary>
    private void RenderNormalised(RaceVaultSnapshot snapshot)
    {
        var table = NormalisedPoints.Build(snapshot.Races, snapshot.Classifications);

        NormalisedRecords.Clear();
        var rank = 1;

        for (var index = 0; index < table.Rows.Length; index++)
        {
            var row = table.Rows[index];

            // Equal points share a rank: the sort key below is deterministic, not a championship tie-break.
            if (index > 0 && row.Points < table.Rows[index - 1].Points)
            {
                rank = index + 1;
            }

            var numbers = string.Create(
                CultureInfo.InvariantCulture,
                $"{row.Points} pts · {SeasonSummary.Count(row.ClassifiedFinishes, "classified finish", "classified finishes")}");

            NormalisedRecords.Add(new RecordRow(
                string.Create(CultureInfo.InvariantCulture, $"{rank}"),
                row.DriverName,
                numbers,
                $"{row.DriverName}: {row.Points} normalised points from "
                    + $"{SeasonSummary.Count(row.ClassifiedFinishes, "classified finish", "classified finishes")}. Not official.",
                IsSection: false));
        }

        NormalisedCoverageCaption = DescribeNormalisedCoverage(table);
    }

    private static string DescribeNormalisedCoverage(NormalisedPointsTable table)
    {
        if (!table.IsAvailable)
        {
            return table.TotalRaces == 0
                ? "normalised points unavailable: no archived races loaded"
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"normalised points unavailable: no cached Grand Prix classifications · 0 of {table.TotalSeasons} seasons covered");
        }

        var coverage = string.Create(
            CultureInfo.InvariantCulture,
            $"covers {table.CoveredSeasons} of {table.TotalSeasons} seasons · {table.CoveredRaces} of {table.TotalRaces} races");

        return table.MissingSeasons == 0 && table.MissingRaces == 0
            ? coverage
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{coverage} · {SeasonSummary.Count(table.MissingSeasons, "season")} and "
                    + $"{SeasonSummary.Count(table.MissingRaces, "race")} have no cached classification");
    }

    /// <summary>
    /// Fetches the missing classifications, one season at a time, saying what it is doing.
    /// </summary>
    /// <remarks>
    /// Explicit rather than automatic: the full pass is 303 pages, about 38 minutes at the shared gate, and that is not
    /// a wait a screen may impose on its own. Resumable, so stopping halfway keeps every season that landed.
    /// </remarks>
    private async Task BackfillAsync()
    {
        if (_backfill is null || IsBackfilling)
        {
            return;
        }

        IsBackfilling = true;
        BackfillCaption = "finding the missing seasons";

        try
        {
            var progress = new Progress<VaultSyncProgress>(p => BackfillCaption = string.Create(
                CultureInfo.InvariantCulture,
                $"season {p.SeasonsDone} of {p.SeasonsTotal} · {p.Races} rows so far"));

            var problem = await _backfill.BackfillAsync(progress, CancellationToken.None).ConfigureAwait(true);
            var refreshed = await _service.LoadAsync(CancellationToken.None).ConfigureAwait(true);
            Render(refreshed);
            BackfillCaption = problem ?? CoverageCaption;
            Status = problem ?? CoverageCaption;
        }
        finally
        {
            IsBackfilling = false;
        }
    }

    partial void OnSearchTextChanged(string value) => Filter();

    partial void OnDecadeIndexChanged(int value) => Filter();

    private void Render(RaceVaultSnapshot snapshot)
    {
        _all = snapshot.Races;
        _hasReadVault = true;
        SeedCredit = snapshot.SeedThrough is { } through
            ? $"F1DB {snapshot.SeedVersion} · CC BY 4.0\nAdapted race index · through {Dates.Day(through)}"
            : string.Empty;
        SyncTitle = snapshot.SeedVersion is null ? "Downloading the archive" : "Checking for newer races";
        RebuildDecades();
        Filter();

        Records.Clear();
        Records.Add(new RecordRow(string.Empty, "ALL-TIME WINS · DRIVERS", string.Empty, "driver wins", IsSection: true));
        AddRecords(Records, snapshot.Records.DriverWins);
        Records.Add(new RecordRow(string.Empty, "ALL-TIME WINS · CONSTRUCTORS", string.Empty, "constructor wins", IsSection: true));
        AddRecords(Records, snapshot.Records.ConstructorWins);

        // Not "all time": Jolpica publishes no qualifying before 1994, so the section says where its data starts
        // rather than letting a reader assume the table covers the whole sport.
        if (!snapshot.Records.PoleRecords.IsEmpty)
        {
            Records.Add(new RecordRow(
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"MOST POLES · DRIVERS · SINCE {snapshot.Records.PolesSince}"),
                string.Empty,
                "pole positions",
                IsSection: true));
            AddPoles(Records, snapshot.Records.PoleRecords);
        }

        // Podiums and fastest laps cover only the seasons whose classifications are synced — and those are whichever
        // seasons someone opened, not a contiguous run — so each section states the count, not a start year.
        if (!snapshot.Records.PodiumRecords.IsEmpty)
        {
            Records.Add(new RecordRow(
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"MOST PODIUMS · DRIVERS · SINCE {snapshot.Records.ClassifiedSince}"),
                string.Empty,
                "podium finishes",
                IsSection: true));
            AddPoles(Records, snapshot.Records.PodiumRecords);
        }

        UpdateCoverage(snapshot.Records);
        RenderNormalised(snapshot);

        if (!snapshot.Records.FastestLapRecords.IsEmpty)
        {
            Records.Add(new RecordRow(
                string.Empty,
                string.Create(CultureInfo.InvariantCulture, $"MOST FASTEST LAPS · DRIVERS · SINCE {snapshot.Records.ClassifiedSince}"),
                string.Empty,
                "fastest laps",
                IsSection: true));
            AddPoles(Records, snapshot.Records.FastestLapRecords);
        }

        Status = snapshot.Problem
            ?? string.Create(
                CultureInfo.InvariantCulture,
                $"{snapshot.Records.Races} races · {snapshot.Records.Seasons} seasons");

        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var anniversaries = RaceVaultService.OnThisDay(snapshot.Races, today);

        OnThisDay = anniversaries.Length == 0
            ? string.Empty
            : string.Create(
                CultureInfo.InvariantCulture,
                $"ON THIS DAY · {anniversaries[0].Season} {anniversaries[0].RaceName} — {WinnerNames(anniversaries[0])}");
    }

    private void RebuildDecades()
    {
        var selected = DecadeIndex >= 0 && DecadeIndex < Decades.Count ? Decades[DecadeIndex] : "ALL";

        Decades.Clear();
        Decades.Add("ALL");

        foreach (var decade in _all.Select(static race => race.Season / 10 * 10).Distinct().OrderBy(static d => d))
        {
            Decades.Add(string.Create(CultureInfo.InvariantCulture, $"{decade}s"));
        }

        DecadeIndex = Math.Max(0, Decades.IndexOf(selected));
    }

    private void Filter()
    {
        if (!_hasReadVault)
        {
            return;
        }

        var decade = DecadeIndex > 0 && DecadeIndex < Decades.Count
            && int.TryParse(Decades[DecadeIndex].TrimEnd('s'), CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : -1;

        var search = SearchText?.Trim() ?? string.Empty;

        Races.Clear();

        foreach (var race in _all.OrderByDescending(static race => race.Date))
        {
            if (decade >= 0 && race.Season / 10 * 10 != decade)
            {
                continue;
            }

            if (search.Length > 0
                && !race.RaceName.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !race.CircuitName.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !race.Country.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !race.Winner.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !race.Constructor.Contains(search, StringComparison.OrdinalIgnoreCase)
                && !race.CoWinners.Any(winner => winner.Driver.Contains(search, StringComparison.OrdinalIgnoreCase)
                    || winner.Constructor.Contains(search, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var date = Dates.Day(race.Date);
            var winners = WinnerNames(race);
            var constructors = race.CoWinners.IsEmpty ? race.Constructor
                : string.Join(" / ", race.CoWinners.Select(static winner => winner.Constructor).Prepend(race.Constructor)
                    .Distinct(StringComparer.Ordinal));
            var detail = string.IsNullOrWhiteSpace(race.WinningTime)
                ? string.Create(CultureInfo.InvariantCulture, $"{constructors} · {race.Laps} laps")
                : string.Create(CultureInfo.InvariantCulture, $"{constructors} · {race.WinningTime}");

            Races.Add(new ArchiveRaceRow(
                race.Season,
                race.Round,
                string.Create(CultureInfo.InvariantCulture, $"{race.Season}"),
                string.Create(CultureInfo.InvariantCulture, $"R{race.Round:00}"),
                race.RaceName,
                string.Create(CultureInfo.InvariantCulture, $"{race.CircuitName} · {race.Country}"),
                date,
                winners,
                detail,
                $"{race.Season} {race.RaceName} at {race.CircuitName}: won by {winners} for {constructors}",
                race.Date,
                race.IsSeeded,
                // Null when the media host serves no flag for that country: nothing is drawn rather than a placeholder.
                F1App.Telemetry.Media.CountryFlags.For(race.Country)?.ToString()));
        }

        RefreshEmptyState();

        Status = Races.Count == _all.Count
            ? string.Create(CultureInfo.InvariantCulture, $"{Races.Count} races")
            : $"{Races.Count} of {_all.Count} races";
    }

    private static string WinnerNames(ArchivedRace race) => race.CoWinners.IsEmpty ? race.Winner
        : string.Join(" / ", race.CoWinners.Select(static winner => winner.Driver).Prepend(race.Winner));

    private static void AddPoles(
        ObservableCollection<RecordRow> rows,
        System.Collections.Immutable.ImmutableArray<PoleRecord> records)
    {
        var rank = 1;

        foreach (var record in records.Take(20))
        {
            var numbers = string.Create(
                CultureInfo.InvariantCulture,
                $"{record.Poles} poles · {record.FirstSeason}-{record.LastSeason}");

            rows.Add(new RecordRow(
                string.Create(CultureInfo.InvariantCulture, $"{rank++}"),
                record.Driver,
                numbers,
                $"{record.Driver}: {numbers}",
                IsSection: false));
        }
    }

    private static void AddRecords(ObservableCollection<RecordRow> rows, System.Collections.Immutable.ImmutableArray<WinRecord> records)
    {
        var rank = 1;

        foreach (var record in records.Take(20))
        {
            var numbers = string.Create(
                CultureInfo.InvariantCulture,
                $"{record.Wins} wins · {record.FirstSeason}-{record.LastSeason}");

            rows.Add(new RecordRow(
                string.Create(CultureInfo.InvariantCulture, $"{rank++}"),
                record.Name,
                numbers,
                $"{record.Name}: {numbers}",
                IsSection: false));
        }
    }
}
