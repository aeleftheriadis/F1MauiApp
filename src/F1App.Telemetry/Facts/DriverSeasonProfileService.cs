using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Reads a driver's season profile from the cached Grand Prix classifications.
/// </summary>
/// <remarks>
/// The service has no HTTP client dependency: opening the Paddock dossier only reads rows already in
/// <see cref="SqliteFactsCache"/>, so it can never fetch a season or trigger a backfill.
/// </remarks>
public sealed class DriverSeasonProfileService
{
    private readonly SqliteFactsCache? _cache;

    /// <summary>Creates the service over the facts cache; a null cache always reports no cached data.</summary>
    public DriverSeasonProfileService(SqliteFactsCache? cache)
    {
        _cache = cache;
    }

    /// <summary>Builds the profile from cached rows for <paramref name="season"/> only. Never fetches or writes.</summary>
    /// <param name="season">Season to profile.</param>
    /// <param name="driverCode">Driver code or Jolpica driver id.</param>
    /// <param name="cancellationToken">Cancels the local SQLite read.</param>
    public async Task<DriverSeasonProfile> GetAsync(
        int season,
        string driverCode,
        CancellationToken cancellationToken)
    {
        var rows = _cache is null
            ? ImmutableArray<RaceResultRow>.Empty
            : await _cache.ReadSeasonResultsAsync(season, cancellationToken).ConfigureAwait(false);

        return DriverSeasonProfileBuilder.Build(season, driverCode, rows);
    }
}
