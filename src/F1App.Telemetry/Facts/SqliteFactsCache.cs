using System.Collections.Immutable;
using System.Globalization;
using F1App.Domain;
using Microsoft.Data.Sqlite;

namespace F1App.Telemetry.Facts;

/// <summary>
/// SQLite persistence for the facts screens, so "offline" survives a restart.
/// </summary>
/// <remarks>
/// Same database file as the calendar cache, two more tables, hand-written SQL. Rows carry a fetch
/// timestamp: a cached list older than the caller's TTL is treated as absent, so the service can decide
/// freshness without a second source of truth.
/// </remarks>
public sealed class SqliteFactsCache
{
    private const int SchemaVersion = 7;

    private readonly string _connectionString;

    /// <summary>Creates the cache over <paramref name="databasePath"/>.</summary>
    public SqliteFactsCache(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        }.ToString();
    }

    /// <summary>Reads the cached champions, or an empty list when stale or absent.</summary>
    public async Task<ImmutableArray<SeasonChampion>> ReadChampionsAsync(
        DateTimeOffset now,
        TimeSpan maxAge,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, driver, constructor, points, wins
            FROM champions
            WHERE fetched_at >= $since
            ORDER BY season
            """;
        command.Parameters.AddWithValue("$since", (now - maxAge).ToString("O", CultureInfo.InvariantCulture));

        var builder = ImmutableArray.CreateBuilder<SeasonChampion>(20);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new SeasonChampion(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetDouble(3),
                reader.GetInt32(4)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Reads every cached champion with the time the list was fetched, whatever its age.</summary>
    public async Task<(ImmutableArray<SeasonChampion> Champions, DateTimeOffset FetchedAt)> ReadChampionsAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, driver, constructor, points, wins, fetched_at
            FROM champions
            ORDER BY season
            """;

        var builder = ImmutableArray.CreateBuilder<SeasonChampion>(20);
        var fetchedAt = DateTimeOffset.MinValue;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new SeasonChampion(
                reader.GetInt32(0),
                reader.GetString(1), reader.GetString(2), reader.GetDouble(3), reader.GetInt32(4)));
            fetchedAt = DateTimeOffset.Parse(reader.GetString(5), CultureInfo.InvariantCulture);
        }

        return (builder.ToImmutable(), fetchedAt);
    }

    /// <summary>Replaces the cached champions.</summary>
    public async Task WriteChampionsAsync(
        ImmutableArray<SeasonChampion> champions,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (champions.IsDefaultOrEmpty)
        {
            return;
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var transaction = (SqliteTransaction)await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = "DELETE FROM champions";
        await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText =
            """
            INSERT INTO champions (season, driver, constructor, points, wins, fetched_at)
            VALUES ($season, $driver, $constructor, $points, $wins, $fetchedAt)
            """;

        var season = insert.Parameters.Add("$season", SqliteType.Integer);
        var driver = insert.Parameters.Add("$driver", SqliteType.Text);
        var constructor = insert.Parameters.Add("$constructor", SqliteType.Text);
        var points = insert.Parameters.Add("$points", SqliteType.Real);
        var wins = insert.Parameters.Add("$wins", SqliteType.Integer);
        var fetchedAt = insert.Parameters.Add("$fetchedAt", SqliteType.Text);
        fetchedAt.Value = now.ToString("O", CultureInfo.InvariantCulture);

        foreach (var champion in champions)
        {
            season.Value = champion.Season;
            driver.Value = champion.DriverName;
            constructor.Value = champion.ConstructorName;
            points.Value = champion.Points;
            wins.Value = champion.Wins;

            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Every pole already synced, oldest season first.</summary>
    public async Task<ImmutableArray<(int Season, int Round, string Driver)>> ReadPolesAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT season, round, driver FROM season_poles ORDER BY season, round";

        var builder = ImmutableArray.CreateBuilder<(int, int, string)>(800);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add((reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Seasons whose qualifying has already been read, so a sync does not ask twice.</summary>
    public async Task<ImmutableArray<int>> ReadPoleSeasonsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT season FROM season_poles_sync ORDER BY season";

        var builder = ImmutableArray.CreateBuilder<int>(80);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(reader.GetInt32(0));
        }

        return builder.ToImmutable();
    }

    /// <summary>Stores one season's poles, and records that the season was read even when it published none.</summary>
    public async Task WritePolesAsync(
        int season,
        IEnumerable<(int Round, string Driver)> poles,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var transaction = (SqliteTransaction)await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = "DELETE FROM season_poles WHERE season = $season";
        clear.Parameters.AddWithValue("$season", season);
        await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText =
            """
            INSERT INTO season_poles (season, round, driver, fetched_at)
            VALUES ($season, $round, $driver, $fetchedAt)
            """;
        insert.Parameters.AddWithValue("$season", season);
        insert.Parameters.AddWithValue("$fetchedAt", now.ToString("O", CultureInfo.InvariantCulture));
        var round = insert.Parameters.Add("$round", SqliteType.Integer);
        var driver = insert.Parameters.Add("$driver", SqliteType.Text);

        foreach (var (poleRound, name) in poles)
        {
            round.Value = poleRound;
            driver.Value = name;
            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var stamp = connection.CreateCommand();
        stamp.Transaction = transaction;
        stamp.CommandText =
            """
            INSERT INTO season_poles_sync (season, fetched_at) VALUES ($season, $fetchedAt)
            ON CONFLICT (season) DO UPDATE SET fetched_at = excluded.fetched_at
            """;
        stamp.Parameters.AddWithValue("$season", season);
        stamp.Parameters.AddWithValue("$fetchedAt", now.ToString("O", CultureInfo.InvariantCulture));
        await stamp.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads cached winners for one circuit, or an empty list when stale or absent.</summary>
    public async Task<ImmutableArray<CircuitWinner>> ReadWinnersAsync(
        string circuitId,
        DateTimeOffset now,
        TimeSpan maxAge,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT driver, wins, last_season
            FROM circuit_winners
            WHERE circuit_id = $circuit AND fetched_at >= $since
            ORDER BY wins DESC, last_season DESC
            """;
        command.Parameters.AddWithValue("$circuit", circuitId);
        command.Parameters.AddWithValue("$since", (now - maxAge).ToString("O", CultureInfo.InvariantCulture));

        var builder = ImmutableArray.CreateBuilder<CircuitWinner>(10);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new CircuitWinner(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Replaces the cached winners for one circuit.</summary>
    public async Task WriteWinnersAsync(
        string circuitId,
        ImmutableArray<CircuitWinner> winners,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(circuitId);

        if (winners.IsDefaultOrEmpty)
        {
            return;
        }

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var transaction = (SqliteTransaction)await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = "DELETE FROM circuit_winners WHERE circuit_id = $circuit";
        clear.Parameters.AddWithValue("$circuit", circuitId);
        await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText =
            """
            INSERT INTO circuit_winners (circuit_id, driver, wins, last_season, fetched_at)
            VALUES ($circuit, $driver, $wins, $lastSeason, $fetchedAt)
            """;

        var circuit = insert.Parameters.Add("$circuit", SqliteType.Text);
        var driver = insert.Parameters.Add("$driver", SqliteType.Text);
        var wins = insert.Parameters.Add("$wins", SqliteType.Integer);
        var lastSeason = insert.Parameters.Add("$lastSeason", SqliteType.Integer);
        var fetchedAt = insert.Parameters.Add("$fetchedAt", SqliteType.Text);

        circuit.Value = circuitId;
        fetchedAt.Value = now.ToString("O", CultureInfo.InvariantCulture);

        foreach (var winner in winners)
        {
            driver.Value = winner.DriverName;
            wins.Value = winner.Wins;
            lastSeason.Value = winner.LastSeason;

            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Every archived race in the vault, oldest first.</summary>
    public async Task<ImmutableArray<ArchivedRace>> ReadRacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, round, race_name, circuit_id, circuit_name, country, date, winner, constructor, laps, winning_time
            FROM race_vault
            ORDER BY season, round
            """;

        var builder = ImmutableArray.CreateBuilder<ArchivedRace>(1200);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new ArchivedRace(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                DateOnly.Parse(reader.GetString(6), CultureInfo.InvariantCulture),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetInt32(9),
                reader.GetString(10)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Every season held in the vault, with when its rows were fetched.</summary>
    public async Task<ImmutableArray<(int Season, DateTimeOffset FetchedAt)>> ReadSeasonsAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, MAX(fetched_at)
            FROM race_vault
            GROUP BY season
            ORDER BY season
            """;

        var builder = ImmutableArray.CreateBuilder<(int, DateTimeOffset)>(80);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add((
                reader.GetInt32(0),
                DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Replaces the archived races of one season. An empty list clears the season.</summary>
    public async Task WriteRacesAsync(
        int season,
        ImmutableArray<ArchivedRace> races,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var transaction = (SqliteTransaction)await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = "DELETE FROM race_vault WHERE season = $season";
        clear.Parameters.AddWithValue("$season", season);
        await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText =
            """
            INSERT INTO race_vault (
                season, round, race_name, circuit_id, circuit_name, country,
                date, winner, constructor, laps, winning_time, fetched_at)
            VALUES (
                $season, $round, $raceName, $circuitId, $circuitName, $country,
                $date, $winner, $constructor, $laps, $winningTime, $fetchedAt)
            """;

        var round = insert.Parameters.Add("$round", SqliteType.Integer);
        var raceName = insert.Parameters.Add("$raceName", SqliteType.Text);
        var circuitId = insert.Parameters.Add("$circuitId", SqliteType.Text);
        var circuitName = insert.Parameters.Add("$circuitName", SqliteType.Text);
        var country = insert.Parameters.Add("$country", SqliteType.Text);
        var date = insert.Parameters.Add("$date", SqliteType.Text);
        var winner = insert.Parameters.Add("$winner", SqliteType.Text);
        var constructor = insert.Parameters.Add("$constructor", SqliteType.Text);
        var laps = insert.Parameters.Add("$laps", SqliteType.Integer);
        var winningTime = insert.Parameters.Add("$winningTime", SqliteType.Text);
        var fetchedAt = insert.Parameters.Add("$fetchedAt", SqliteType.Text);

        insert.Parameters.AddWithValue("$season", season);
        fetchedAt.Value = now.ToString("O", CultureInfo.InvariantCulture);

        foreach (var race in races)
        {
            round.Value = race.Round;
            raceName.Value = race.RaceName;
            circuitId.Value = race.CircuitId;
            circuitName.Value = race.CircuitName;
            country.Value = race.Country;
            date.Value = race.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            winner.Value = race.Winner;
            constructor.Value = race.Constructor;
            laps.Value = race.Laps;
            winningTime.Value = race.WinningTime;

            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Every cached classification row of one season.</summary>
    public async Task<ImmutableArray<RaceResultRow>> ReadSeasonResultsAsync(
        int season,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, round, driver_id, driver_code, driver_name, constructor_id,
                   position, position_text, grid, status,
                   COALESCE(fastest_lap_rank, -1), COALESCE(fastest_lap_seconds, -1)
            FROM season_results
            WHERE season = $season
            ORDER BY round, position
            """;
        command.Parameters.AddWithValue("$season", season);

        var builder = ImmutableArray.CreateBuilder<RaceResultRow>(512);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new RaceResultRow(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetInt32(8),
                reader.GetString(9),
                reader.GetInt32(10) < 0 ? null : reader.GetInt32(10),
                reader.GetDouble(11) < 0 ? null : reader.GetDouble(11)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Every classification row the cache holds, across all seasons.</summary>
    /// <remarks>
    /// One query rather than one per season: the record book needs the whole set, and 77 round trips to SQLite for rows
    /// that are already on disk would cost more than the fetch that produced them.
    /// </remarks>
    public async Task<ImmutableArray<RaceResultRow>> ReadAllSeasonResultsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT season, round, driver_id, driver_code, driver_name, constructor_id,
                   position, position_text, grid, status,
                   COALESCE(fastest_lap_rank, -1), COALESCE(fastest_lap_seconds, -1)
            FROM season_results
            ORDER BY season, round, position
            """;

        var builder = ImmutableArray.CreateBuilder<RaceResultRow>(1024);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(new RaceResultRow(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetInt32(8),
                reader.GetString(9),
                reader.GetInt32(10) < 0 ? null : reader.GetInt32(10),
                reader.GetDouble(11) < 0 ? null : reader.GetDouble(11)));
        }

        return builder.ToImmutable();
    }

    /// <summary>Seasons whose classifications are already stored, oldest first.</summary>
    /// <remarks>
    /// Presence of rows is the resume marker: a season's write is one transaction, so a stored season is a whole season,
    /// and an interrupted backfill simply finds it absent next time.
    /// </remarks>
    public async Task<ImmutableArray<int>> ReadSeasonResultSeasonsAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT season FROM season_results ORDER BY season";

        var builder = ImmutableArray.CreateBuilder<int>(80);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            builder.Add(reader.GetInt32(0));
        }

        return builder.ToImmutable();
    }

    /// <summary>When one season's classifications were last written, or <see langword="null"/> when never.</summary>
    public async Task<DateTimeOffset?> ReadSeasonResultsFetchedAtAsync(
        int season,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT MAX(fetched_at) FROM season_results WHERE season = $season";
        command.Parameters.AddWithValue("$season", season);

        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

        return value is string text && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    /// <summary>Replaces one season's classifications.</summary>
    public async Task WriteSeasonResultsAsync(
        int season,
        ImmutableArray<RaceResultRow> rows,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var transaction = (SqliteTransaction)await connection
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var clear = connection.CreateCommand();
        clear.Transaction = transaction;
        clear.CommandText = "DELETE FROM season_results WHERE season = $season";
        clear.Parameters.AddWithValue("$season", season);
        await clear.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await using var insert = connection.CreateCommand();
        insert.Transaction = transaction;
        insert.CommandText =
            """
            INSERT INTO season_results (
                season, round, driver_id, driver_code, driver_name, constructor_id,
                position, position_text, grid, status, fastest_lap_rank, fastest_lap_seconds, fetched_at)
            VALUES (
                $season, $round, $driverId, $driverCode, $driverName, $constructorId,
                $position, $positionText, $grid, $status, $flRank, $flSeconds, $fetchedAt)
            """;

        var round = insert.Parameters.Add("$round", SqliteType.Integer);
        var driverId = insert.Parameters.Add("$driverId", SqliteType.Text);
        var driverCode = insert.Parameters.Add("$driverCode", SqliteType.Text);
        var driverName = insert.Parameters.Add("$driverName", SqliteType.Text);
        var constructorId = insert.Parameters.Add("$constructorId", SqliteType.Text);
        var position = insert.Parameters.Add("$position", SqliteType.Integer);
        var positionText = insert.Parameters.Add("$positionText", SqliteType.Text);
        var grid = insert.Parameters.Add("$grid", SqliteType.Integer);
        var status = insert.Parameters.Add("$status", SqliteType.Text);
        var fastestLapRank = insert.Parameters.Add("$flRank", SqliteType.Integer);
        var fastestLapSeconds = insert.Parameters.Add("$flSeconds", SqliteType.Real);
        insert.Parameters.AddWithValue("$season", season);
        insert.Parameters.AddWithValue("$fetchedAt", now.ToString("O", CultureInfo.InvariantCulture));

        foreach (var row in rows)
        {
            round.Value = row.Round;
            driverId.Value = row.DriverId;
            driverCode.Value = row.DriverCode;
            driverName.Value = row.DriverName;
            constructorId.Value = row.ConstructorId;
            position.Value = (object?)row.Position ?? DBNull.Value;
            positionText.Value = row.PositionText;
            grid.Value = (object?)row.Grid ?? DBNull.Value;
            status.Value = row.Status;
            fastestLapRank.Value = (object?)row.FastestLapRank ?? DBNull.Value;
            fastestLapSeconds.Value = (object?)row.FastestLapSeconds ?? DBNull.Value;

            await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads a cached lap chart body for one race, or null when it is absent, stale or unreadable.
    /// </summary>
    /// <remarks>
    /// The body is JSON of the rows and labels the chart was built from, not the chart itself: twelve paged requests
    /// are what this saves, and rebuilding the series from rows costs nothing.
    /// </remarks>
    public async Task<string?> ReadLapChartAsync(
        int season,
        int round,
        DateTimeOffset now,
        TimeSpan maxAge,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT body
            FROM lap_charts
            WHERE season = $season AND round = $round AND fetched_at >= $since
            """;
        command.Parameters.AddWithValue("$season", season);
        command.Parameters.AddWithValue("$round", round);
        command.Parameters.AddWithValue("$since", (now - maxAge).ToString("O", CultureInfo.InvariantCulture));

        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    /// <summary>Stores a race's lap chart body.</summary>
    public async Task WriteLapChartAsync(
        int season,
        int round,
        string body,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO lap_charts (season, round, body, fetched_at)
            VALUES ($season, $round, $body, $now)
            ON CONFLICT(season, round) DO UPDATE SET body = excluded.body, fetched_at = excluded.fetched_at
            """;
        command.Parameters.AddWithValue("$season", season);
        command.Parameters.AddWithValue("$round", round);
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$now", now.ToString("O", CultureInfo.InvariantCulture));

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads a cached pit-stop board for one season, or null when it is absent, stale or unreadable.</summary>
    /// <remarks>
    /// The body is JSON of the board's rows, not the rendered list: a cold board is one request per race of the season
    /// — twenty-four at Jolpica's pace, about three minutes — and formatting the rows again costs nothing.
    /// </remarks>
    public async Task<string?> ReadPitStopBoardAsync(
        int season,
        DateTimeOffset now,
        TimeSpan maxAge,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT body
            FROM pit_stop_boards
            WHERE season = $season AND fetched_at >= $since
            """;
        command.Parameters.AddWithValue("$season", season);
        command.Parameters.AddWithValue("$since", (now - maxAge).ToString("O", CultureInfo.InvariantCulture));

        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    /// <summary>Stores a season's pit-stop board body.</summary>
    public async Task WritePitStopBoardAsync(
        int season,
        string body,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO pit_stop_boards (season, body, fetched_at)
            VALUES ($season, $body, $now)
            ON CONFLICT(season) DO UPDATE SET body = excluded.body, fetched_at = excluded.fetched_at
            """;
        command.Parameters.AddWithValue("$season", season);
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$now", now.ToString("O", CultureInfo.InvariantCulture));

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads a cached career table for one driver, or null when it is absent or stale.</summary>
    /// <remarks>
    /// The body is JSON of the rows, not the rendered table: three paged requests are what this saves, and formatting the
    /// rows again costs nothing.
    /// </remarks>
    public async Task<string?> ReadDriverResultsAsync(
        string driverId,
        DateTimeOffset now,
        TimeSpan maxAge,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driverId);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT body
            FROM driver_results
            WHERE driver_id = $driver AND fetched_at >= $since
            """;
        command.Parameters.AddWithValue("$driver", driverId);
        command.Parameters.AddWithValue("$since", (now - maxAge).ToString("O", CultureInfo.InvariantCulture));

        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }

    /// <summary>Stores a driver's career table.</summary>
    public async Task WriteDriverResultsAsync(
        string driverId,
        string body,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driverId);
        ArgumentNullException.ThrowIfNull(body);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await EnsureSchemaAsync(connection, cancellationToken).ConfigureAwait(false);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO driver_results (driver_id, body, fetched_at)
            VALUES ($driver, $body, $now)
            ON CONFLICT(driver_id) DO UPDATE SET body = excluded.body, fetched_at = excluded.fetched_at
            """;
        command.Parameters.AddWithValue("$driver", driverId);
        command.Parameters.AddWithValue("$body", body);
        command.Parameters.AddWithValue("$now", now.ToString("O", CultureInfo.InvariantCulture));

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task EnsureSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"""
             CREATE TABLE IF NOT EXISTS champions (
                 season      INTEGER NOT NULL PRIMARY KEY,
                 driver      TEXT    NOT NULL,
                 constructor TEXT    NOT NULL,
                 points      REAL    NOT NULL,
                 wins        INTEGER NOT NULL,
                 fetched_at  TEXT    NOT NULL
             );
             CREATE TABLE IF NOT EXISTS circuit_winners (
                 circuit_id  TEXT    NOT NULL,
                 driver      TEXT    NOT NULL,
                 wins        INTEGER NOT NULL,
                 last_season INTEGER NOT NULL,
                 fetched_at  TEXT    NOT NULL,
                 PRIMARY KEY (circuit_id, driver)
             );
             CREATE TABLE IF NOT EXISTS race_vault (
                 season       INTEGER NOT NULL,
                 round        INTEGER NOT NULL,
                 race_name    TEXT    NOT NULL,
                 circuit_id   TEXT    NOT NULL,
                 circuit_name TEXT    NOT NULL,
                 country      TEXT    NOT NULL,
                 date         TEXT    NOT NULL,
                 winner       TEXT    NOT NULL,
                 constructor  TEXT    NOT NULL,
                 laps         INTEGER NOT NULL,
                 winning_time TEXT    NOT NULL,
                 fetched_at   TEXT    NOT NULL,
                 PRIMARY KEY (season, round)
             );
             CREATE TABLE IF NOT EXISTS driver_results (
                 driver_id  TEXT    NOT NULL PRIMARY KEY,
                 body       TEXT    NOT NULL,
                 fetched_at TEXT    NOT NULL
             );
             CREATE TABLE IF NOT EXISTS pit_stop_boards (
                 season INTEGER PRIMARY KEY,
                 body TEXT NOT NULL,
                 fetched_at TEXT NOT NULL
             );

             CREATE TABLE IF NOT EXISTS lap_charts (
                 season     INTEGER NOT NULL,
                 round      INTEGER NOT NULL,
                 body       TEXT    NOT NULL,
                 fetched_at TEXT    NOT NULL,
                 PRIMARY KEY (season, round)
             );
             CREATE TABLE IF NOT EXISTS season_poles (
                 season     INTEGER NOT NULL,
                 round      INTEGER NOT NULL,
                 driver     TEXT    NOT NULL,
                 fetched_at TEXT    NOT NULL,
                 PRIMARY KEY (season, round)
             );
             CREATE TABLE IF NOT EXISTS season_poles_sync (
                 season     INTEGER NOT NULL PRIMARY KEY,
                 fetched_at TEXT    NOT NULL
             );
             CREATE TABLE IF NOT EXISTS season_results (
                 season        INTEGER NOT NULL,
                 round         INTEGER NOT NULL,
                 driver_id     TEXT    NOT NULL,
                 driver_code   TEXT    NOT NULL,
                 driver_name   TEXT    NOT NULL,
                 constructor_id TEXT   NOT NULL,
                 position      INTEGER,
                 fastest_lap_rank    INTEGER,
                 fastest_lap_seconds REAL,
                 position_text TEXT    NOT NULL,
                 grid          INTEGER,
                 status        TEXT    NOT NULL,
                 fetched_at    TEXT    NOT NULL,
                 PRIMARY KEY (season, round, driver_id)
             );
             """;

        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);

        await MigrateAsync(connection, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Applies data corrections and stamps the version. Runs once per database.</summary>
    /// <summary>
    /// Adds a column only when the table exists and does not have it.
    /// </summary>
    /// <remarks>
    /// A fresh database gets the column from <c>CREATE TABLE</c> and an upgraded one needs the <c>ALTER</c>, so the check
    /// has to be the table's own description — a bare <c>ALTER</c> fails on every new install with "duplicate column".
    /// </remarks>
    private static async Task TryAddColumnAsync(
        SqliteConnection connection,
        string table,
        string column,
        string type,
        CancellationToken cancellationToken)
    {
        await using var inspect = connection.CreateCommand();
        inspect.CommandText = $"PRAGMA table_info({table})";

        await using var reader = await inspect.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var present = false;

        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
            {
                present = true;
                break;
            }
        }

        await reader.DisposeAsync().ConfigureAwait(false);

        if (present)
        {
            return;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {type}";
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task MigrateAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var version = connection.CreateCommand();
        version.CommandText = "PRAGMA user_version";
        var current = Convert.ToInt32(
            await version.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false),
            CultureInfo.InvariantCulture);

        if (current >= SchemaVersion)
        {
            return;
        }

        if (current < 7)
        {
            // v7: a result row carries the fastest-lap facts, so podiums and fastest laps can be counted from data the
            // archive already syncs. SQLite cannot add a column inside CREATE TABLE IF NOT EXISTS.
            await TryAddColumnAsync(connection, "season_results", "fastest_lap_rank", "INTEGER", cancellationToken)
                .ConfigureAwait(false);
            await TryAddColumnAsync(connection, "season_results", "fastest_lap_seconds", "REAL", cancellationToken)
                .ConfigureAwait(false);
        }

        // Steps are guarded by the version they belong to, not by "out of date": an additive bump must not replay a
        // destructive step from an older one.
        if (current < 3)
        {
            // v3: the Indianapolis 500 was championship-scoring until 1960 but is not a Grand Prix.
            await using var purge = connection.CreateCommand();
            purge.CommandText = "DELETE FROM race_vault WHERE circuit_id = 'indianapolis' AND season <= 1960";
            await purge.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var stamp = connection.CreateCommand();
        stamp.CommandText = $"PRAGMA user_version = {SchemaVersion}";
        await stamp.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
