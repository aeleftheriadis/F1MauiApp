using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using F1App.Telemetry.LiveFeed;

namespace F1App.Telemetry.Tests;

public sealed class TimingDataParserAllocationTests
{
    [Fact]
    public void ParsingTwentyCarsStaysWithinTheAllocationBudget()
    {
        var frame = Frame(20);
        for (var index = 0; index < 8; index++)
        {
            TimingDataParser.Parse(frame);
        }

        var results = new ImmutableArray<LiveStanding>[16];
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < results.Length; index++)
        {
            results[index] = TimingDataParser.Parse(frame);
        }

        var bytesPerFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / results.Length;
        Assert.All(results, static result => Assert.Equal(20, result.Length));
        Assert.True(
            bytesPerFrame <= 3072,
            $"parsing a 20-car frame allocated {bytesPerFrame} B/frame; budget is 3072 B (measured 2512 B before this guard)");
    }

    [Fact]
    public void ParsingAnEmptyFrameStaysWithinTheAllocationBudget()
    {
        const string Frame = "{}";
        for (var index = 0; index < 8; index++)
        {
            TimingDataParser.Parse(Frame);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var parsed = TimingDataParser.Parse(Frame);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Empty(parsed);
        Assert.True(bytes <= 512, $"an empty frame allocated {bytes} B; budget is 512 B (measured 72 B before this guard)");
    }

    private static string Frame(int cars)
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
}
