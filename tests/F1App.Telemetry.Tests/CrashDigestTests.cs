using F1App.Telemetry.Diagnostics;

namespace F1App.Telemetry.Tests;

public sealed class CrashDigestTests
{
    private const string Entry = "2026-11-28T21:58:12.5000000+00:00";

    [Fact]
    public void FromLog_ReturnsNullWhenTheLogHasNoCrash()
    {
        var log = $"{Entry} INFO request ok\n{Entry} ERROR failed to load laps\n";

        Assert.Null(CrashDigest.FromLog(log));
    }

    [Fact]
    public void FromLog_ReturnsNullForAnEmptyLog()
    {
        Assert.Null(CrashDigest.FromLog(string.Empty));
        Assert.Null(CrashDigest.FromLog(null));
    }

    [Fact]
    public void FromLog_TakesTheMostRecentCrashAndStopsAtTheNextEntry()
    {
        var log = string.Join(
            '\n',
            $"{Entry} CRASH first one",
            "System.InvalidOperationException: first",
            "   at F1App.First()",
            $"{Entry} INFO ordinary entry after it",
            $"{Entry} UNOBSERVED second one",
            "System.TimeoutException: second",
            "   at F1App.Second()",
            $"{Entry} INFO later still");

        var digest = CrashDigest.FromLog(log);

        Assert.NotNull(digest);
        Assert.StartsWith($"{Entry} UNOBSERVED second one", digest, StringComparison.Ordinal);
        Assert.Contains("System.TimeoutException: second", digest, StringComparison.Ordinal);
        Assert.Contains("at F1App.Second()", digest, StringComparison.Ordinal);
        Assert.DoesNotContain("first", digest, StringComparison.Ordinal);
        Assert.DoesNotContain("later still", digest, StringComparison.Ordinal);
    }

    [Fact]
    public void FromLog_RemovesTheAccountNameFromAppDataPaths()
    {
        var log = string.Join(
            '\n',
            $"{Entry} CRASH writing failed",
            @"System.UnauthorizedAccessException: access to 'C:\Users\eleft\AppData\Local\f1\logs\app.log' is denied",
            "   at System.IO.File.AppendAllText(String path)");

        var digest = CrashDigest.FromLog(log);

        Assert.NotNull(digest);
        Assert.DoesNotContain("eleft", digest, StringComparison.Ordinal);
        Assert.Contains(@"%USERPROFILE%\AppData\Local\f1\logs\app.log", digest, StringComparison.Ordinal);
    }

    [Fact]
    public void Scrub_HandlesAllThreeHomePathShapes()
    {
        Assert.Equal(
            "%USERPROFILE%/data/x",
            CrashDigest.Scrub("/Users/ada/data/x"));
        Assert.Equal(
            "%USERPROFILE%/data/x",
            CrashDigest.Scrub("/home/ada/data/x"));
        Assert.Equal(
            @"%USERPROFILE%\data\x",
            CrashDigest.Scrub(@"D:\Users\ada\data\x"));
    }

    [Fact]
    public void Scrub_KeepsAndroidInstallPathsAndStillTakesOutAHomeDirectory()
    {
        // A native crash's path field is debug_meta.images[].code_file, filled from /proc/self/maps. The ~~… segment is
        // regenerated per install and the rest is the package name, so the path names the app, not the reader
        // (docs/research/2026-11-29-native-frames.md). Rewriting it would lose the frame's symbol source and gain nothing.
        const string Images = """
            "debug_meta":{"images":[
              {"type":"elf","code_file":"/data/app/~~8Qm3x7g2rN5c=/org.f1telemetry.companion-9Jd2kQ==/base.apk"},
              {"type":"elf","code_file":"/data/app/~~8Qm3x7g2rN5c=/org.f1telemetry.companion-9Jd2kQ==/lib/arm64/libmonosgen-2.0.so"},
              {"type":"elf","code_file":"/system/lib64/libc.so"}]}
            """;
        Assert.Equal(Images, CrashDigest.Scrub(Images));

        // Same field, a path that does carry an account name: the rule is the path shape, not the payload key.
        Assert.Equal(
            @"""debug_file"":""%USERPROFILE%\src\F1App.App.pdb""",
            CrashDigest.Scrub(@"""debug_file"":""C:\Users\eleft\src\F1App.App.pdb"""));
    }

    [Fact]
    public void FromLog_CapsAPathologicalTraceAndSaysItDid()
    {
        var log = $"{Entry} CRASH big\n" + string.Join('\n', Enumerable.Repeat("   at F1App.Frame()", 500));

        var digest = CrashDigest.FromLog(log, maxChars: 200);

        Assert.NotNull(digest);
        Assert.True(digest.Length <= 200, $"length was {digest.Length}");
        Assert.EndsWith("… (truncated)", digest, StringComparison.Ordinal);
        // the message survives the cap, because a truncated trace with no message is unreadable
        Assert.Contains("big", digest, StringComparison.Ordinal);
    }

    [Fact]
    public void FromLog_RejectsAnImpossiblySmallCap()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CrashDigest.FromLog("x", maxChars: 10));
    }
}
