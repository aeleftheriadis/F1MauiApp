using System.Globalization;

namespace F1App.Telemetry.Facts;

/// <summary>Published venue coordinates, validated before any display or map uses them.</summary>
public sealed record VenueCoordinates(double Latitude, double Longitude)
{
    /// <summary>Returns the coordinates only when both values exist and are valid WGS84 degrees.</summary>
    public static VenueCoordinates? TryCreate(double? latitude, double? longitude) =>
        latitude is { } lat && longitude is { } lng
        && double.IsFinite(lat) && double.IsFinite(lng)
        && lat is >= -90 and <= 90
        && lng is >= -180 and <= 180
            ? new VenueCoordinates(lat, lng)
            : null;

    /// <summary>Reads the coordinates from a venue record; absent or invalid values stay absent.</summary>
    public static VenueCoordinates? FromRecord(CircuitRecord record) =>
        TryCreate(record.Latitude, record.Longitude);

    /// <summary>Latitude with invariant shortest round-trip precision.</summary>
    public string LatitudeText => Latitude.ToString(CultureInfo.InvariantCulture);

    /// <summary>Longitude with invariant shortest round-trip precision.</summary>
    public string LongitudeText => Longitude.ToString(CultureInfo.InvariantCulture);

    /// <summary>The pair as displayed on the venue and map screens.</summary>
    public string Display => $"{LatitudeText}, {LongitudeText}";

    /// <summary>The pair as spoken by a screen reader.</summary>
    public string Accessible => $"latitude {LatitudeText}, longitude {LongitudeText}";
}
