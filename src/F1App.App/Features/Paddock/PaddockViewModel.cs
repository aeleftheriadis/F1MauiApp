using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Providers;
using F1App.Theme;

namespace F1App.Features.Paddock;

/// <summary>A driver in the paddock roster.</summary>
public sealed record PaddockDriver(
    int Number,
    string Code,
    string Name,
    string Team,
    Color Colour,
    string? HeadshotUrl = null)
{
    public string Label => $"#{Number} · {Code}";
}

/// <summary>
/// The paddock: this session's drivers, with a dossier that carries a freely licensed photo.
/// </summary>
/// <remarks>
/// The roster is real - it comes from the driver list of the session being replayed. The photo comes from
/// Wikimedia Commons, one request per driver, cached in SQLite with its licence and author because
/// attribution is a condition of the licence, not a nicety. When Commons has nothing, the panel says so.
/// </remarks>
public sealed partial class PaddockViewModel : ObservableObject
{
    private readonly SessionRunner _runner;
    private long _rosterLoad;
    private RaceReference? _rosterRace;
    private string _rosterCaption = string.Empty;
    private readonly RaceSelectionService _selection;
    private readonly JolpicaStandingsClient _standings;
    private readonly F1Images _f1Images;
    private readonly WikimediaImageClient _images;
    private readonly SqliteMediaCache _cache;
    private readonly TeammateDuelService _duels;
    private readonly DriverSeasonProfileService _seasonProfiles;
    private readonly OpenF1Client _client;
    private readonly TimeProvider _timeProvider;
    private long _seasonProfileLoad;
    private ImmutableDictionary<string, TeammateDuel> _duelsByDriver = ImmutableDictionary<string, TeammateDuel>.Empty;
    private ImmutableDictionary<int, ChampionshipSwing> _swings = ImmutableDictionary<int, ChampionshipSwing>.Empty;
    private ImmutableDictionary<string, StandingRow> _priorByCode = ImmutableDictionary<string, StandingRow>.Empty;
    private List<PaddockDriver> _roster = [];
    private string _standingsBasis = string.Empty;
    private string _priorBasis = string.Empty;
    private string? _selectedCode;

    public PaddockViewModel(
        SessionRunner runner,
        RaceSelectionService selection,
        JolpicaStandingsClient standings,
        F1Images f1Images,
        WikimediaImageClient images,
        SqliteMediaCache cache,
        TeammateDuelService duels,
        DriverSeasonProfileService seasonProfiles,
        OpenF1Client client,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(standings);
        ArgumentNullException.ThrowIfNull(f1Images);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(duels);
        ArgumentNullException.ThrowIfNull(seasonProfiles);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _runner = runner;
        _selection = selection;
        _standings = standings;
        _f1Images = f1Images;
        _images = images;
        _cache = cache;
        _duels = duels;
        _seasonProfiles = seasonProfiles;
        _client = client;
        _timeProvider = timeProvider;
        _selection.Changed += (_, _) =>
        {
            if (IsLoadingDossierData)
            {
                IsLoadingDossierData = false;
                DossierDataStatus = string.Empty;
            }

            if (_rosterRace is not null && _rosterRace == _selection.Current?.Race)
            {
                return;
            }

            if (_rosterRace is not null)
            {
                _rosterLoad++;
                IsRosterLoading = false;
            }

            _rosterRace = null;
            _rosterCaption = string.Empty;
            DossierDataStatus = string.Empty;
            _swings = ImmutableDictionary<int, ChampionshipSwing>.Empty;
            _priorByCode = ImmutableDictionary<string, StandingRow>.Empty;
            _duelsByDriver = ImmutableDictionary<string, TeammateDuel>.Empty;
            _seasonProfileLoad++;
            SeasonProfileAxes.Clear();
            SeasonProfileTitle = "Season profile";
            SeasonProfileCoverage = string.Empty;
            SeasonProfileNote = string.Empty;
            SeasonProfileAccessibleText = string.Empty;
            HasSeasonProfile = false;
            _standingsBasis = string.Empty;
            _priorBasis = string.Empty;
            _roster.Clear();
            _selectedCode = null;
            Drivers.Clear();
            SelectedIndex = -1;
            DossierName = "—";
            DossierDetail = string.Empty;
            TeamName = string.Empty;
            DossierColour = Colors.Transparent;
            PortraitUrl = null;
            Portrait = null;
            CarImage = null;
            HasPortrait = false;
            PortraitCaption = string.Empty;
            HasNoPortrait = false;
            DuelLine = string.Empty;
            ChampionshipLine = string.Empty;
            IsBusy = false;
            Status = _selection.Current?.IsResolvingSchedule == true ? "loading timetable" : "no roster loaded";
        };

        Headline = "paddock";
        Status = "waiting for a session";
        DossierName = "—";
        DossierDetail = string.Empty;
        PortraitCaption = string.Empty;
        PortraitUrl = null;
        DuelLine = string.Empty;
        ChampionshipLine = string.Empty;
    }

