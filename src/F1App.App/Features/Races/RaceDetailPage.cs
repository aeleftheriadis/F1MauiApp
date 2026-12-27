using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Races;

/// <summary>One race in full: classification, qualifying and pit stops.</summary>
/// <remarks>
/// Reached by tapping a race in the archive. The three lists are stacked in one scroll rather than tabbed:
/// at a race's size they read as one document, and a tab bar inside a pushed page fights the shell's own.
/// </remarks>
public sealed class RaceDetailPage : ContentPage
{
    private readonly RaceDetailViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly LapChartCanvas _lapCanvas;
    private readonly PositionChartCanvas _positionCanvas;
    private readonly Button _buildChart;
    private readonly Button _buildPositionChart;
    private bool _loaded;

    public RaceDetailPage(RaceDetailViewModel viewModel, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _services = services;
        BindingContext = viewModel;
        Title = "Race";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _lapCanvas = new LapChartCanvas();
        _buildChart = new Button
        {
            Text = "Build lap chart",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            HeightRequest = 40,
            FontSize = 13,
        };

        SemanticProperties.SetDescription(
            _buildChart,
            "Build the lap chart: reads the whole race, twelve requests to Jolpica");

        _buildChart.SetBinding(IsEnabledProperty, nameof(RaceDetailViewModel.CanBuildChart));
        _buildChart.Clicked += async (_, _) => await BuildChartAsync();

        _positionCanvas = new PositionChartCanvas();
        _buildPositionChart = new Button
        {
            Text = "Build position changes",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            HeightRequest = 40,
            FontSize = 13,
        };

        SemanticProperties.SetDescription(
            _buildPositionChart,
            "Build the position changes chart: reads OpenF1 position samples for this race, 2023 onwards");

        _buildPositionChart.SetBinding(IsEnabledProperty, nameof(RaceDetailViewModel.CanBuildPositionChart));
        _buildPositionChart.Clicked += async (_, _) => await BuildPositionChartAsync();

        // The venue is one tap away: the race knows its date, and a date resolves the circuit.
        ToolbarItems.Add(new ToolbarItem("Circuit", "Circuit", async () => await OpenCircuitAsync(), ToolbarItemOrder.Secondary));

        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(RaceDetailViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Tells the page which race to show; called by the archive before navigating.</summary>
    public void Select(int season, int round, DateOnly? expectedDate = null, string? raceName = null, string? circuitName = null)
    {
        _viewModel.Select(season, round, expectedDate, raceName, circuitName);
        _loaded = false;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_loaded)
        {
            return;
        }

        _loaded = true;
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            await _viewModel.LoadAsync(CancellationToken.None);
            Content = BuildContent();
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"race unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "race detail");
        }
    }

    private View BuildContent()
    {
        var headline = Bind(
            Surfaces.Text("race", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(RaceDetailViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = 2,
            Children =
            {
                headline,
                Bind(
                    Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
                    Label.TextProperty,
                    nameof(RaceDetailViewModel.Subhead)),
            },
        };

        Surfaces.Detach(_lapCanvas, _buildChart, _positionCanvas, _buildPositionChart);

        var sections = new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space3),
            Children =
            {
                Section("CLASSIFICATION", _viewModel.Classification),
                Section("QUALIFYING", _viewModel.Qualifying),
                Section("PIT STOPS", _viewModel.PitStops, _viewModel.PitStopNote),
                WeatherSection(),
                Section("FASTEST LAPS", _viewModel.BestLaps),
                ChartSection(),
                PositionSection(),
                _viewModel.IsBundledDetail ? Surfaces.F1DbCredit() : Surfaces.JolpicaCredit(),
            },
        };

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
        layout.Add(
            new ScrollView { BackgroundColor = Themes.Current.Background, Content = sections },
            0,
            1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(RaceDetailViewModel.Status), nameof(RaceDetailViewModel.IsBusy), wrap: true),
            0,
            2);

