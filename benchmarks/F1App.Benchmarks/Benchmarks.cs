using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;
using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Diagnostics;
using F1App.Telemetry.LiveFeed;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using Microsoft.Data.Sqlite;

namespace F1App.Benchmarks;

/// <summary>
/// The 20-car frame the timing hub sends, built once so the benchmark measures parsing rather than string building.
/// </summary>
/// <remarks>
/// The shape is the community-documented one the parser is written against
/// (<c>{"TimingData":{"Lines":{"44":{"Position":"1",…}}}}</c>), not a live capture — there is no live capture, which is
/// exactly what <see cref="TimingDataParser"/> says about itself.
/// </remarks>
public static class Payloads
{
    public static string TimingFrame(int cars = 20)
    {
        var builder = new StringBuilder("""{"TimingData":{"Lines":{""");

        for (var index = 1; index <= cars; index++)
        {
            if (index > 1)
            {
                builder.Append(',');
            }

            builder.Append(CultureInfo.InvariantCulture, $"\"{index}\":{{");
            builder.Append(CultureInfo.InvariantCulture, $"\"Position\":\"{index}\",");
            builder.Append(CultureInfo.InvariantCulture, $"\"NumberOfLaps\":{40 + index},");
            builder.Append(CultureInfo.InvariantCulture, $"\"LastLapTime\":{{\"Value\":\"1:{30 + index}.{index:000}\"}},");
            builder.Append(CultureInfo.InvariantCulture, $"\"InPit\":{(index % 7 == 0 ? "true" : "false")}");
            builder.Append('}');
        }

        return builder.Append("}}}").ToString();
    }

    /// <summary>128 drivers' worth of history and a mix of accepted and stale sequences.</summary>
    public static TelemetryFrame[] Frames(int count = 512)
    {
        var frames = new TelemetryFrame[count];
        var start = new DateTimeOffset(2026, 11, 28, 15, 0, 0, TimeSpan.Zero);

        for (var index = 0; index < count; index++)
        {
            frames[index] = new TelemetryFrame(
                DriverNumber: (index % 20) + 1,
                Sequence: index,
                Timestamp: start.AddMilliseconds(index * 250),
                SpeedKph: (short)(120 + (index % 200)),
                Gear: (byte)((index % 8) + 1),
                ThrottlePercent: (byte)(index % 100),
                Braking: index % 5 == 0,
                Rpm: (ushort)(9000 + (index % 4000)),
                Drs: (DrsState)(index % 4),
                X: 1000f + index,
                Y: 2000f - index);
        }

        return frames;
    }
}

/// <summary>Parsing the live-timing frame: the only JSON path on the ingest side.</summary>
[MemoryDiagnoser]
public class TimingParseBenchmarks
{
    private readonly string _frame = Payloads.TimingFrame();

    [Benchmark]
    public int ParseTwentyCars() => TimingDataParser.Parse(_frame).Length;

    [Benchmark]
    public int ParseEmptyFrame() => TimingDataParser.Parse("""{"TimingData":{"Lines":{}}}""").Length;
}

/// <summary>The latest-value store: one slot per driver, stale sequences rejected.</summary>
[MemoryDiagnoser]
public class SnapshotStoreBenchmarks
{
    private readonly TelemetryFrame[] _frames = Payloads.Frames();
    private readonly TelemetrySnapshotStore _store = new();
    private readonly TelemetryFrame[] _buffer = new TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber + 1];

    [Benchmark]
    public long Apply512Frames()
    {
        _store.Reset();

        for (var index = 0; index < _frames.Length; index++)
        {
            _store.TryApply(in _frames[index]);
        }

        return _store.AppliedCount;
    }

    [Benchmark]
    public int ReadIntoBuffer()
    {
        foreach (var frame in _frames)
        {
            _store.TryApply(in frame);
        }

        return _store.ReadInto(_buffer);
    }
}

/// <summary>The bounded FIFO behind the replay window.</summary>
[MemoryDiagnoser]
public class RingBufferBenchmarks
{
    private readonly RingBuffer<TelemetryFrame> _ring = new(256);
    private readonly TelemetryFrame[] _frames = Payloads.Frames(256);
    private readonly TelemetryFrame[] _destination = new TelemetryFrame[256];

