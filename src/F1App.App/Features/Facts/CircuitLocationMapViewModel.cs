using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Telemetry.Facts;

namespace F1App.Features.Facts;

/// <summary>State for the venue map: the published coordinate, its text and tile status.</summary>
public sealed partial class CircuitLocationMapViewModel : ObservableObject
{
    public CircuitLocationMapViewModel()
    {
        VenueName = "Venue";
        Subhead = string.Empty;
        Status = "no venue selected";
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MapAccessibleDescription))]
    public partial string VenueName { get; private set; }

    [ObservableProperty]
    public partial string Subhead { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLocation), nameof(LatitudeText), nameof(LongitudeText), nameof(CoordinatesText), nameof(MapAccessibleDescription))]
    public partial VenueCoordinates? Coordinates { get; private set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public bool HasLocation => Coordinates is not null;

    public string LatitudeText => Coordinates?.LatitudeText ?? "—";

    public string LongitudeText => Coordinates?.LongitudeText ?? "—";

    public string CoordinatesText => Coordinates?.Display ?? string.Empty;

    public string MapAccessibleDescription => Coordinates is { } coordinates
        ? $"Interactive map centred on {VenueName} at {coordinates.Accessible}"
        : "No map: coordinates not published";

    /// <summary>Selects the immutable venue snapshot; no provider request is made here.</summary>
    public void Select(string name, string subhead, VenueCoordinates? coordinates)
    {
        VenueName = string.IsNullOrWhiteSpace(name) ? "Venue" : name;
        Subhead = subhead ?? string.Empty;
        Coordinates = coordinates;
        if (coordinates is null)
        {
            Status = "map unavailable: coordinates not published";
            IsBusy = false;
            return;
        }

        Status = "loading map tiles…";
        IsBusy = true;
    }

    /// <summary>Called when the tile layer has finished its current fetch pass.</summary>
    public void TileLayerSettled()
    {
        if (Coordinates is null)
        {
            return;
        }

        Status = "map ready · OpenStreetMap tiles";
        IsBusy = false;
    }

    /// <summary>Called when the tile layer reports a fetch failure; coordinates stay usable.</summary>
    public void TileLayerFailed(string reason)
    {
        if (Coordinates is null)
        {
            return;
        }

        Status = string.IsNullOrWhiteSpace(reason)
            ? "map tiles unavailable — showing published coordinates only"
            : $"map tiles unavailable — showing published coordinates only ({reason})";
        IsBusy = false;
    }
}