        return layout;
    }

    /// <summary>The conditions line, with the credit its source requires.</summary>
    private View WeatherSection() => Surfaces.Card(
        new VerticalStackLayout
        {
            Spacing = Tokens.Space1,
            Children =
            {
                Surfaces.Mono("WEATHER", Tokens.FontCaption, Themes.Current.TextSecondary),
                Bind(
                    Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextPrimary),
                    Label.TextProperty,
                    nameof(RaceDetailViewModel.Weather)),
                Surfaces.Mono("conditions: OpenF1", Tokens.FontCaption, Themes.Current.TextSecondary),
            },
        },
        new Thickness(0, 0, 0, Tokens.Space2));

    /// <summary>
    /// The lap chart: a button that starts the read, its progress, and the plot once it has data.
    /// </summary>
    /// <remarks>
    /// The read is twelve paged requests at Jolpica's pace, so it is started by hand and reports each page. Once the
    /// chart exists the button is gone and the plot plus the fastest-lap table are what the screen shows.
    /// </remarks>
    private View ChartSection()
    {
        var body = new VerticalStackLayout { Spacing = Tokens.Space1 };

        body.Add(Surfaces.Text("LAP CHART", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true));

        if (_viewModel.HasChart)
        {
            body.Add(_lapCanvas);
            _lapCanvas.Show(_viewModel.Chart);
        }
        else
        {
            body.Add(_buildChart);
        }

        body.Add(Surfaces.StatusBar(_viewModel, nameof(RaceDetailViewModel.ChartStatus), nameof(RaceDetailViewModel.IsBuildingChart), wrap: true));

        return Surfaces.Card(body, new Thickness(0, 0, 0, Tokens.Space2));
    }

    /// <summary>
    /// The position-changes chart: OpenF1 position samples over elapsed race time, loaded on demand.
    /// </summary>
    /// <remarks>
    /// OpenF1 publishes positions from 2023 onwards. The request is separate from the lap chart because it uses a
    /// different provider and is only meaningful for races that resolve to an OpenF1 race session.
    /// </remarks>
    private View PositionSection()
    {
        var body = new VerticalStackLayout { Spacing = Tokens.Space1 };

        body.Add(Surfaces.Text("POSITION CHANGES · OpenF1 2023+", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true));
        body.Add(Surfaces.Text(
            "OpenF1 publishes position samples from 2023 onwards. The axis is race time from the first sample, not laps.",
            Tokens.FontCaption,
            Themes.Current.TextSecondary));

        if (_viewModel.HasPositionChart)
        {
            // Keep the canvas in a fixed-height host: inside a scrolling card on Android the bare
            // SKCanvasView can measure without reserving its height and paint under the legend label.
            body.Add(new Grid
            {
                HeightRequest = 280,
                MinimumHeightRequest = 280,
                VerticalOptions = LayoutOptions.Start,
                Children = { _positionCanvas },
            });
            _positionCanvas.Show(_viewModel.PositionChart, _viewModel.PositionChartLegend);

            var legend = Bind(
                Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
                Label.TextProperty,
                nameof(RaceDetailViewModel.PositionChartLegend));
            legend.LineBreakMode = LineBreakMode.WordWrap;
            body.Add(legend);
        }
        else
        {
            body.Add(_buildPositionChart);
        }

        body.Add(Surfaces.StatusBar(_viewModel, nameof(RaceDetailViewModel.PositionChartStatus), nameof(RaceDetailViewModel.IsBuildingPositionChart), wrap: true));

        return Surfaces.Card(body, new Thickness(0, 0, 0, Tokens.Space2));
    }

    private async Task OpenCircuitAsync()
    {
        try
        {
            if (_viewModel.RaceDate == default
                || _services.GetService(typeof(Facts.CircuitRecordPage)) is not Facts.CircuitRecordPage page)
            {
                return;
            }

            page.Select(_viewModel.Season, _viewModel.RaceDate, _viewModel.Headline);
            await Shell.Current.Navigation.PushAsync(page);
        }
        catch (Exception exception)
        {
            F1App.Services.Diagnostics.Write("PAGE", exception, "race detail -> circuit");
        }
    }

    private async Task BuildChartAsync()
    {
        await _viewModel.BuildLapChartAsync(CancellationToken.None);
        Content = BuildContent();
    }

    private async Task BuildPositionChartAsync()
    {
        await _viewModel.BuildPositionChartAsync(CancellationToken.None);
        Content = BuildContent();
    }

    /// <summary>
    /// A titled section, laid out with a bound stack rather than a CollectionView.
    /// </summary>
    /// <remarks>
    /// A CollectionView inside a ScrollView has to be given a fixed height and then scrolls inside a scroll -
    /// two scrollbars for one document. These sections hold a few dozen rows, so virtualisation buys nothing
    /// and the stack lets the page scroll as a whole.
    /// </remarks>
    private static View Section(
        string title,
        System.Collections.ObjectModel.ObservableCollection<RaceDetailRow> rows,
        string? note = null)
    {
        var list = new VerticalStackLayout { Spacing = 0, BackgroundColor = Themes.Current.Background };
        BindableLayout.SetItemsSource(list, rows);
        BindableLayout.SetItemTemplate(list, new DataTemplate(BuildRow));

        return new VerticalStackLayout
        {
            Spacing = 0,
            Children =
            {
                new Label
                {
                    Text = title,
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Themes.Current.TextSecondary,
                    Padding = new Thickness(0, Tokens.Space2, 0, Tokens.Space1),
                },
                new Label
                {
                    Text = note ?? string.Empty,
                    IsVisible = !string.IsNullOrEmpty(note),
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                    Padding = new Thickness(0, 0, 0, Tokens.Space1),
                },
                list,
            },
        };
    }

    private static View BuildRow()
    {
        var lead = Bind(
            Surfaces.Mono("—", Tokens.FontBody, Themes.Current.TextSecondary, bold: true),
            Label.TextProperty,
            nameof(RaceDetailRow.Lead));
        lead.WidthRequest = 40;

        var name = Bind(
            Surfaces.Text("—", Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(RaceDetailRow.Name));

        var detail = Bind(
            Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty,
            nameof(RaceDetailRow.Detail));

        var row = new Grid
        {
            ColumnSpacing = Tokens.Space2,
            ColumnDefinitions =
            {
                new ColumnDefinition(40),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
            },
        };

        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(RaceDetailRow.AccessibleText));
        row.Add(lead, 0);
        row.Add(name, 1);
        row.Add(detail, 2);

        return Surfaces.Row(row, Thickness.Zero);
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