    [Benchmark]
    public int FillAndCopy()
    {
        _ring.Clear();

        foreach (var frame in _frames)
        {
            _ring.Add(frame);
        }

        return _ring.CopyTo(_destination);
    }
}

/// <summary>Crash-log extraction and URL building — the two string paths a bug report walks.</summary>
[MemoryDiagnoser]
public class DiagnosticsBenchmarks
{
    private readonly string _log = BuildLog();

    [Benchmark]
    public string? DigestFromLog() => CrashDigest.FromLog(_log);

    [Benchmark]
    public string ScrubPath() =>
        CrashDigest.Scrub(@"   at F1App.Features.TrackMap.TrackMapPage.DrawMarkers(SKCanvas, Single, Single, Single) in C:\Users\eleft\projects\f1\TrackMapPage.cs:line 325");

    [Benchmark]
    public Uri BuildIssueUri() =>
        IssueReport.BuildUri(IssueKind.Bug, "Track markers are missing after a replay", new string('x', 1200));

    private static string BuildLog()
    {
        var builder = new StringBuilder();

        for (var index = 0; index < 40; index++)
        {
            builder.Append(CultureInfo.InvariantCulture, $"2026-11-28T21:58:{index:00}.0000000+00:00 INFO request {index} ok\n");
        }

        builder.Append("2026-11-28T21:59:00.0000000+00:00 CRASH draw failed\n");
        builder.Append("System.InvalidOperationException: boom\n");

        for (var index = 0; index < 30; index++)
        {
            builder.Append(CultureInfo.InvariantCulture, $"   at F1App.Visuals.TrackRenderer.Frame{index}(SKCanvas canvas)\n");
        }

        return builder.ToString();
    }
}

/// <summary>The payload cache, warm and cold — the difference the design leans on (ADR-020).</summary>
[MemoryDiagnoser]
public class PayloadCacheBenchmarks
{
    private string? _databasePath;

    [GlobalSetup]
    public void Setup() =>
        _databasePath = Path.Combine(Path.GetTempPath(), $"f1app-bench-{Guid.NewGuid():N}.db");

    [GlobalCleanup]
    public void Cleanup()
    {
        if (_databasePath is null)
        {
            return;
        }

        // Microsoft.Data.Sqlite pools connections by default, so the file is still held when the benchmark ends. Without
        // this the delete throws IOException, the process exits non-zero, and BDN throws the whole result away as "No
        // Workload Results" - which is exactly what happened before this line existed.
        SqliteConnection.ClearAllPools();

        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
            // A leftover temp file is not worth failing a benchmark over.
        }
    }

    // Blocked rather than `async Task` on purpose: BDN reported NA for the Task-returning versions under both the Dry and
    // Short jobs (cold-start strategy), and an unmeasurable benchmark is worse than a slightly inflated one. The constant
    // cost of GetResult() on an already-completed task is part of every number below.
    [Benchmark]
    public string? ReadMiss()
    {
        var cache = new SqlitePayloadCache(_databasePath!);
        return cache.ReadAsync($"missing?a={Guid.NewGuid():N}", DateTimeOffset.UtcNow, TimeSpan.FromHours(1), CancellationToken.None)
            .GetAwaiter().GetResult();
    }

    [Benchmark]
    public string? WriteThenReadHit()
    {
        var cache = new SqlitePayloadCache(_databasePath!);
        var now = DateTimeOffset.UtcNow;
        var key = $"hit?a={Guid.NewGuid():N}";

        cache.WriteAsync(key, """[{"session_key":9472}]""", now, CancellationToken.None).GetAwaiter().GetResult();
        return cache.ReadAsync(key, now.AddMinutes(1), TimeSpan.FromHours(1), CancellationToken.None)
            .GetAwaiter().GetResult();
    }
}

/// <summary>The shared pause gate's state transitions: one pair per UI toggle, not a per-frame path.</summary>
[MemoryDiagnoser]
public class ReplayPauseGateBenchmarks
{
    private readonly ReplayPauseGate _gate = new();

    [Benchmark]
    public bool PauseThenResume()
    {
        _gate.Pause();
        _gate.Resume();
        return _gate.IsPaused;
    }
}
