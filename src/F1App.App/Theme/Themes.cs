namespace F1App.Theme;

/// <summary>Which palette the app follows.</summary>
public enum ThemeMode
{
    /// <summary>Follow the operating system.</summary>
    System,

    /// <summary>Always light.</summary>
    Light,

    /// <summary>Always dark.</summary>
    Dark,
}

/// <summary>
/// The app's current palette, and the switch that changes it.
/// </summary>
/// <remarks>
/// <para>
/// Every screen here is built in C#, so there is no XAML resource dictionary to swap. The C# equivalent is
/// a palette swap plus a rebuild: <see cref="Current"/> answers with the palette for the effective theme,
/// screens are constructed from it, and <see cref="Changed"/> tells the open screens to build themselves
/// again. Nothing is cached per element, so there is no stale colour to chase.
/// </para>
/// <para>
/// The theme itself is applied through <c>UserAppTheme</c>, which is the supported way to override the OS;
/// <see cref="ThemeMode.System"/> sets <c>AppTheme.Unspecified</c> to follow it again. Android declares
/// <c>ConfigChanges.UiMode</c>, so an OS switch does not restart the activity.
/// </para>
/// </remarks>
public static class Themes
{
    private const string PreferenceKey = "theme_mode";

    private static ThemeMode _mode = ThemeMode.System;

    /// <summary>Raised after the palette changes, so open screens can rebuild.</summary>
    public static event EventHandler? Changed;

    /// <summary>The palette for the effective theme.</summary>
    public static Palette Current =>
        EffectiveTheme() == AppTheme.Light ? Palettes.Light : Palettes.Dark;

    /// <summary>The user's choice.</summary>
    public static ThemeMode Mode => _mode;

    /// <summary>True when the user explicitly picked light or dark.</summary>
    public static bool IsOverridden => _mode != ThemeMode.System;

    /// <summary>Loads the saved choice, applies it, and hooks the OS theme change. Call once at start-up.</summary>
    public static void Initialize()
    {
        _mode = Parse(Preferences.Get(PreferenceKey, nameof(ThemeMode.System)));

        // A dev override so both palettes can be exercised without touching settings.
        _mode = Environment.GetEnvironmentVariable("F1APP_THEME")?.ToLowerInvariant() switch
        {
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            _ => _mode,
        };

        Apply(_mode, persist: false);

        if (Application.Current is { } application)
        {
            application.RequestedThemeChanged += (_, _) =>
            {
                if (!IsOverridden)
                {
                    Changed?.Invoke(null, EventArgs.Empty);
                }
            };
        }
    }

    /// <summary>
    /// Rebuilds a page's content on every palette change, for as long as the page is on screen.
    /// </summary>
    /// <remarks>
    /// <see cref="Changed"/> is static, so a page that subscribes from its constructor and never
    /// unsubscribes is kept alive for the life of the app and goes on rebuilding its content after it has
    /// been closed - the whole "touch a view whose native peer is gone" failure family. Listening only
    /// between load and unload bounds it to the time the page can actually be seen. The flag makes a
    /// repeated Loaded event harmless.
    /// </remarks>
    public static void RebuildOnChange(ContentPage page, Func<View> build)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(build);

        EventHandler onChanged = (_, _) => page.Content = build();
        var listening = false;

        page.Loaded += (_, _) =>
        {
            if (listening)
            {
                return;
            }

            listening = true;
            Changed += onChanged;
        };

        page.Unloaded += (_, _) =>
        {
            Changed -= onChanged;
            listening = false;
        };
    }

    /// <summary>Applies a mode, persists it, and asks the open screens to rebuild.</summary>
    public static void Apply(ThemeMode mode, bool persist = true)
    {
        _mode = mode;

        if (persist)
        {
            Preferences.Set(PreferenceKey, mode.ToString());
        }

        if (Application.Current is { } application)
        {
            application.UserAppTheme = mode switch
            {
                ThemeMode.Light => AppTheme.Light,
                ThemeMode.Dark => AppTheme.Dark,
                _ => AppTheme.Unspecified,
            };
        }

        // Deferred by one turn of the dispatcher, and that is the fix for a crash, not a style choice. Apply is called
        // synchronously from the theme Picker's own SelectedIndexChanged (the binding writes ThemeIndex, whose setter
        // calls this), and every screen rebuilds by assigning page.Content - so raising Changed inline destroys the very
        // control whose event is still on the stack. On the emulator that leaves a picker that no longer opens after two
        // switches; on a device it takes the process down, because the Android view behind the Picker is disconnected
        // while its callback is still dispatching.
        if (MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke(null, EventArgs.Empty));
        }
        else
        {
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }

    private static AppTheme EffectiveTheme() => _mode switch
    {
        ThemeMode.Light => AppTheme.Light,
        ThemeMode.Dark => AppTheme.Dark,
        _ => Application.Current?.RequestedTheme ?? AppTheme.Dark,
    };

    private static ThemeMode Parse(string value) => value switch
    {
        nameof(ThemeMode.Light) => ThemeMode.Light,
        nameof(ThemeMode.Dark) => ThemeMode.Dark,
        _ => ThemeMode.System,
    };
}
