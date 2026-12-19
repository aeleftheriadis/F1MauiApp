using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Bundled F1DB classification, qualifying and pit-stop detail for the offline Archive.</summary>
/// <remarks>
/// Static data only: the version is pinned and verified by the generator. Lookup is by UTC race date (the
/// verified join used by the Archive seed), with season/round as a fallback when no date is supplied.
/// </remarks>
public sealed class RaceArchiveDetails
{
    private readonly Dictionary<(int Season, DateOnly Date), ArchiveDetailRace> _byDate;
    private readonly Dictionary<(int Season, int Round), ArchiveDetailRace> _byRound;

    private RaceArchiveDetails(string version, ImmutableArray<ArchiveDetailRace> races)
    {
        Version = version;
        Races = races;
        _byDate = new Dictionary<(int, DateOnly), ArchiveDetailRace>(races.Length);
        _byRound = new Dictionary<(int, int), ArchiveDetailRace>(races.Length);
        foreach (var race in races)
        {
            _byDate[(race.Season, race.Date)] = race;
            _byRound[(race.Season, race.Round)] = race;
        }
    }

    /// <summary>An unavailable bundle; every lookup is a miss.</summary>
    public static RaceArchiveDetails Empty { get; } = new("v0.0.0", []);

    /// <summary>The F1DB release tag.</summary>
    public string Version { get; }

    /// <summary>The bundled races in chronological order.</summary>
    internal ImmutableArray<ArchiveDetailRace> Races { get; }

    /// <summary>Number of races in the bundle.</summary>
    public int RaceCount => Races.Length;

    /// <summary>Loads the shipped resource without consulting the network.</summary>
    public static RaceArchiveDetails? LoadBundled()
    {
        using var resource = typeof(RaceArchiveDetails).Assembly
            .GetManifestResourceStream("F1App.Facts.F1DbArchiveDetail");
        return Read(resource);
    }

    /// <summary>Reads a gzip detail asset without taking ownership of the stream; invalid content is ignored.</summary>
    public static RaceArchiveDetails? Read(Stream? resource)
    {
        if (resource is null)
        {
            return null;
        }

        try
        {
            using var gzip = new GZipStream(resource, CompressionMode.Decompress, leaveOpen: true);
            var payload = JsonSerializer.Deserialize(gzip, ArchiveDetailJsonContext.Default.ArchiveDetailPayload);
            if (payload is not { Version: { Length: > 1 } version, Races: { Length: > 0 } rows }
                || version[0] != 'v' || !System.Version.TryParse(version.AsSpan(1), out _))
            {
                return null;
            }

            var races = ImmutableArray.CreateBuilder<ArchiveDetailRace>(rows.Length);
            var dates = new HashSet<(int, DateOnly)>();
            var rounds = new HashSet<(int, int)>();
            DateOnly previous = default;
            foreach (var race in rows)
            {
                if (race is null || race.Season < 1950 || race.Date.Year != race.Season || race.Date <= previous
                    || race.Round < 1 || !dates.Add((race.Season, race.Date)) || !rounds.Add((race.Season, race.Round))
                    || string.IsNullOrWhiteSpace(race.RaceName) || string.IsNullOrWhiteSpace(race.CircuitName)
                    || race.Classification is not { Length: > 0 } classification
                    || race.Qualifying is not { Length: >= 0 } qualifying
                    || race.PitStops is not { Length: >= 0 } pitStops
                    || !ValidClassification(classification) || !ValidQualifying(qualifying) || !ValidPitStops(pitStops))
                {
                    return null;
                }

                previous = race.Date;
                races.Add(race);
            }

            return new RaceArchiveDetails(version, races.MoveToImmutable());
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or IOException)
        {
            return null;
        }
    }

    /// <summary>True when the bundle covers this season/date.</summary>
    public bool Covers(int season, DateOnly raceDate) => _byDate.ContainsKey((season, raceDate));

    /// <summary>Returns the bundled detail for a season/date, or null when absent.</summary>
    public RaceDetail? Find(int season, DateOnly? raceDate, int round)
    {
        ArchiveDetailRace? race = null;
        if (raceDate is { } date && date != default)
        {
            _byDate.TryGetValue((season, date), out race);
        }
        else if (round > 0)
        {
            _byRound.TryGetValue((season, round), out race);
        }

        return race is null ? null : ToDomain(race);
    }

    private RaceDetail ToDomain(ArchiveDetailRace race) => new(
        race.Season,
        race.Round,
        race.RaceName,
        race.CircuitName,
        race.Date,
        race.Classification.Select(static row => new RaceClassificationRow(
            row.Position, row.Driver, row.Constructor, row.Grid, row.Laps, row.Points, row.Status))
            .ToImmutableArray(),
        race.Qualifying.Select(static row => new RaceQualifyingRow(
            row.Position, row.Driver, row.Q1, row.Q2, row.Q3))
            .ToImmutableArray(),
        race.PitStops.Select(static row => new RacePitStopRow(
            row.Driver, row.Lap, row.Stop, row.Seconds))
            .ToImmutableArray())
    {
        Source = $"F1DB {Version} · CC BY 4.0",
    };

    private static bool ValidClassification(ArchiveDetailClassification[] rows)
    {
        foreach (var row in rows)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.Position) || string.IsNullOrWhiteSpace(row.Driver)
                || string.IsNullOrWhiteSpace(row.Constructor) || string.IsNullOrWhiteSpace(row.Status)
                || row.Laps is < 0 || row.Points < 0 || double.IsNaN(row.Points) || double.IsInfinity(row.Points))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValidQualifying(ArchiveDetailQualifying[] rows)
    {
        foreach (var row in rows)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.Position) || string.IsNullOrWhiteSpace(row.Driver))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValidPitStops(ArchiveDetailPitStop[] rows)
    {
        foreach (var row in rows)
        {
            if (row is null || string.IsNullOrWhiteSpace(row.Driver)
                || row.Lap is not { } lap || lap <= 0 || row.Stop is not { } stop || stop <= 0
                || (row.Seconds is { } seconds && (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))))
            {
                return false;
            }
        }

        return true;
    }
}

internal sealed record ArchiveDetailPayload(string Version, ArchiveDetailRace[] Races);

internal sealed record ArchiveDetailRace(
    int Season,
    int Round,
    DateOnly Date,
    string RaceName,
    string CircuitName,
    ArchiveDetailClassification[] Classification,
    ArchiveDetailQualifying[] Qualifying,
    ArchiveDetailPitStop[] PitStops);

internal sealed record ArchiveDetailClassification(
    string Position,
    string Driver,
    string Constructor,
    int? Grid,
    int? Laps,
    double Points,
    string Status);

internal sealed record ArchiveDetailQualifying(
    string Position,
    string Driver,
    string Q1,
    string Q2,
    string Q3);

internal sealed record ArchiveDetailPitStop(
    string Driver,
    int? Lap,
    int? Stop,
    double? Seconds);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(ArchiveDetailPayload))]
internal sealed partial class ArchiveDetailJsonContext : JsonSerializerContext;
