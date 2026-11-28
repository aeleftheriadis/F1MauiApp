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
}
