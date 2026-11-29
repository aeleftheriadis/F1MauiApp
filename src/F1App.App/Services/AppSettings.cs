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
    private const string CrashReportsKey = "crash_reports_enabled";
    private const string GatewayAddressKey = "blacktop_gateway_address";
    private const string GatewayTokenKey = "blacktop_gateway_token";

    /// <summary>Whether the unofficial Formula 1 live-timing feed may be used.</summary>
    public bool LiveFeedEnabled
    {
        get => Preferences.Get(LiveFeedKey, false);
        set => Preferences.Set(LiveFeedKey, value);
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
    public string GatewayToken
    {
        get => Preferences.Get(GatewayTokenKey, string.Empty);
        set => Preferences.Set(GatewayTokenKey, value?.Trim() ?? string.Empty);
    }
}
