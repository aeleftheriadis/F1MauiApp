using System.Collections.Immutable;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Published F1DB race winners compiled into the app, used only by Archive.</summary>
public sealed class RaceArchiveSeed
{
    private RaceArchiveSeed(string version, ImmutableArray<ArchivedRace> races)
    {
        Version = version;
        Races = races;
        Through = races[^1].Date;
    }

    /// <summary>The F1DB release tag.</summary>
    public string Version { get; }

    /// <summary>The last race date included in the seed.</summary>
    public DateOnly Through { get; }

    /// <summary>The bundled races in chronological order.</summary>
    public ImmutableArray<ArchivedRace> Races { get; }

    /// <summary>Loads the shipped resource without consulting the network.</summary>
    public static RaceArchiveSeed? LoadBundled()
    {
        using var resource = typeof(RaceArchiveSeed).Assembly.GetManifestResourceStream("F1App.Facts.F1DbArchive");
        return Read(resource);
    }

    /// <summary>Reads a gzip seed without taking ownership of the stream. Invalid content is ignored.</summary>
    public static RaceArchiveSeed? Read(Stream? resource)
    {
        if (resource is null)
        {
            return null;
        }

        try
        {
            using var gzip = new GZipStream(resource, CompressionMode.Decompress, leaveOpen: true);
            var seed = JsonSerializer.Deserialize(gzip, ArchiveSeedJsonContext.Default.ArchiveSeedPayload);
            if (seed is not { Version: { Length: > 1 } version, Races: { Length: > 0 } rows }
                || version[0] != 'v' || !System.Version.TryParse(version.AsSpan(1), out _)
                || rows[0]?.Season != 1950)
            {
                return null;
            }

            var races = ImmutableArray.CreateBuilder<ArchivedRace>(rows.Length);
            var rounds = new HashSet<(int, int)>();
            DateOnly previous = default;
            foreach (var row in rows)
            {
                if (row is null || row.Date <= previous || !HasRaceIdentity(row, rounds)
                    || row.Winners is not { Length: > 0 } winners || !HasWinnerDetails(winners))
                {
                    return null;
                }

                previous = row.Date;
                races.Add(new ArchivedRace(row.Season, row.Round, row.RaceName, row.CircuitId,
                    row.CircuitName, row.Country, row.Date, winners[0].Driver, winners[0].Constructor,
                    row.Laps, row.WinningTime ?? string.Empty)
                {
                    IsSeeded = true,
                    CoWinners = winners.Length > 1 ? [.. winners.AsSpan(1)] : [],
                });
            }

            return new RaceArchiveSeed(version, races.MoveToImmutable());
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or IOException)
        {
            return null;
        }
    }

    private static bool HasRaceIdentity(ArchiveSeedRow row, HashSet<(int, int)> rounds) =>
        row.Season == row.Date.Year && row.Round > 0 && row.Laps > 0
        && !string.IsNullOrWhiteSpace(row.RaceName) && !string.IsNullOrWhiteSpace(row.CircuitId)
        && !string.IsNullOrWhiteSpace(row.CircuitName) && !string.IsNullOrWhiteSpace(row.Country)
        && rounds.Add((row.Season, row.Round));

    private static bool HasWinnerDetails(ArchiveWinner[] winners)
    {
        foreach (var winner in winners)
        {
            if (winner is null || string.IsNullOrWhiteSpace(winner.Driver) || string.IsNullOrWhiteSpace(winner.Constructor))
            {
                return false;
            }
        }

        return true;
    }
}

internal sealed record ArchiveSeedPayload(string Version, ArchiveSeedRow[] Races);

internal sealed record ArchiveSeedRow(int Season, int Round, DateOnly Date, string RaceName, string CircuitId,
    string CircuitName, string Country, int Laps, string? WinningTime, ArchiveWinner[] Winners);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(ArchiveSeedPayload))]
internal sealed partial class ArchiveSeedJsonContext : JsonSerializerContext;
