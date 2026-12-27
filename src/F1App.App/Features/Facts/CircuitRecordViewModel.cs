using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Features.Facts;

/// <summary>
/// A venue's identity, and who has won there.
/// </summary>
/// <remarks>
/// The winners come from the circuit history the Track screen already caches; the identity is one calendar read plus one
/// circuit read, because the app holds no Jolpica circuit id and resolves by race date. There is no geometry here: the
/// outline on the Track screen is a car's GPS loop, not a circuit map, and this page does not redraw it.
/// </remarks>
public sealed partial class CircuitRecordViewModel : ObservableObject
{
    private readonly JolpicaCircuitRecordClient _records;
    private readonly JolpicaCircuitWinners _winners;

    public CircuitRecordViewModel(JolpicaCircuitRecordClient records, JolpicaCircuitWinners winners)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(winners);

        _records = records;
        _winners = winners;
        Headline = "circuit";
        Subhead = string.Empty;
        Status = "no circuit selected";
        WinnersStatus = string.Empty;
    }

    /// <summary>Season and date of the race whose venue is shown.</summary>
    public int Season { get; private set; }

    public DateOnly RaceDate { get; private set; }

    public ObservableCollection<CareerFactRow> Facts { get; } = [];

    /// <summary>The venue's winners, most successful first.</summary>
    public ObservableCollection<CareerFactRow> Winners { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MapActionDescription))]
    public partial string Headline { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCoordinates), nameof(CoordinatesText), nameof(MapActionDescription))]
    public partial VenueCoordinates? Coordinates { get; private set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial string WinnersStatus { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool IsLoadingWinners { get; private set; }

    public bool HasCoordinates => Coordinates is not null;

    public string CoordinatesText => Coordinates?.Display ?? string.Empty;

    public string MapActionDescription => Coordinates is { } coordinates
        ? $"Open map for {Headline} at {coordinates.Accessible}"
        : string.Empty;

    /// <summary>Sets which race's venue to show; the page calls this before loading.</summary>
    public void Select(int season, DateOnly raceDate, string displayName)
    {
        Season = season;
        RaceDate = raceDate;
        Headline = displayName;
        Subhead = string.Empty;
        Coordinates = null;
        Facts.Clear();
        Winners.Clear();
        Status = string.Empty;
        WinnersStatus = string.Empty;
    }

    /// <summary>Loads the venue once.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (Season == 0 || RaceDate == default)
        {
            Status = "no circuit selected";
            return;
        }

        IsBusy = true;
        Coordinates = null;
        Status = "reading venue";

        try
        {
            var loaded = await _records
                .GetForRaceDateAsync(Season, RaceDate, cancellationToken)
                .ConfigureAwait(true);

            if (loaded is not CircuitRecord record)
            {
                Status = loaded switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "venue"),
                    _ => "venue unavailable",
                };
                return;
            }

            Headline = record.Name;
            Subhead = string.Join(
                " · ",
                new[] { record.Locality, record.Country }.Where(static part => !string.IsNullOrWhiteSpace(part)));
            Coordinates = VenueCoordinates.FromRecord(record);
            Fill(record);

            Status = string.Create(
                CultureInfo.InvariantCulture,
                $"{record.Id} · source Jolpica");
            IsBusy = false;
            IsLoadingWinners = true;
            WinnersStatus = "reading winner history";
            try
            {
                await LoadWinnersAsync(record, cancellationToken).ConfigureAwait(true);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                WinnersStatus = $"winner history unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
                F1App.Services.Diagnostics.Write("PAGE", exception, "circuit winners");
            }
            finally
            {
                IsLoadingWinners = false;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadWinnersAsync(CircuitRecord record, CancellationToken cancellationToken)
    {
        var loaded = await _winners
            .GetAsync(record.Id, record.Name, cancellationToken)
            .ConfigureAwait(true);

        if (loaded is not CircuitWinners history)
        {
            WinnersStatus = loaded switch
            {
                NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "winner history"),
                _ => "winner history unavailable",
            };
            return;
        }

        WinnersStatus = string.Create(
            CultureInfo.InvariantCulture,
            $"{history.Races} races · {history.Winners.Length} winning drivers, all time");

        foreach (var winner in history.Winners.Take(8))
        {
            var value = string.Create(
                CultureInfo.InvariantCulture,
                $"{winner.Wins} · last {winner.LastSeason}");

            Winners.Add(new CareerFactRow(winner.DriverName, value, $"{winner.DriverName}, {winner.Wins} wins, last in {winner.LastSeason}"));
        }
    }

    private void Fill(CircuitRecord record)
    {
        Facts.Clear();

        if (!string.IsNullOrWhiteSpace(record.Locality))
        {
            Add("locality", record.Locality);
        }

        if (!string.IsNullOrWhiteSpace(record.Country))
        {
            Add("country", record.Country);
        }

        if (Coordinates is { } coordinates)
        {
            Add("coordinates", coordinates.Display);
        }

        Add("first raced", string.Create(CultureInfo.InvariantCulture, $"{Season}"));
    }

    private void Add(string label, string value) =>
        Facts.Add(new CareerFactRow(label, value, $"{label}: {value}"));
}
