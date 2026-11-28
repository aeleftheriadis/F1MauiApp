using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>What Jolpica publishes about a driver as a person.</summary>
/// <param name="DriverId">Stable id, e.g. <c>max_verstappen</c>.</param>
/// <param name="Code">Three-letter code, empty when the era predates codes.</param>
/// <param name="Number">Permanent number, null when the driver never carried one.</param>
/// <param name="Name">Given and family name as published.</param>
/// <param name="Nationality">As published.</param>
/// <param name="DateOfBirth">As published, null when absent.</param>
public sealed record DriverProfile(
    string DriverId,
    string Code,
    int? Number,
    string Name,
    string Nationality,
    DateOnly? DateOfBirth);

/// <summary>
/// A driver's career in the terms the archive can actually count.
/// </summary>
/// <remarks>
/// Wins are the <c>total</c> of <c>/drivers/{id}/results/1.json</c> — one row of payload answers "how many". Title
/// seasons are supplied by the caller, because Jolpica has no cross-season standings for a driver (measured 400 twice,
/// 2026-11-28); they are filled from a cached champions list, and an empty array means "not known", never "none".
/// Nothing here estimates a career total; a season the archive lacks simply is not in <paramref name="Seasons"/>.
/// </remarks>
/// <param name="Profile">Identity.</param>
/// <param name="Wins">Grands prix won, as the archive counts them.</param>
/// <param name="Seasons">Seasons with at least one entry, oldest first.</param>
/// <param name="TitleSeasons">Seasons that ended with the driver champion.</param>
public sealed record DriverCareer(
    DriverProfile Profile,
    int Wins,
    ImmutableArray<int> Seasons,
    ImmutableArray<int> TitleSeasons);
