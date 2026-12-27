using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using F1App.Theme;

namespace F1App.Features.TrackMap;

/// <summary>Browses the season's circuits and draws each one from its own recorded GPS lap.</summary>
public sealed partial class CircuitMapViewModel : ObservableObject
{
    /// <summary>Cars tried in order when tracing a circuit; the second covers a retired first pick.</summary>
    private static readonly int[] OutlineDrivers = [44, 1];

    private readonly OpenF1CircuitCatalogue _catalogue;
    private readonly OpenF1TrackOutlineLoader _outlines;
    private readonly JolpicaCircuitWinners _winners;
    private readonly JolpicaClient _calendar;
    private readonly WikimediaImageClient _commons;
    private readonly F1Images _images;
    private readonly SqliteMediaCache _media;
    private readonly TimeProvider _timeProvider;
    private ImmutableArray<CircuitEntry> _entries = [];
    private long _selectionGeneration;

    public CircuitMapViewModel(
        OpenF1CircuitCatalogue catalogue,
        OpenF1TrackOutlineLoader outlines,
        JolpicaCircuitWinners winners,
        JolpicaClient calendar,
        WikimediaImageClient commons,
        F1Images images,
        SqliteMediaCache media,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(outlines);
        ArgumentNullException.ThrowIfNull(winners);
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _catalogue = catalogue;
        _outlines = outlines;
        _winners = winners;
        _calendar = calendar;
        _commons = commons;
        _images = images;
        _media = media;
        _timeProvider = timeProvider;

        Headline = "circuits";
        Facts = string.Empty;
        Winners = string.Empty;
        PhotoSource = null;
        PhotoCaption = string.Empty;
        TrackIconUrl = null;
        CountryFlagUrl = null;
        ImageCredit = string.Empty;
        Status = "loading the season";
        SelectedIndex = -1;
    }

    /// <summary>Circuit labels for the picker.</summary>
    public ObservableCollection<string> Circuits { get; } = [];

    /// <summary>The provider's own track-layout icon for this circuit, when it publishes one.</summary>
    [ObservableProperty]
    public partial string? TrackIconUrl { get; set; }

    /// <summary>Attribution for the provider's artwork, empty when none is shown.</summary>
    [ObservableProperty]
    public partial string ImageCredit { get; set; }

    /// <summary>The provider's country flag for this meeting.</summary>
    [ObservableProperty]
    public partial string? CountryFlagUrl { get; set; }

    /// <summary>Freely licensed aerial photo of the circuit, or <see langword="null"/> when there is none.</summary>
    [ObservableProperty]
    public partial ImageSource? PhotoSource { get; set; }

    /// <summary>File title, author and licence - a condition of the licence, not a nicety.</summary>
    [ObservableProperty]
    public partial string PhotoCaption { get; set; }

