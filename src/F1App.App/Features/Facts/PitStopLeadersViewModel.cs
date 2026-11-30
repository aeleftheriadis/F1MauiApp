using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Features.Facts;

/// <summary>One pre-formatted line of the pit-stop board.</summary>
public sealed record PitStopDisplayRow(
    string Rank,
    string Time,
    string Where,
    string Detail,
    string AccessibleText);

/// <summary>
/// The quickest pit stops of a season, with what the board covers.
/// </summary>
/// <remarks>
/// A cold board is one paced request per race of the season — about three minutes for a modern calendar — so the screen
/// reads it behind a progress line and the service keeps the result for a day. The status line always states the era,
/// because stop times begin in 2011: a board that said "quickest stops" without a year would be a claim about the
/// sport's whole history that the data does not support.
/// </remarks>
public sealed partial class PitStopLeadersViewModel : ObservableObject
{
    private readonly SeasonPitStopsService _service;

    /// <summary>Creates the view model.</summary>
    /// <param name="service">Season board reader.</param>
    /// <param name="clock">Clock, for the season picker's newest entry.</param>
    public PitStopLeadersViewModel(SeasonPitStopsService service, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(clock);

        _service = service;

        var latest = clock.GetUtcNow().Year;
        var seasons = new List<string>(latest - 1993);

        // 2011 is the first season with stop times, so the picker starts there rather than offering seasons whose
        // board the service would refuse.
        for (var season = latest; season >= 2011; season--)
        {
            seasons.Add(season.ToString(CultureInfo.InvariantCulture));
        }

        Seasons = seasons;
        SelectedSeason = 0;
        Status = string.Empty;
        Headline = string.Empty;
    }

    /// <summary>Seasons with published stop times, newest first.</summary>
    public IReadOnlyList<string> Seasons { get; }

    public ObservableCollection<PitStopDisplayRow> Rows { get; } = [];

    [ObservableProperty]
    public partial int SelectedSeason { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    /// <summary>The line above the board: what it covers.</summary>
    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    private int Season => int.Parse(Seasons[Math.Clamp(SelectedSeason, 0, Seasons.Count - 1)], CultureInfo.InvariantCulture);

    /// <summary>Reads the chosen season's board, from the cache when it is still warm.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        Status = string.Create(CultureInfo.InvariantCulture, $"reading {Season}");

        try
        {
            var board = await _service
                .GetAsync(
                    Season,
                    (done, expected) => Status = string.Create(
                        CultureInfo.InvariantCulture,
                        $"reading race {done} of {expected}"),
                    fromCache: null,
                    cancellationToken)
                .ConfigureAwait(true);

            switch (board)
            {
                case SeasonPitStopBoard season:
                    Fill(season);
                    break;

                case HttpFailure failure:
                    Rows.Clear();
                    Headline = string.Empty;
                    Status = failure.StatusCode == 204
                        ? failure.Reason
                        : $"pit stops unavailable ({failure.StatusCode}): {failure.Reason}";
                    break;

                case RateLimited limited:
                    Status = $"rate limited, retry in {limited.RetryAfterSeconds}s";
                    break;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Fill(SeasonPitStopBoard board)
    {
        Rows.Clear();

        var position = 0;

        foreach (var row in board.Rows)
        {
            position++;

            var time = string.Create(CultureInfo.InvariantCulture, $"{row.Seconds:F1}s");
            var where = string.Create(CultureInfo.InvariantCulture, $"{row.Race} · R{row.Round}");
            var detail = row.Lap is { } lap
                ? string.Create(CultureInfo.InvariantCulture, $"{row.Driver} · lap {lap}")
                : row.Driver;

            Rows.Add(new PitStopDisplayRow(
                position.ToString(CultureInfo.InvariantCulture),
                time,
                where,
                detail,
                $"{position}. {row.Driver}, {time}, {where}, pit lane stop"));
        }

        // The season is already on the picker directly below this line, so it is not repeated here.
        Headline = board.MeasuredStops == 0
            ? "no timed stops published"
            : string.Create(
                CultureInfo.InvariantCulture,
                $"quickest {board.Rows.Length} of {board.MeasuredStops} timed stops over {board.Rounds} races");

        // The era and the measurement are part of the claim, not footnotes, but the status bar is one line: the stop
        // is the whole pit lane (what Jolpica publishes) and the series begins in 2011.
        Status = string.Create(
            CultureInfo.InvariantCulture,
            $"{board.Season} · whole pit-lane stop · times from 2011");
    }
}
