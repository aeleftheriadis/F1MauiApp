using Microsoft.Data.Sqlite;

namespace F1App.Telemetry.Tests;

public sealed class NativeSqliteTests
{
    [Fact]
    public void NativeLibraryIsAtLeastThePatchedFloor()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "select sqlite_version()";
        var version = Version.Parse((string)command.ExecuteScalar()!);

        Assert.True(version >= new Version(3, 55, 0), $"native SQLite is {version}");
    }
}
