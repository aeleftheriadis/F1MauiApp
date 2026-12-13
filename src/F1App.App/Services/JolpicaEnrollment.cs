using F1App.Telemetry.Providers;

namespace F1App.Services;

/// <summary>Device-local credential bound to the configured Jolpica HTTPS origin.</summary>
public sealed class JolpicaEnrollment(Uri origin, ISecureStorage storage)
{
    private const string StorageKey = "jolpica_alpha_enrollment";
    private readonly string _originPrefix = origin.AbsoluteUri + "\n";
    private volatile bool _disabled;

    public async Task<string?> ReadKeyAsync()
    {
        try
        {
            return await ReadStoredKeyAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Some platforms throw after restoring encrypted settings without their original keystore.
            return null;
        }
    }

    public async Task<bool> IsEnrolledAsync() => await ReadStoredKeyAsync().ConfigureAwait(false) is not null;

    public async Task SaveAsync(string key)
    {
        _disabled = true;
        await storage.SetAsync(StorageKey, _originPrefix + key).ConfigureAwait(false);
        _disabled = false;
    }

    public async Task ClearAsync()
    {
        _disabled = true;
        if (!storage.Remove(StorageKey) && await storage.GetAsync(StorageKey).ConfigureAwait(false) is not null)
        {
            throw new InvalidOperationException("Could not remove Jolpica enrollment.");
        }
    }

    private async Task<string?> ReadStoredKeyAsync()
    {
        var entry = _disabled ? null : await storage.GetAsync(StorageKey).ConfigureAwait(false);
        var key = entry?.StartsWith(_originPrefix, StringComparison.Ordinal) == true ? entry[_originPrefix.Length..] : null;
        return !_disabled && JolpicaSnapshotClient.IsValidKey(key) ? key : null;
    }
}
