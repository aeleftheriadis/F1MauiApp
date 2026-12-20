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
            ApplyControlStyles(application);
            application.RequestedThemeChanged += (_, _) =>
            {
                if (!IsOverridden)
                {
                    RaiseChanged();
                }
            };
        }
    }

    /// <summary>Applies the shared focus, press and disabled states to every app-owned button.</summary>
    private static void ApplyControlStyles(Application application)
    {
        var palette = Current;
        application.Resources.Clear();

        var button = new Style(typeof(Button));
        button.Setters.Add(new Setter
        {
            Property = VisualStateManager.VisualStateGroupsProperty,
            Value = StateGroups(
                Button.BackgroundColorProperty,
                Button.BorderColorProperty,
                Button.BorderWidthProperty,
                Button.TextColorProperty,
                palette),
        });
        application.Resources.Add(button);

        var imageButton = new Style(typeof(ImageButton));
        imageButton.Setters.Add(new Setter
        {
            Property = VisualStateManager.VisualStateGroupsProperty,
            Value = StateGroups(
                ImageButton.BackgroundColorProperty,
                ImageButton.BorderColorProperty,
                ImageButton.BorderWidthProperty,
                text: null,
                palette),
        });
        application.Resources.Add(imageButton);
    }

    private static VisualStateGroupList StateGroups(
        BindableProperty background,
        BindableProperty borderColor,
        BindableProperty borderWidth,
        BindableProperty? text,
        Palette palette)
    {
        var common = new VisualStateGroup { Name = "CommonStates" };
        var normal = new VisualState { Name = "Normal" };
        var focused = new VisualState { Name = "Focused" };
        focused.Setters.Add(new Setter { Property = borderColor, Value = palette.LiveText });
        focused.Setters.Add(new Setter { Property = borderWidth, Value = 2d });

        var pointer = new VisualState { Name = "PointerOver" };
        pointer.Setters.Add(new Setter { Property = borderColor, Value = palette.TeleCyan });
        pointer.Setters.Add(new Setter { Property = borderWidth, Value = 2d });

        var pressed = new VisualState { Name = "Pressed" };
        pressed.Setters.Add(new Setter { Property = background, Value = palette.Live });
        if (text is not null)
        {
            // White on the red fill in both themes; the light palette's dark TextPrimary fails contrast on red.
            pressed.Setters.Add(new Setter { Property = text, Value = Colors.White });
        }

        var disabled = new VisualState { Name = "Disabled" };
        disabled.Setters.Add(new Setter { Property = VisualElement.OpacityProperty, Value = 0.45d });

        common.States.Add(normal);
        common.States.Add(pointer);
        common.States.Add(focused);
        common.States.Add(pressed);
        common.States.Add(disabled);

        var groups = new VisualStateGroupList { common };
        return groups;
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

        var renderedPalette = Current;
        EventHandler onChanged = (_, _) =>
        {
            var palette = Current;
            if (ReferenceEquals(palette, renderedPalette))
            {
                return;
            }

            renderedPalette = palette;
            page.BackgroundColor = palette.Background;
            page.Content = build();
        };
        var listening = false;

        // A cached page may have missed the event while detached from the window.
        page.Appearing += onChanged;

        page.Loaded += (_, _) =>
        {
            if (listening)
            {
                return;
            }

            listening = true;
            Changed += onChanged;
            onChanged(null, EventArgs.Empty);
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

        RaiseChanged();
    }

    /// <summary>Asks every open screen to rebuild, one turn of the dispatcher later.</summary>
    /// <remarks>
    /// <para>
    /// Both paths go through here so that the rebuild never runs while a control's own event is still on the Java stack
    /// — a theme is chosen in the theme <c>Picker</c>'s dialog callback, which writes <c>SelectedIndex</c>, which reaches
    /// <c>SettingsViewModel.ThemeIndex</c>, which calls <see cref="Apply"/>. Assigning <c>page.Content</c> from inside
    /// that callback is a hazard even when it works.
    /// </para>
    /// <para>
    /// <b>It is not, however, what crashed the app on 2026-11-29.</b> That was measured: the process died with
    /// <c>IllegalStateException: The specified child already has a parent</c> thrown from
    /// <c>BorderHandler.UpdateContent</c>, because the Season hub kept its hero <c>Image</c> in a field and re-parented it
    /// into a fresh <c>Border</c> on every rebuild without detaching it. Switching the theme is what triggered the
    /// rebuild; the rebuild was the bug. Deferring here changed nothing about it — this was tried first, twice, and the
    /// crash survived both — so the deferral stays as the safe ordering, not as the fix.
    /// </para>
    /// <para>
    /// <c>DispatchDelayed</c> rather than <c>MainThread.BeginInvokeOnMainThread</c>: the latter runs the action
    /// immediately when the caller is already on the main thread, which is exactly this case.
    /// </para>
    /// </remarks>
    private static void RaiseChanged()
    {
        // DispatchDelayed, not BeginInvokeOnMainThread: the latter RUNS THE ACTION IMMEDIATELY when the caller is
        // already on the main thread, which is exactly the case here - a theme picker's dialog callback on the UI
        // thread. So the "deferral" was no deferral at all, and the rebuild still ran inside the listener. Going
        // through the platform looper with a delay is what actually puts it after the callback has returned.
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
            {
                if (Application.Current is { } application)
                {
                    ApplyControlStyles(application);
                }

                Changed?.Invoke(null, EventArgs.Empty);
            });
        }
        else
        {
            if (Application.Current is { } application)
            {
                ApplyControlStyles(application);
            }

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
