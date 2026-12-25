namespace F1App.Services;

/// <summary>
/// User preferences that survive a restart.
/// </summary>
/// <remarks>
/// Only settings that change behaviour belong here. The live-feed switch defaults to off: the source it
/// enables is undocumented and outside the project's open-API rule, so it is opt-in per install.
/// </remarks>
public sealed class AppSettings
{
    private const string LiveFeedKey = "official_live_feed_enabled";
    private const string SessionNotificationsKey = "session_notifications_enabled";
    private const string CrashReportsKey = "crash_reports_enabled";
    private const string GatewayAddressKey = "blacktop_gateway_address";
    private const string GatewayTokenKey = "blacktop_gateway_token";

    private string? _gatewayToken;

    /// <summary>Whether the unofficial Formula 1 live-timing feed may be used.</summary>
    public bool LiveFeedEnabled
    {
        get => Preferences.Get(LiveFeedKey, false);
        set => Preferences.Set(LiveFeedKey, value);
    }

    /// <summary>
    /// Whether the reader opted in to local reminders 15 minutes before published sessions. Off by default;
    /// the coordinator schedules only from the loaded timetable and cancels everything when turned off.
    /// </summary>
    public bool SessionNotificationsEnabled
    {
        get => Preferences.Get(SessionNotificationsKey, false);
        set => Preferences.Set(SessionNotificationsKey, value);
    }

    /// <summary>Whether an unhandled exception may be sent to the build's crash-reporting project.</summary>
    /// <remarks>
    /// Defaults to on, because a crash nobody hears about is the failure mode this exists to fix — but only when the
    /// build actually carries a DSN. It is a preference rather than a promise: the toggle is shown wherever the build can
    /// report at all, and it is read at crash time, so turning it off takes effect without a restart.
    /// </remarks>
    public bool SendCrashReports
    {
        get => Preferences.Get(CrashReportsKey, true);
        set => Preferences.Set(CrashReportsKey, value);
    }

    /// <summary>
    /// Base address of a gateway the reader runs themselves, e.g. <c>https://name.workers.dev</c>; empty means none.
    /// </summary>
    /// <remarks>
    /// Blacktop needs <c>x-api-key</c> and this app ships no key, so the only way to its timetable is a Worker the
    /// reader deploys (<c>tools/blacktop-proxy</c>) and whose token they paste in beside this address. The address
    /// points at that Worker, never at the provider: the provider key stays on the server.
    /// </remarks>
    public string GatewayAddress
    {
        get => Preferences.Get(GatewayAddressKey, string.Empty);
        set => Preferences.Set(GatewayAddressKey, value?.Trim() ?? string.Empty);
    }

    /// <summary>The reader's own <c>x-proxy-token</c> for that gateway; empty means none.</summary>
    /// <remarks>
    /// <see cref="SecureStorage"/>, not <see cref="Preferences"/>: this token is the only thing between the reader's
    /// 250 provider requests a day and anyone who copies it, and Preferences is plain text in app storage. The store
    /// has no synchronous read while the client and the Entry are built and bound synchronously, so the value is read
    /// once and kept in memory. A store that is unavailable reads as "no gateway" rather than crashing, and a failed
    /// write leaves the value in memory for the next edit to retry; the address is unaffected because it is not secret
    /// and stays in Preferences.
    /// </remarks>
    public string GatewayToken
    {
        get => _gatewayToken ??= ReadGatewayToken();
        set
        {
            var token = value?.Trim() ?? string.Empty;
            _gatewayToken = token;

            try
            {
                if (token.Length == 0)
                {
                    SecureStorage.Default.Remove(GatewayTokenKey);
                }
                else
                {
                    SecureStorage.Default.SetAsync(GatewayTokenKey, token).GetAwaiter().GetResult();
                }
            }
            catch (Exception)
            {
                // A store that refuses the write must not take the app down with it.
            }
        }
    }

    private static string ReadGatewayToken()
    {
        try
        {
            var stored = SecureStorage.Default.GetAsync(GatewayTokenKey).GetAwaiter().GetResult();
            if (!string.IsNullOrEmpty(stored))
            {
                return stored;
            }

            // Earlier builds wrote this token to Preferences; move it instead of leaving a plain copy behind.
            var legacy = Preferences.Get(GatewayTokenKey, string.Empty);
            if (legacy.Length == 0)
            {
                return string.Empty;
            }

            SecureStorage.Default.SetAsync(GatewayTokenKey, legacy).GetAwaiter().GetResult();
            Preferences.Remove(GatewayTokenKey);
            return legacy;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
