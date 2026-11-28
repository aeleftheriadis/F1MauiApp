using System.Reflection;
using F1App.Telemetry.Diagnostics;

namespace F1App.Telemetry.Tests;

public sealed class BuildMetadataTests
{
    // Comes from <AssemblyMetadata Include="TestKey" Value="test-value" /> in this project file, so the reader is
    // exercised against a real attribute rather than a stand-in for one.
    [Fact]
    public void Read_FindsAValueBakedIntoTheAssembly()
    {
        Assert.Equal("test-value", BuildMetadata.Read("TestKey", typeof(BuildMetadataTests).Assembly));
    }

    [Fact]
    public void Read_ReturnsNullForAKeyTheBuildDidNotSet()
    {
        // The whole point: a build without the property has no DSN, which is what makes "sends nothing" the default.
        Assert.Null(BuildMetadata.Read("SentryDsn", typeof(BuildMetadataTests).Assembly));
    }

    [Fact]
    public void Read_IsCaseSensitiveLikeTheAttributeKey()
    {
        Assert.Null(BuildMetadata.Read("testkey", typeof(BuildMetadataTests).Assembly));
    }

    [Fact]
    public void Read_RejectsAnEmptyKeyOrAMissingAssembly()
    {
        Assert.Throws<ArgumentException>(() => BuildMetadata.Read("  ", Assembly.GetExecutingAssembly()));
        Assert.Throws<ArgumentNullException>(() => BuildMetadata.Read("TestKey", null!));
    }
}
