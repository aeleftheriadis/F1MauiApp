using F1App.Domain;
using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Weekend;

/// <summary>The weekend hub: what meeting is on, and when the next session starts.</summary>
public sealed class WeekendPage : ContentPage
{
    private readonly WeekendViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly IDispatcherTimer _clockTimer;
    private bool _loaded;

    public WeekendPage(WeekendViewModel viewModel, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _services = services;
        BindingContext = viewModel;
        Title = "Weekend";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);

        // The phase only changes at session boundaries; a 30 s re-evaluation keeps the countdown honest
        // without touching the network.
        _clockTimer = Dispatcher.CreateTimer();
        _clockTimer.Interval = TimeSpan.FromSeconds(30);
        _clockTimer.Tick += (_, _) => _viewModel.Recompute();

        A11y.WatchStatus(_viewModel, nameof(WeekendViewModel.Status), () => _viewModel.Status);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _clockTimer.Start();

        if (!_loaded)
        {
            _loaded = true;
            _ = LoadAsync();
        }
    }

    protected override void OnDisappearing()
    {
        _clockTimer.Stop();
        base.OnDisappearing();
    }

    private async Task LoadAsync()
    {
        try
        {
            await _viewModel.RefreshAsync(force: false, CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"could not load the timetable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "weekend page");
        }
    }

    private View BuildContent()
    {
        var raceTitle = Bind(Surfaces.Text("RACE WEEKEND", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty, nameof(WeekendViewModel.Headline));
        SemanticProperties.SetHeadingLevel(raceTitle, SemanticHeadingLevel.Level1);
        var phaseLabel = Bind(new Label
        {
            FontSize = Tokens.FontCaption,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Themes.Current.SurfaceMuted,
            Padding = new Thickness(Tokens.Space2, 2),
            HorizontalOptions = LayoutOptions.Start,
        }, Label.TextProperty, nameof(WeekendViewModel.PhaseLabel));

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space1,
            Children =
            {
                raceTitle,
                phaseLabel,
                Bind(new Label
                {
                    FontSize = Tokens.FontSubtitle,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.LiveText,
                }, Label.TextProperty, nameof(WeekendViewModel.Countdown)),
                Surfaces.PageIntro(
                    "Race weekend timetable. Open a completed session for results."),
                Surfaces.StatusBar(_viewModel, nameof(WeekendViewModel.Status), nameof(WeekendViewModel.IsBusy), wrap: true),
            },
        };

        var list = new CollectionView
        {
            ItemsSource = _viewModel.Sessions,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
            Margin = new Thickness(Tokens.Space2, 0, Tokens.Space2, Tokens.Space2),
        };

        var refresh = new Button
        {
            Text = "Refresh timetable",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            FontSize = Tokens.FontBody,
            HeightRequest = Tokens.MinTouchTarget,
            MaximumWidthRequest = 360,
            HorizontalOptions = LayoutOptions.Start,
            Margin = new Thickness(Tokens.Space4, Tokens.Space2),
        };

        refresh.Clicked += async (_, _) => await LoadAsync();

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            BackgroundColor = Themes.Current.Background,
        };

        layout.Add(header, 0, 0);
        layout.Add(list, 0, 1);
        layout.Add(refresh, 0, 2);
        return layout;
    }

    private View BuildRow()
    {
        var name = new Label
        {
            FontSize = Tokens.FontBody,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
        };
        name.SetBinding(Label.TextProperty, nameof(SessionRow.Name));

        var when = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,
        };
        when.SetBinding(Label.TextProperty, nameof(SessionRow.When));

        // The marker is a plain-language state, not just a colour: colour alone is not an indicator.
        var marker = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Themes.Current.SurfaceMuted,
            Padding = new Thickness(Tokens.Space1, 0),
            HorizontalOptions = LayoutOptions.Start,
        };
        marker.SetBinding(Label.TextProperty, nameof(SessionRow.Marker));
        marker.SetBinding(IsVisibleProperty, nameof(SessionRow.ShowMarker));

        var results = new Button
        {
            Text = "View session results",
            FontSize = Tokens.FontCaption,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.Start,
        };
        results.SetBinding(IsVisibleProperty, nameof(SessionRow.HasResults));
        results.SetBinding(AutomationIdProperty, nameof(SessionRow.ResultsAutomationId));
        results.Clicked += async (_, _) =>
        {
            if (results.BindingContext is SessionRow row)
            {
                await OpenResultsAsync(row);
            }
        };

        var timingsOnly = Surfaces.Mono(
            TimetableNotice.TimingsOnly,
            Tokens.FontCaption,
            Themes.Current.TextSecondary);
        timingsOnly.SetBinding(IsVisibleProperty, nameof(SessionRow.ShowTimingsOnly));

        var body = new VerticalStackLayout
        {
            Spacing = Tokens.Space1,
            Children = { name, when, marker, results, timingsOnly },
        };

        return Surfaces.Card(body, new Thickness(Tokens.Space3, Tokens.Space1));
    }

    private async Task OpenResultsAsync(SessionRow row)
    {
        try
        {
            if (!row.Slot.HasTelemetry())
            {
                _viewModel.Status = $"{row.Name} publishes timings only; no session results are available.";
                return;
            }

            if (Shell.Current.CurrentPage == this
                && _services.GetService(typeof(Results.ResultsPage)) is Results.ResultsPage page)
            {
                page.SetSessionContext(row.Schedule, row.Slot);
                await Shell.Current.Navigation.PushAsync(page);
            }
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"session results unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "weekend -> results");
        }
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
