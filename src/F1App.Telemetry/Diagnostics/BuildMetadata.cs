using System.Reflection;

namespace F1App.Telemetry.Diagnostics;

/// <summary>
/// Reads values that are baked into a build rather than stored in source: the DSN for crash reporting, today.
/// </summary>
/// <remarks>
/// The alternative — a constant in a source file — would put a working ingestion endpoint in the public repository and
/// make rotating it a code change. As an assembly metadata attribute it comes from the build, so CI can inject it from a
/// secret and a build without the property simply has no DSN, which is what makes "sends nothing anywhere" true by
/// default rather than by promise.
/// </remarks>
public static class BuildMetadata
{
    /// <summary>The value of <c>&lt;AssemblyMetadata Include="key" Value="…" /&gt;</c>, or <c>null</c> if absent.</summary>
    /// <param name="key">Attribute key, case-sensitive as written in the csproj.</param>
    /// <param name="assembly">The assembly to read. Pass the app's own assembly explicitly: the entry assembly is not a
    /// reliable answer on every MAUI platform.</param>
    public static string? Read(string key, Assembly assembly)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(assembly);

        foreach (var attribute in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
        {
            if (string.Equals(attribute.Key, key, StringComparison.Ordinal))
            {
                return string.IsNullOrWhiteSpace(attribute.Value) ? null : attribute.Value.Trim();
            }
        }

        return null;
    }
}
