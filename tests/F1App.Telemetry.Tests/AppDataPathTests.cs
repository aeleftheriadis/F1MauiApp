namespace F1App.Telemetry.Tests;

public sealed class AppDataPathTests
{
    [Fact]
    public void OverrideWinsOnlyInDebugAndBlankFallsBack()
    {
        const string platform = "owner-app-data";
        const string isolated = "isolated-app-data";

        var expected = isolated;
#if !DEBUG
        expected = platform;
#endif
        Assert.Equal(expected, AppDataPath.Resolve(platform, isolated));
        Assert.Equal(platform, AppDataPath.Resolve(platform, null));
        Assert.Equal(platform, AppDataPath.Resolve(platform, "  "));
    }
}
