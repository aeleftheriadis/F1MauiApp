using F1App.Telemetry.News;
using F1App.Theme;

namespace F1App.Features.Settings;

/// <summary>Settings and an honest list of where the data comes from.</summary>
public sealed class SettingsPage : ContentPage
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Settings";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);
        A11y.WatchStatus(_viewModel, nameof(SettingsViewModel.Observation), () => _viewModel.Observation);
        A11y.WatchStatus(_viewModel, nameof(SettingsViewModel.JolpicaKeyStatus), () => _viewModel.JolpicaKeyStatus);
        A11y.WatchStatus(_viewModel, nameof(SettingsViewModel.SessionNotificationsStatus), () => _viewModel.SessionNotificationsStatus);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.RefreshSessionNotificationsStatus();
        if (_viewModel.HasJolpicaEnrollment)
        {
            _viewModel.RefreshJolpicaKeyStatusCommand.Execute(null);
        }
    }

    protected override void OnDisappearing()
    {
        _viewModel.JolpicaKeyInput = null;
        base.OnDisappearing();
    }

    private View BuildContent()
    {
        var sources = new VerticalStackLayout { Spacing = Tokens.Space1 };

        foreach (var source in NewsSources.All)
        {
            sources.Children.Add(new Label
            {
                Text = $"· {source.Name}",
                FontSize = Tokens.FontCaption,
                FontFamily = Tokens.MonoFont,
                TextColor = Themes.Current.TextSecondary,
            });
        }

        var themePicker = new Picker
        {
            Title = "Theme",
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
            ItemsSource = _viewModel.ThemeModes,
        };
        themePicker.SetBinding(Picker.SelectedIndexProperty, nameof(SettingsViewModel.ThemeIndex), BindingMode.TwoWay);
        SemanticProperties.SetDescription(themePicker, "App theme: follow system, light, or dark");

        var liveToggle = new Switch
        {
            OnColor = Themes.Current.TeleCyan,
            ThumbColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.End,
            // A switch is ~31 dp tall on Android; the tappable area has to be the platform minimum.
            HeightRequest = Tokens.MinTouchTarget,
            WidthRequest = Tokens.MinTouchTarget + 8,
        };
        liveToggle.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.LiveFeedEnabled), BindingMode.TwoWay);
        SemanticProperties.SetDescription(liveToggle, "Enable the unofficial Formula 1 live timing feed");
        var liveToggleRow = SwitchRow("Live feed", liveToggle);

        var testButton = new Button
        {
            Text = "Test live feed",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HeightRequest = Tokens.MinTouchTarget,
            HorizontalOptions = LayoutOptions.Fill,
            Margin = new Thickness(0, Tokens.TouchSpacing, 0, 0),
        };
        testButton.SetBinding(IsEnabledProperty, nameof(SettingsViewModel.CanTest));

        testButton.Clicked += async (_, _) => await _viewModel.TestLiveFeedAsync(CancellationToken.None);

        var observation = Surfaces.StatusBar(_viewModel, nameof(SettingsViewModel.Observation), nameof(SettingsViewModel.IsTesting), wrap: true);

        return new ScrollView
        {
            Content = new VerticalStackLayout
            {
                WidthRequest = Responsive.IsPhone ? -1 : 760,
                HorizontalOptions = Responsive.IsPhone ? LayoutOptions.Fill : LayoutOptions.Start,
                Padding = new Thickness(Tokens.Space4),
                Spacing = Tokens.Space3,
                Children =
                {
                    Surfaces.PageIntro(
                        "Choose a theme or review news feeds and experimental connections."),
                    Section("APPEARANCE"),
                    Surfaces.Field(themePicker, Tokens.MinTouchTarget),
                    SessionNotificationsSection(_viewModel),
                    Section("LIVE FEED (EXPERIMENTAL)"),
                    new Label
                    {
                        Text = "Formula 1's own timing hub. No key, but undocumented and outside the open-API rule; " +
                               "payload shapes are unverified until a live session, so it does not drive the screens yet.",
                        FontSize = Tokens.FontCaption,
                        TextColor = Themes.Current.TextSecondary,
                    },
                    liveToggleRow,
                    testButton,
                    observation,
                    CrashSection(),
                    GatewaySection(_viewModel),
                    _viewModel.HasJolpicaEnrollment ? JolpicaEnrollmentSection(_viewModel) : new VerticalStackLayout { IsVisible = false },
                    Section("NEWS SOURCES"),
                    sources,
                    Section("NOT INCLUDED"),
                    new Label
                    {
                        Text = "Video, onboards, 4K and team radio have no free source. Nothing in this app pretends to have them.",
                        FontSize = Tokens.FontCaption,
                        TextColor = Themes.Current.TextSecondary,
                    },
                },
            },
        };
    }

    /// <summary>
    /// Opt-in for local 15-minute session reminders. The switch is disabled on platforms without a
    /// scheduler (Windows in this build) and its description carries the current state for screen readers.
    /// </summary>
    private static View SessionNotificationsSection(SettingsViewModel viewModel)
    {
        var toggle = new Switch
        {
            AutomationId = "SessionNotificationsToggle",
            OnColor = Themes.Current.TeleCyan,
            ThumbColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.End,
            HeightRequest = Tokens.MinTouchTarget,
            WidthRequest = Tokens.MinTouchTarget + 8,
        };
        toggle.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.SessionNotificationsSwitchOn), BindingMode.TwoWay);
        toggle.SetBinding(IsEnabledProperty, nameof(SettingsViewModel.IsSessionNotificationsSupported));
        toggle.SetBinding(SemanticProperties.DescriptionProperty, nameof(SettingsViewModel.SessionNotificationsDescription));

        var status = new Label
        {
            AutomationId = "SessionNotificationsStatus",
            FontSize = Tokens.FontCaption,
            TextColor = Themes.Current.TextSecondary,
            LineBreakMode = LineBreakMode.WordWrap,
        };
        status.SetBinding(Label.TextProperty, nameof(SettingsViewModel.SessionNotificationsStatus));

        return new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Children =
            {
                Section("SESSION REMINDERS"),
                new Label
                {
                    Text = "Get a local notification 15 minutes before each published session in the loaded " +
                           "timetable. Android only: Windows desktop notifications are not supported in this " +
                           "build. No server or background fetch is used; unknown or cancelled sessions are skipped.",
                    FontSize = Tokens.FontCaption,
                    TextColor = Themes.Current.TextSecondary,
                },
                SwitchRow("Notify 15 minutes before a session", toggle),
                status,
            },
        };
    }

    /// <summary>
    /// The crash-reporting toggle, or nothing at all in a build without a DSN. One switch, defaulting on, with what it
    /// sends stated in plain words - a preference the user cannot see is not consent.
    /// </summary>
    private static View CrashSection()
    {
        if (!Services.Diagnostics.SentryConfigured)
        {
            return new VerticalStackLayout();
        }

        var toggle = new Switch
        {
            OnColor = Themes.Current.TeleCyan,
            ThumbColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.End,
            HeightRequest = Tokens.MinTouchTarget,
            WidthRequest = Tokens.MinTouchTarget + 8,
        };
        toggle.SetBinding(Switch.IsToggledProperty, nameof(SettingsViewModel.SendCrashReports), BindingMode.TwoWay);
        SemanticProperties.SetDescription(toggle, "Send crash reports");

        return new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Children =
            {
                Section("CRASH REPORTS"),
                new Label
                {
                    Text = "Sends the exception and its stack trace when the app crashes, with your account name removed. "
                        + "Nothing else is sent, and never while this switch is off.",
                    FontSize = Tokens.FontCaption,
                    TextColor = Themes.Current.TextSecondary,
                },
                SwitchRow("Send crash reports", toggle),
            },
        };
    }

    /// <summary>A switch with a visible label beside it: a bare switch states nothing, and a reader cannot name it.</summary>
    private static View SwitchRow(string label, Switch toggle)
    {
        Grid.SetColumn(toggle, 1);

        return new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            HeightRequest = Tokens.MinTouchTarget,
            Children =
            {
                new Label
                {
                    Text = label,
                    FontSize = Tokens.FontBody,
                    TextColor = Themes.Current.TextPrimary,
                    VerticalTextAlignment = TextAlignment.Center,
                },
                toggle,
            },
        };
    }

    /// <summary>
    /// The reader's own Blacktop gateway: address and token, both optional. The app ships no provider key, so a Worker
    /// the reader deploys is the only door to that source - and empty means the app uses the open sources alone.
    /// </summary>
    private static View GatewaySection(SettingsViewModel viewModel)
    {
        var address = new Entry
        {
            Placeholder = "https://your-worker.workers.dev",
            PlaceholderColor = Themes.Current.TextSecondary,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            Keyboard = Keyboard.Url,
            FontFamily = Tokens.MonoFont,
            FontSize = Tokens.FontCaption,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(Tokens.Space3, 0),
        };
        address.SetBinding(Entry.TextProperty, nameof(SettingsViewModel.GatewayAddress), BindingMode.TwoWay);
        SemanticProperties.SetDescription(address, "Your gateway's base address, for example its workers.dev address");

        var token = new Entry
        {
            Placeholder = "gateway token",
            IsPassword = true,
            PlaceholderColor = Themes.Current.TextSecondary,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            FontFamily = Tokens.MonoFont,
            FontSize = Tokens.FontCaption,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(Tokens.Space3, 0),
        };
        token.SetBinding(Entry.TextProperty, nameof(SettingsViewModel.GatewayToken), BindingMode.TwoWay);
        SemanticProperties.SetDescription(token, "Your gateway's token, kept in this device's secure storage; not a provider key");

        return new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Children =
            {
                Section("GATEWAY (OPTIONAL)"),
                new Label
                {
                    Text = "The app cannot keep a provider key, so this address is a Worker you run yourself " +
                           "(tools/blacktop-proxy) and it carries your token instead. Leave both empty for none. " +
                           "Both are read when the app starts, so a new address or token takes effect after a restart.",
                    FontSize = Tokens.FontCaption,
                    TextColor = Themes.Current.TextSecondary,
                },
                Surfaces.Field(address, Tokens.MinTouchTarget),
                Surfaces.Field(token, Tokens.MinTouchTarget),
            },
        };
    }

    private static View JolpicaEnrollmentSection(SettingsViewModel viewModel)
    {
        var key = new Entry
        {
            AutomationId = "JolpicaAlphaKey",
            Placeholder = "Enrollment key",
            PlaceholderColor = Themes.Current.TextSecondary,
            IsPassword = true,
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            FontFamily = Tokens.MonoFont,
            FontSize = Tokens.FontCaption,
            Margin = new Thickness(Tokens.Space3, 0),
        };
        key.SetBinding(Entry.TextProperty, nameof(SettingsViewModel.JolpicaKeyInput), BindingMode.TwoWay);
        key.SetBinding(IsEnabledProperty, nameof(SettingsViewModel.CanManageJolpicaKey));
        SemanticProperties.SetDescription(key, "Private Jolpica enrollment key");

        Button Action(string text, string id, System.Windows.Input.ICommand command)
        {
            var button = new Button
            {
                Text = text,
                AutomationId = id,
                Command = command,
                BackgroundColor = Themes.Current.SurfaceMuted,
                TextColor = Themes.Current.TextPrimary,
                MinimumHeightRequest = Tokens.MinTouchTarget,
            };
            button.SetBinding(IsEnabledProperty, nameof(SettingsViewModel.CanManageJolpicaKey));
            return button;
        }

        var status = new Label
        {
            AutomationId = "JolpicaAlphaStatus",
            FontSize = Tokens.FontCaption,
            TextColor = Themes.Current.TextSecondary,
        };
        status.SetBinding(Label.TextProperty, nameof(SettingsViewModel.JolpicaKeyStatus));

        return new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Children =
            {
                Section("JOLPICA PRIVATE ALPHA"),
                new Label
                {
                    Text = "Enter the key issued for this device. Without a usable key, the app uses direct Jolpica data.",
                    FontSize = Tokens.FontCaption,
                    TextColor = Themes.Current.TextSecondary,
                },
                Surfaces.Field(key, Tokens.MinTouchTarget),
                Action("Save key", "SaveJolpicaAlphaKey", viewModel.SaveJolpicaKeyCommand),
                Action("Clear key", "ClearJolpicaAlphaKey", viewModel.ClearJolpicaKeyCommand),
                status,
            },
        };
    }

    private static Label Section(string text) => new()
    {
        Text = text,
        FontSize = Tokens.FontCaption,
        FontFamily = Tokens.MonoFont,
        TextColor = Themes.Current.TextPrimary,
        Margin = new Thickness(0, Tokens.Space2, 0, 0),
    };
}
