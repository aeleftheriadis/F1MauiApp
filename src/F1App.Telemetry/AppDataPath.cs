namespace F1App.Telemetry;

/// <summary>
/// Resolves the directory app data, logs and captures are written to.
/// </summary>
/// <remarks>
/// Debug builds honor <c>F1APP_DATA_DIR</c> so UI verification stays out of the signed-in owner's profile; Release
/// builds ignore the variable.
/// </remarks>
public static class AppDataPath
{
    /// <summary>Returns <paramref name="overrideDirectory"/> when non-blank in a Debug build, else the platform directory.</summary>
    public static string Resolve(string platformDirectory, string? overrideDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(platformDirectory);

#if DEBUG
        if (!string.IsNullOrWhiteSpace(overrideDirectory))
        {
            return overrideDirectory;
        }
#endif
        return platformDirectory;
    }
}