    /// <summary>Geometry of the selected circuit, or <see langword="null"/> while none is loaded.</summary>
    [ObservableProperty]
    public partial TrackOutline? Outline { get; set; }

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Facts { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial int SelectedIndex { get; set; }

    /// <summary>Most successful drivers at this circuit, newest season in brackets.</summary>
    [ObservableProperty]
    public partial string Winners { get; set; }

    internal string? SelectedCircuitId => SelectedIndex >= 0 && SelectedIndex < _entries.Length
        ? _entries[SelectedIndex].Circuit.Id
        : null;

    internal int FindCircuitIndex(string? circuitId)
    {
        for (var index = 0; index < _entries.Length; index++)
        {
            if (_entries[index].Circuit.Id == circuitId)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Loads the geometry for the shared selected race, independently of the atlas list.</summary>
    public async Task LoadSelectedRaceAsync(RaceSelectionSnapshot snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var generation = ++_selectionGeneration;
        SelectedIndex = -1;
        Outline = null;
        Facts = string.Empty;
        Winners = string.Empty;
        PhotoSource = null;
        PhotoCaption = string.Empty;
        TrackIconUrl = null;
        CountryFlagUrl = null;
        ImageCredit = string.Empty;
        Headline = snapshot.Title;

        if (snapshot.Schedule is not { } schedule)
        {
            IsBusy = snapshot.IsResolvingSchedule;
            Status = snapshot.Problem ?? (snapshot.IsResolvingSchedule ? "loading timetable for this race" : "no circuit geometry for this race");
            return;
        }

        var raceSlot = schedule.Sessions.LastOrDefault(static slot =>
            slot.Type.Contains("Race", StringComparison.OrdinalIgnoreCase)) ?? schedule.Sessions[^1];
        if (raceSlot.SessionKey is not { } sessionKey)
        {
            IsBusy = false;
            Status = "This race timetable publishes no telemetry-backed circuit geometry.";
            return;
        }

        IsBusy = true;
        Status = "loading circuit geometry for the selected race";
        try
        {
            foreach (var driver in OutlineDrivers)
            {
                var loaded = await _outlines
                    .LoadAsync(sessionKey, raceSlot.Start.AddMinutes(10), driver, cancellationToken)
                    .ConfigureAwait(true);
                if (generation != _selectionGeneration)
                {
                    return;
                }

                switch (loaded)
                {
                    case TrackOutline outline:
                        Outline = outline;
                        Facts = $"{schedule.Circuit.Name}, {schedule.Circuit.Country} · {outline.LapLengthMeters / 1000d:F2} km measured"
                            + $" · {outline.Points.Length} GPS points · race {raceSlot.Start.ToLocalTime().ToString("ddd dd MMM HH:mm", Dates.Culture)}";
                        Status = string.Empty;
                        return;
                    case NothingPublished:
                        continue;
                    case RateLimited limited:
                        Status = $"rate limited; retry in {limited.RetryAfterSeconds}s";
                        return;
                    case HttpFailure failure:
                        Status = $"circuit unavailable: {failure.StatusCode}: {failure.Reason}";
                        return;
                }
            }

            Status = "no car completed a lap in the selected race's recording window";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (generation == _selectionGeneration)
            {
                Status = "circuit selection cancelled";
            }
        }
        finally
        {
            if (generation == _selectionGeneration)
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>Loads the season list and notes whether the next season is published yet.</summary>
    /// <returns>The index to select by default, or -1 if unavailable or superseded.</returns>
    public async Task<int> LoadSeasonAsync(CancellationToken cancellationToken)
    {
        var generation = ++_selectionGeneration;
        IsBusy = true;
        var year = _timeProvider.GetUtcNow().Year;

        var loaded = await _catalogue.LoadSeasonAsync(year, cancellationToken).ConfigureAwait(true);
        if (generation != _selectionGeneration)
        {
            return -1;
        }

        switch (loaded)
        {
            case ImmutableArray<CircuitEntry> entries:
                _entries = entries;
                Circuits.Clear();

                foreach (var entry in entries)
                {
                    Circuits.Add($"{entry.Circuit.ShortName} · {entry.Circuit.Country}");
                }

                Headline = string.Create(CultureInfo.InvariantCulture, $"{year} season · {entries.Length} circuits");
                await NoteCalendarAgreementAsync(year, entries, generation, cancellationToken).ConfigureAwait(true);
                if (generation != _selectionGeneration)
                {
                    return -1;
                }

                Status = "pick a circuit";
                IsBusy = false;
                await NoteNextSeasonAsync(year + 1, generation, cancellationToken).ConfigureAwait(true);
                return generation == _selectionGeneration ? 0 : -1;

            case NothingPublished or HttpFailure or RateLimited:
                var reason = loaded is HttpFailure failure && OpenF1Access.IsSessionRestriction(failure)
                    ? OpenF1Access.RestrictedDuringSession
                    : FetchStatus.Describe(loaded, "season");
                // A still-visible earlier result is named separately from the failed refresh (loading-feedback design).
                Status = Outline is null ? reason : $"showing the previously loaded circuit · {reason}";
                IsBusy = false;
                return -1;
            default:
                IsBusy = false;
                return -1;
        }
    }

    /// <summary>Loads and draws the circuit at <paramref name="index"/>.</summary>
    public async Task SelectAsync(int index, CancellationToken cancellationToken)
    {
        if (index < 0 || index >= _entries.Length)
        {
            return;
        }

        var generation = ++_selectionGeneration;
        SelectedIndex = index;
        var entry = _entries[index];
        IsBusy = true;
        Outline = null;
        Facts = string.Empty;
        Winners = string.Empty;
        PhotoSource = null;
        PhotoCaption = string.Empty;
        TrackIconUrl = null;
        CountryFlagUrl = null;
        ImageCredit = string.Empty;
        Status = $"tracing {entry.Circuit.ShortName} from its recorded lap";

        try
        {
            await LoadSelectionAsync(entry, generation, cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (generation == _selectionGeneration && Outline is null)
            {
                Status = "circuit selection cancelled";
            }
        }
        catch (Exception exception)
        {
            if (generation == _selectionGeneration && Outline is null)
            {
                Status = $"could not load circuit: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            Diagnostics.Write("PAGE", exception, "track selection");
        }
        finally
        {
            if (generation == _selectionGeneration)
            {
                IsBusy = false;
            }
        }
    }

    private async Task LoadSelectionAsync(CircuitEntry entry, long generation, CancellationToken cancellationToken)
    {
        foreach (var driver in OutlineDrivers)
        {
            var loaded = await _outlines
                .LoadAsync(entry.RaceSessionKey, entry.RaceStart.AddMinutes(10), driver, cancellationToken)
                .ConfigureAwait(true);
            if (generation != _selectionGeneration)
            {
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();
            switch (loaded)
            {
                case TrackOutline outline:
                    Outline = outline;
                    Facts =
                        $"{entry.Circuit.Name}, {entry.Circuit.Country}" +
                        (string.IsNullOrWhiteSpace(entry.CircuitType) ? string.Empty : $" ({entry.CircuitType})") +
                        $" · {outline.LapLengthMeters / 1000d:F2} km measured" +
                        $" · {outline.Points.Length} GPS points" +
                        $" · {entry.SessionCount} sessions" +
                        $" · race {entry.RaceStart.ToLocalTime().ToString("ddd dd MMM HH:mm", Dates.Culture)}";

                    TrackIconUrl = entry.CircuitImage;
                    CountryFlagUrl = entry.CountryFlag;

                    // The provider's artwork is Formula 1's, not a free licence; the screen says whose it is.
                    ImageCredit = entry.CircuitImage is null && entry.CountryFlag is null
                        ? string.Empty
                        : "track icon and flag: Formula 1 media, via OpenF1";
                    Status = string.Empty;
                    IsBusy = false;

                    await LoadWinnersAsync(entry, generation, cancellationToken).ConfigureAwait(true);
                    if (generation == _selectionGeneration)
                    {
                        await LoadPhotoAsync(entry, generation, cancellationToken).ConfigureAwait(true);
                    }

                    return;

                case RateLimited limited:
                    Status = $"rate limited; retry in {limited.RetryAfterSeconds}s";
                    return;

                case NothingPublished:
                    // This car did not complete a lap in the window; try the next one.
                    continue;

                case HttpFailure failure:
                    Status = $"circuit unavailable: {failure.StatusCode}: {failure.Reason}";
                    return;

                default:
                    Status = "unexpected provider result";
                    return;
            }
        }

        Status = "no car completed a lap in that window, so there is no map to draw";
    }

    private async Task NoteCalendarAgreementAsync(
        int year,
        ImmutableArray<CircuitEntry> entries,
        long generation,
        CancellationToken cancellationToken)
    {
        var jolpica = await _calendar.GetSeasonAsync(year, cancellationToken).ConfigureAwait(true);

        if (generation != _selectionGeneration || jolpica is not ImmutableArray<RaceWeekend> races || races.Length == 0)
        {
            return;
        }

        var matches = CalendarReconciler.Reconcile(entries, races);
        var unmatched = matches.Count(static match => !match.MatchedToJolpica);

        Headline = string.Create(
            CultureInfo.InvariantCulture,
            $"{year} season · {entries.Length} circuits · {unmatched} not in the Jolpica calendar");
    }

    /// <summary>
    /// Fetches a circuit photograph from Commons, cached per circuit so a second visit costs nothing.
    /// </summary>
    /// <remarks>
    /// The photo is an extra, never a requirement: every failure path leaves <see cref="PhotoSource"/> null and
    /// the screen simply has no picture. Only aerial imagery is accepted, because Commons returns hand-drawn
    /// layouts for the venues it has no photograph of and they rank first; the cache key carries that filter so
    /// a diagram stored by an earlier build is not served again.
    /// </remarks>
    private async Task LoadPhotoAsync(CircuitEntry entry, long generation, CancellationToken cancellationToken)
    {
        var subject = $"circuit-aerial:{entry.Circuit.Name}";

        var cached = await _media.ReadAsync(subject, cancellationToken).ConfigureAwait(true);
        if (generation != _selectionGeneration)
        {
            return;
        }

        if (cached is not null)
        {
            await ApplyPhotoAsync(cached, generation, cancellationToken).ConfigureAwait(true);
            return;
        }

        var found = await _commons
            .FindAerialAsync(entry.Circuit.Name, cancellationToken)
            .ConfigureAwait(true);

        switch (found)
        {
            case OpenImage image:
                await _media.WriteAsync(subject, image, _timeProvider.GetUtcNow(), cancellationToken)
                    .ConfigureAwait(true);
                if (generation == _selectionGeneration)
                {
                    await ApplyPhotoAsync(image, generation, cancellationToken).ConfigureAwait(true);
                }

                break;

            case NothingPublished:
                // Remembered as absent, so a circuit Commons has no photo of is not looked up twice.
                await _media.WriteAsync(subject, null, _timeProvider.GetUtcNow(), cancellationToken)
                    .ConfigureAwait(true);
                break;

            case HttpFailure or RateLimited:
                break;
        }
    }

    private async Task ApplyPhotoAsync(OpenImage image, long generation, CancellationToken cancellationToken)
    {
        if (image == SqliteMediaCache.Empty || string.IsNullOrEmpty(image.PreviewUrl))
        {
            return;
        }

        var photo = await _images.RemoteAsync(new Uri(image.PreviewUrl), cancellationToken).ConfigureAwait(true);
        if (generation != _selectionGeneration || photo is null)
        {
            return;
        }

        PhotoCaption = string.Create(
            CultureInfo.InvariantCulture,
            $"Commons: {image.Title} · {image.Artist} · {image.Licence}");
        PhotoSource = photo;
    }

    private async Task LoadWinnersAsync(CircuitEntry entry, long generation, CancellationToken cancellationToken)
    {
        var loaded = await _winners
            .GetForRaceDateAsync(entry.RaceStart.Year, entry.RaceStart, cancellationToken)
            .ConfigureAwait(true);

        if (generation != _selectionGeneration || loaded is not CircuitWinners history || history.Winners.IsEmpty)
        {
            return;
        }

        var top = history.Winners.Take(5).Select(static winner =>
            $"{winner.DriverName} {winner.Wins} ({winner.LastSeason})");

        Winners = $"winners here: {string.Join(" · ", top)}";
    }

    private async Task NoteNextSeasonAsync(int year, long generation, CancellationToken cancellationToken)
    {
        var next = await _catalogue.LoadSeasonAsync(year, cancellationToken).ConfigureAwait(true);
        if (generation != _selectionGeneration)
        {
            return;
        }

        switch (next)
        {
            case ImmutableArray<CircuitEntry> { Length: > 0 } entries:
                Status = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{year} calendar published: {entries.Length} circuits");
                break;

            case ImmutableArray<CircuitEntry> or NothingPublished:
                Status = string.Create(CultureInfo.InvariantCulture, $"{year} calendar not announced yet");
                break;

            case HttpFailure or RateLimited:
                Status = next is HttpFailure failure && OpenF1Access.IsSessionRestriction(failure)
                    ? OpenF1Access.RestrictedDuringSession
                    : FetchStatus.Describe(next, $"{year} calendar");
                break;

            default:
                Status = $"{year} calendar unavailable";
                break;
        }
    }
}