    /// <summary>Honest season-profile axes for the selected driver, built from cached classifications only.</summary>
    public ObservableCollection<SeasonProfileAxis> SeasonProfileAxes { get; } = [];

    /// <summary>Drivers of the current session.</summary>
    public ObservableCollection<PaddockDriver> Drivers { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial int SelectedIndex { get; set; }

    /// <summary>Whether the calculation definitions under the season profile are expanded.</summary>
    [ObservableProperty]
    public partial bool ShowDefinitions { get; set; }

    [ObservableProperty]
    public partial string DossierName { get; set; }

    [ObservableProperty]
    public partial string DossierDetail { get; set; }

    [ObservableProperty]
    public partial Color DossierColour { get; set; } = Colors.Transparent;

    /// <summary>Preview URL for the dossier photo, or <see langword="null"/> when there is none.</summary>
    [ObservableProperty]
    public partial string? PortraitUrl { get; set; }

    /// <summary>The driver's picture, already resolved to a source the image control can show.</summary>
    [ObservableProperty]
    public partial ImageSource? Portrait { get; set; }

    /// <summary>The team's car cutout, or null when the catalogue does not carry it.</summary>
    [ObservableProperty]
    public partial ImageSource? CarImage { get; set; }

    /// <summary>The selected driver's team, as the feed names it.</summary>
    [ObservableProperty]
    public partial string TeamName { get; set; }

    /// <summary>True when there is any picture to show, from any of the three sources.</summary>
    [ObservableProperty]
    public partial bool HasPortrait { get; set; }

    /// <summary>Author and licence, shown under any photo. Empty when there is no photo.</summary>
    [ObservableProperty]
    public partial string PortraitCaption { get; set; }

    /// <summary>Title standing and this race's swing for this driver, or empty when not published.</summary>
    [ObservableProperty]
    public partial string ChampionshipLine { get; set; }

    /// <summary>Teammate head-to-head for this driver, or empty when the season has none.</summary>
    [ObservableProperty]
    public partial string DuelLine { get; set; }

    /// <summary>Heading above the season profile, e.g. "Season profile · 2026".</summary>
    [ObservableProperty]
    public partial string SeasonProfileTitle { get; set; } = "Season profile";

    /// <summary>Cached-classification coverage for the selected driver-season.</summary>
    [ObservableProperty]
    public partial string SeasonProfileCoverage { get; set; } = string.Empty;

    /// <summary>Explicit unavailable reason, or empty when the profile is shown.</summary>
    [ObservableProperty]
    public partial string SeasonProfileNote { get; set; } = string.Empty;

    /// <summary>Screen-reader summary of the season profile section.</summary>
    [ObservableProperty]
    public partial string SeasonProfileAccessibleText { get; set; } = string.Empty;

    /// <summary>True when all three honest axes are supported by cached classifications.</summary>
    [ObservableProperty]
    public partial bool HasSeasonProfile { get; set; }

    /// <summary>True when the subject was looked up and has no freely licensed picture.</summary>
    [ObservableProperty]
    public partial bool HasNoPortrait { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowProgress))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsColdRosterLoading), nameof(ShowProgress))]
    public partial bool IsRosterLoading { get; private set; }

    public bool IsColdRosterLoading => IsRosterLoading && Drivers.Count == 0;
    public bool ShowProgress => IsRosterLoading || IsBusy;

    [ObservableProperty]
    public partial bool IsLoadingDossierData { get; private set; }

    [ObservableProperty]
    public partial string DossierDataStatus { get; private set; } = string.Empty;

    /// <summary>Loads this season's teammate duels once and caches the map for every selection.</summary>
    public async Task LoadDuelsAsync(CancellationToken cancellationToken)
    {
        var snapshot = _selection.Current;
        if (snapshot is null || IsLoadingDossierData)
        {
            return;
        }

        var revision = snapshot.Revision;
        var season = snapshot.Race.Season;
        IsLoadingDossierData = true;
        DossierDataStatus = "loading teammate and standings data";
        try
        {
            var duels = await _duels.GetAsync(season, force: false, cancellationToken).ConfigureAwait(true);
            if (_selection.Current?.Revision != revision)
            {
                return;
            }

            _duelsByDriver = duels.Duels;
            ApplyDuel();
            await LoadChampionshipAsync(cancellationToken).ConfigureAwait(true);
            if (_selection.Current?.Revision == revision)
            {
                DossierDataStatus = duels.Problem ?? string.Empty;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (_selection.Current?.Revision == revision)
            {
                DossierDataStatus = $"driver statistics unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "paddock statistics");
        }
        finally
        {
            if (_selection.Current?.Revision == revision)
            {
                IsLoadingDossierData = false;
            }
        }
    }

    /// <summary>
    /// Reads the standings at the selected session's start, or the prior season's final table at the opener.
    /// The post-race current figures are never used for a pre-race order.
    /// </summary>
    private async Task LoadChampionshipAsync(CancellationToken cancellationToken)
    {
        _swings = ImmutableDictionary<int, ChampionshipSwing>.Empty;
        _priorByCode = ImmutableDictionary<string, StandingRow>.Empty;
        _standingsBasis = string.Empty;
        _priorBasis = string.Empty;
        ChampionshipLine = string.Empty;

        var snapshot = _selection.Current;
        if (snapshot is null)
        {
            return;
        }

        var revision = snapshot.Revision;
        var state = _runner.State;
        var sessionKey = _selection.IsReplayForSelection(state.Request) && state.Request is { } request
            ? request.SessionKey
            : snapshot.Schedule?.Sessions
                .LastOrDefault(static slot => slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase))?.SessionKey ?? 0;

        var sessionSlot = snapshot.Schedule?.Sessions.FirstOrDefault(slot => slot.SessionKey == sessionKey);
        var isRace = sessionSlot is not null && PaddockStandings.IsRaceSession(sessionSlot.Type, sessionSlot.Name);
        var isSprint = sessionSlot is not null && PaddockStandings.IsSprintSession(sessionSlot.Type, sessionSlot.Name);
        if (!isRace && !isSprint)
        {
            _standingsBasis = sessionKey == 0 ? string.Empty : "standings unavailable for this session";
            ApplyOrder();
            ApplyChampionship();
            return;
        }

        // Measured provider behaviour: championship_drivers answers race sessions only. A sprint replay therefore
        // uses the prior-season fallback when it opens the season and otherwise reports standings unavailable.
        if (isRace && sessionKey != 0)
        {
            var loaded = await _client.GetChampionshipDriversAsync(sessionKey, cancellationToken).ConfigureAwait(true);
            if (_selection.Current is not { } current || !PaddockStandings.IsCurrentRevision(revision, current.Revision))
            {
                return;
            }

            if (loaded is ImmutableArray<OpenF1ChampionshipDriver> rows && !rows.IsEmpty)
            {
                _swings = rows
                    .Where(static row => row.DriverNumber is not null)
                    .GroupBy(static row => row.DriverNumber!.Value)
                    .ToImmutableDictionary(
                        static group => group.Key,
                        static group => new ChampionshipSwing(
                            group.First().PositionStart,
                            group.First().PositionCurrent,
                            group.First().PointsStart,
                            group.First().PointsCurrent));
            }
        }

        var hasStart = _swings.Values.Any(static swing => swing.PositionStart is > 0);
        if (hasStart)
        {
            _standingsBasis = $"{snapshot.Title} race start standings";
        }
        else if (snapshot.Race.Round <= 1 && snapshot.Race.Season > 1950)
        {
            var prior = await _standings
                .GetSeasonStandingsAsync(snapshot.Race.Season - 1, cancellationToken)
                .ConfigureAwait(true);
            if (_selection.Current is not { } latest
                || !PaddockStandings.IsCurrentRevision(revision, latest.Revision))
            {
                return;
            }

            if (prior is SeasonStandings table)
            {
                var map = ImmutableDictionary.CreateBuilder<string, StandingRow>(StringComparer.OrdinalIgnoreCase);
                foreach (var row in table.Drivers)
                {
                    if (!string.IsNullOrWhiteSpace(row.DriverCode))
                    {
                        map[row.DriverCode] = row;
                    }
                }

                _priorByCode = map.ToImmutable();
                if (!_priorByCode.IsEmpty)
                {
                    _priorBasis = $"{snapshot.Race.Season - 1} final standings";
                }
            }
        }
        else if (sessionKey != 0)
        {
            _standingsBasis = "standings unavailable for this session";
        }

        ApplyOrder();
        ApplyChampionship();
    }

    private void ApplyChampionship()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Drivers.Count)
        {
            ChampionshipLine = string.Empty;
            return;
        }

        var driver = Drivers[SelectedIndex];
        StandingCheckpoint? checkpoint = _swings.TryGetValue(driver.Number, out var swing)
            ? new StandingCheckpoint(swing.PositionStart, swing.PointsStart)
            : null;
        _priorByCode.TryGetValue(driver.Code, out var prior);
        ChampionshipLine = PaddockStandings.Describe(checkpoint, prior, _standingsBasis, _priorBasis);
    }

    private void ApplyOrder()
    {
        if (_roster.Count == 0)
        {
            return;
        }

        var selected = _selectedCode ?? (SelectedIndex >= 0 && SelectedIndex < Drivers.Count ? Drivers[SelectedIndex].Code : null);
        var entries = _roster.Select(static driver => new PaddockRosterEntry(driver.Number, driver.Code)).ToArray();
        var checkpoints = _swings.ToDictionary(
            static pair => pair.Key,
            static pair => new StandingCheckpoint(pair.Value.PositionStart, pair.Value.PointsStart));
        var ordered = PaddockStandings.Order(entries, checkpoints, _priorByCode);
        if (ordered.Length == 0)
        {
            return;
        }

        Drivers.Clear();
        foreach (var entry in ordered)
        {
            Drivers.Add(_roster.First(driver => driver.Number == entry.Number));
        }

        SelectedIndex = selected is null ? 0 : Math.Max(0, Drivers.ToList().FindIndex(driver => driver.Code == selected));
    }

    private void ApplyDuel()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Drivers.Count)
        {
            DuelLine = string.Empty;
            return;
        }

        // The roster carries the OpenF1 driver, whose name is the full name; the duel is keyed by driver
        // code, which both sources agree on.
        var code = Drivers[SelectedIndex].Code;

        DuelLine = _duelsByDriver.Values
            .FirstOrDefault(duel => string.Equals(duel.DriverCode, code, StringComparison.OrdinalIgnoreCase)) is { } match
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"vs {match.TeammateName}: races {match.RaceWins}-{match.TeammateWins}, "
                + $"average {match.AveragePositionDelta:+0.0;-0.0;0.0} places, "
                + $"qualifying {match.QualifyingWins}-{match.QualifyingLosses} over {match.Compared} races")
            : string.Empty;
    }

    /// <summary>Fills the roster for the selected race, using replay drivers or the race session's published list.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var load = ++_rosterLoad;
        IsRosterLoading = true;
        Status = Drivers.Count == 0 ? "loading driver roster" : $"loading driver roster · {_rosterCaption}";
        try
        {
            await _selection.EnsureInitializedAsync(cancellationToken).ConfigureAwait(true);
            await RefreshRosterAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            if (load == _rosterLoad)
            {
                IsRosterLoading = false;
            }
        }
    }

    private async Task RefreshRosterAsync(CancellationToken cancellationToken)
    {
        var snapshot = _selection.Current;
        if (snapshot is null)
        {
            Headline = "paddock";
            Status = "no race selected";
            return;
        }

        var revision = snapshot.Revision;
        _rosterRace = snapshot.Race;
        var roster = new List<PaddockDriver>();
        var problem = snapshot.Problem;

        var state = _runner.State;
        if (state.Session is { } replay && _selection.IsReplayForSelection(state.Request) && !replay.Drivers.IsDefaultOrEmpty)
        {
            foreach (var driver in replay.Drivers.OrderBy(static driver => driver.Number))
            {
                roster.Add(new PaddockDriver(
                    driver.Number,
                    driver.Code,
                    driver.FullName,
                    driver.TeamName,
                    Parse(driver.TeamColorHex),
                    driver.HeadshotUrl));
            }
        }
        else
        {
            var raceSlot = snapshot.Schedule?.Sessions
                .LastOrDefault(static slot => PaddockStandings.IsRaceSession(slot.Type, slot.Name))
                ?? snapshot.Schedule?.Sessions.LastOrDefault();
            if (raceSlot?.SessionKey is { } sessionKey)
            {
                var loaded = await _client.GetDriversAsync(sessionKey, cancellationToken).ConfigureAwait(true);
                if (_selection.Current is not { } current
                    || !PaddockStandings.IsCurrentRevision(revision, current.Revision))
                {
                    return;
                }

                if (loaded is ImmutableArray<OpenF1Driver> drivers)
                {
                    foreach (var driver in drivers.OrderBy(static driver => driver.DriverNumber))
                    {
                        roster.Add(new PaddockDriver(
                            driver.DriverNumber,
                            driver.Acronym ?? $"CAR {driver.DriverNumber}",
                            driver.FullName ?? $"Car {driver.DriverNumber}",
                            driver.TeamName ?? "Unknown team",
                            Parse(driver.TeamColour ?? "#94A3B8"),
                            driver.HeadshotUrl));
                    }
                }
                else if (loaded is NothingPublished or HttpFailure or RateLimited)
                {
                    problem = FetchStatus.Describe(loaded, "driver roster");
                }
            }
        }

        if (roster.Count == 0)
        {
            problem ??= "No driver roster is published for this race.";
            Status = Drivers.Count == 0 ? problem : $"showing previous roster · {problem} · {_rosterCaption}";
            return;
        }

        _roster = roster;
        Drivers.Clear();

        foreach (var driver in roster)
        {
            Drivers.Add(driver);
        }

        Headline = $"{snapshot.Title} · {Drivers.Count} drivers";
        _rosterCaption = snapshot.Race.Date == default
            ? snapshot.Title
            : $"{snapshot.Title} · {Dates.Full(snapshot.Race.Date)}";
        Status = _rosterCaption;
        ApplyOrder();
        ApplyChampionship();
    }

    /// <summary>Loads the dossier and the photo for <paramref name="index"/>.</summary>
    public async Task SelectAsync(int index, CancellationToken cancellationToken)
    {
        if (index < 0 || index >= Drivers.Count)
        {
            return;
        }

        var revision = _selection.Current?.Revision;
        SelectedIndex = index;
        var driver = Drivers[index];
        var driverCode = driver.Code;
        _selectedCode = driverCode;

        DossierName = driver.Name;
        TeamName = driver.Team;
        DossierColour = driver.Colour;
        DossierDetail = string.Create(
            CultureInfo.InvariantCulture,
            $"#{driver.Number} · {driver.Code} · {driver.Team}");
        PortraitUrl = null;
        Portrait = null;
        CarImage = null;
        HasPortrait = false;
        PortraitCaption = string.Empty;
        HasNoPortrait = false;
        IsBusy = false;
        ApplyDuel();
        ApplyChampionship();
        ClearSeasonProfile();

        bool IsStillSelected() =>
            _selection.Current?.Revision == revision
            && string.Equals(_selectedCode, driverCode, StringComparison.Ordinal);

        var season = _selection.Current?.Race.Season ?? 0;
        var profileLoad = ++_seasonProfileLoad;
        if (season > 0)
        {
            try
            {
                var profile = await _seasonProfiles
                    .GetAsync(season, driverCode, cancellationToken)
                    .ConfigureAwait(true);

                if (profileLoad == _seasonProfileLoad && IsStillSelected())
                {
                    ApplySeasonProfile(profile);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (profileLoad == _seasonProfileLoad && IsStillSelected())
                {
                    SeasonProfileTitle = $"Season profile · {season}";
                    SeasonProfileNote = $"season profile unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
                    SeasonProfileAccessibleText = $"{SeasonProfileTitle}. {SeasonProfileNote}";
                }

                F1App.Services.Diagnostics.Write("PAGE", exception, "paddock season profile");
            }
        }

        // F1's own cutout first, then the provider's headshot, then Commons. All three are hotlinked and
        // credited; only the last one carries a licence that needs naming on screen.
        var headshot = Uri.TryCreate(driver.HeadshotUrl, UriKind.Absolute, out var headshotUri) ? headshotUri : null;
        var cutout = await _f1Images
            .DriverAsync(driver.Code, headshot, null, cancellationToken)
            .ConfigureAwait(true);

        if (!IsStillSelected())
        {
            return;
        }

        if (cutout is not null)
        {
            Portrait = cutout;
            HasPortrait = true;
            PortraitCaption = F1Components.F1MediaCredit;
            var car = await _f1Images.CarAsync(driver.Team, cancellationToken).ConfigureAwait(true);
            if (!IsStillSelected())
            {
                return;
            }

            CarImage = car;
            return;
        }

        var cached = await _cache.ReadAsync(driver.Name, cancellationToken).ConfigureAwait(true);
        if (!IsStillSelected())
        {
            return;
        }

        if (cached is not null)
        {
            Apply(driver, cached);
            return;
        }

        IsBusy = true;
        Status = $"searching Commons for {driver.Name}";

        var found = await _images.FindAsync(driver.Name, cancellationToken).ConfigureAwait(true);
        if (!IsStillSelected())
        {
            return;
        }

        switch (found)
        {
            case OpenImage image:
                await _cache.WriteAsync(driver.Name, image, _timeProvider.GetUtcNow(), cancellationToken)
                    .ConfigureAwait(true);
                if (!IsStillSelected())
                {
                    return;
                }

                Apply(driver, image);
                Status = "photo from Wikimedia Commons";
                break;

            case NothingPublished:
                await _cache.WriteAsync(driver.Name, null, _timeProvider.GetUtcNow(), cancellationToken)
                    .ConfigureAwait(true);
                if (!IsStillSelected())
                {
                    return;
                }

                HasNoPortrait = true;
                Status = "no freely licensed photo found for this driver";
                break;

            case HttpFailure failure:
                Status = $"Commons photo unavailable: {failure.Reason}";
                break;

            case RateLimited limited:
                Status = $"Commons rate limited; retry in {limited.RetryAfterSeconds}s";
                break;
        }

        if (IsStillSelected())
        {
            IsBusy = false;
        }
    }

    private void ApplySeasonProfile(DriverSeasonProfile profile)
    {
        SeasonProfileAxes.Clear();
        SeasonProfileTitle = string.Create(CultureInfo.InvariantCulture, $"Season profile · {profile.Season}");
        SeasonProfileCoverage = profile.Coverage;
        SeasonProfileNote = profile.UnavailableReason;
        HasSeasonProfile = profile.IsAvailable;

        if (profile.IsAvailable)
        {
            foreach (var axis in profile.Axes)
            {
                SeasonProfileAxes.Add(axis);
            }

            SeasonProfileAccessibleText =
                $"{SeasonProfileTitle}. {SeasonProfileCoverage}. "
                + string.Join(" ", profile.Axes.Select(static axis => axis.AccessibleText));
            return;
        }

        SeasonProfileAccessibleText = $"{SeasonProfileTitle}. {SeasonProfileCoverage}. {SeasonProfileNote}";
    }

    private void ClearSeasonProfile()
    {
        SeasonProfileAxes.Clear();
        SeasonProfileTitle = "Season profile";
        SeasonProfileCoverage = string.Empty;
        SeasonProfileNote = string.Empty;
        SeasonProfileAccessibleText = string.Empty;
        HasSeasonProfile = false;
    }

    private void Apply(PaddockDriver driver, OpenImage image)
    {
        if (image == SqliteMediaCache.Empty || string.IsNullOrEmpty(image.PreviewUrl))
        {
            HasNoPortrait = true;
            PortraitUrl = null;
            Portrait = null;
            HasPortrait = false;
            PortraitCaption = string.Empty;
            return;
        }

        HasNoPortrait = false;
        HasPortrait = true;
        PortraitUrl = image.PreviewUrl;

        // Licence terms: author and licence travel with the picture.
        PortraitCaption = string.Create(
            CultureInfo.InvariantCulture,
            $"{image.Title} · {image.Artist} · {image.Licence} · Wikimedia Commons");
    }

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
