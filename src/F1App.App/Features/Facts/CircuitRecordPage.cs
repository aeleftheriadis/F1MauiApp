using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>A venue: where it is, and who has won there.</summary>
public sealed class CircuitRecordPage : ContentPage
{
    private readonly CircuitRecordViewModel _viewModel;
    private readonly IServiceProvider _services;
    private bool _loaded;
    private bool _openingMap;

    public CircuitRecordPage(CircuitRecordViewModel viewModel, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _services = services;
        BindingContext = viewModel;
        Title = "Circuit";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(CircuitRecordViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Tells the page which race's venue to show; called by whoever navigates here.</summary>
    public void Select(int season, DateOnly raceDate, string displayName)
    {
        _viewModel.Select(season, raceDate, displayName);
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
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"venue unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "circuit record");
        }

        Content = BuildContent();
    }

    private View BuildContent()
    {
        var headline = Bind(
            Surfaces.Text("circuit", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(CircuitRecordViewModel.Headline));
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
                    nameof(CircuitRecordViewModel.Subhead)),
            },
        };

        var winners = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(winners, _viewModel.Winners);
        BindableLayout.SetItemTemplate(winners, new DataTemplate(BuildFactRow));

        var mapButton = new Button
        {
            Text = "View on map",
            AutomationId = "circuit.open-map",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            FontSize = 13,
            Margin = new Thickness(0, Tokens.Space2, 0, 0),
        };
        mapButton.SetBinding(IsVisibleProperty, nameof(CircuitRecordViewModel.HasCoordinates));
        mapButton.SetBinding(SemanticProperties.DescriptionProperty, nameof(CircuitRecordViewModel.MapActionDescription));
        SemanticProperties.SetHint(mapButton, "Opens an interactive map centred on the published venue coordinates");
        mapButton.Clicked += async (_, _) => await OpenMapAsync();

        var facts = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(facts, _viewModel.Facts);
        BindableLayout.SetItemTemplate(facts, new DataTemplate(BuildFactRow));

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
            new ScrollView
            {
                BackgroundColor = Themes.Current.Background,
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space3),
                    Children =
                    {
                        Surfaces.Card(
                            new VerticalStackLayout
                            {
                                Spacing = Tokens.Space1,
                                Children =
                                {
                                    Surfaces.Mono("VENUE", Tokens.FontCaption, Themes.Current.TextSecondary),
                                    facts,
                                    mapButton,
                                },
                            },
                            Thickness.Zero),
                        Surfaces.Card(
                            new VerticalStackLayout
                            {
                                Spacing = Tokens.Space1,
                                Children =
                                {
                                    Surfaces.Mono("WINNERS HERE", Tokens.FontCaption, Themes.Current.TextSecondary),
                                    winners,
                                    Surfaces.StatusBar(_viewModel, nameof(CircuitRecordViewModel.WinnersStatus),
                                        nameof(CircuitRecordViewModel.IsLoadingWinners), wrap: true),
                                },
                            },
                            Thickness.Zero),
                    },
                },
            },
            0,
            1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(CircuitRecordViewModel.Status), nameof(CircuitRecordViewModel.IsBusy)),
            0,
            2);

        return layout;
    }

    private async Task OpenMapAsync()
    {
        if (_openingMap
            || _viewModel.Coordinates is not { } coordinates
            || _services.GetService(typeof(CircuitLocationMapPage)) is not CircuitLocationMapPage page)
        {
            return;
        }

        _openingMap = true;
        try
        {
            page.Select(_viewModel.Headline, _viewModel.Subhead, coordinates);
            await Shell.Current.Navigation.PushAsync(page);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"map unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "circuit map");
        }
        finally
        {
            _openingMap = false;
        }
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, new Binding(path, BindingMode.OneWay));
        return target;
    }

    private static View BuildFactRow()
    {
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(132)),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(0, 6),
        };

        var label = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        label.SetBinding(Label.TextProperty, nameof(CareerFactRow.Label));

        var value = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        value.SetBinding(Label.TextProperty, nameof(CareerFactRow.Value));

        grid.Add(label, 0);
        grid.Add(value, 1);

        return Surfaces.Row(grid, Thickness.Zero);
    }
}
