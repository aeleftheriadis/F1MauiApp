namespace F1App.Domain;

/// <summary>A driver's speed over the replay window, one sample per position.</summary>
/// <param name="Label">Short driver code shown in the legend.</param>
/// <param name="SecondsFromStart">Seconds since the window opened, ascending.</param>
/// <param name="SpeedKph">Speed at each of those instants.</param>
/// <remarks>
/// Lives in Domain rather than the Compare screen because the drawing lives in <c>F1App.Visuals</c>, which cannot
/// reference the app (ADR-029). Both arrays are parallel and equal length by construction.
/// </remarks>
public sealed record SpeedTrace(string Label, double[] SecondsFromStart, double[] SpeedKph);
