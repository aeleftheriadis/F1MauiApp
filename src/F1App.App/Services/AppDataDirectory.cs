namespace F1App.Services;

/// <summary>The one app-data directory every store, log and capture uses.</summary>
public static class AppDataDirectory
{
    /// <summary>Environment variable that redirects app data in Debug builds.</summary>
    public const string OverrideVariable = "F1APP_DATA_DIR";

    /// <summary>Directory for the database, logs and captures; <c>F1APP_DATA_DIR</c> wins in Debug builds.</summary>
    public static string Current =>
        F1App.Telemetry.AppDataPath.Resolve(FileSystem.AppDataDirectory, Environment.GetEnvironmentVariable(OverrideVariable));
}
