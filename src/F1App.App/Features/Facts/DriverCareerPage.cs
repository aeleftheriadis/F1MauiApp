using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>One driver's career sheet: who they are, and what the archive can count about them.</summary>
public sealed class DriverCareerPage : ContentPage
{
    private readonly DriverCareerViewModel _viewModel;
    private readonly Button _loadResults;
    private bool _loaded;

    public DriverCareerPage(DriverCareerViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Driver";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _loadResults = new Button
        {
            Text = "Load career results",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            HeightRequest = 40,
            FontSize = 13,
        };

        SemanticProperties.SetDescription(
            _loadResults,
            "Load every race of this career: reads about three pages from Jolpica, then cached");

        _loadResults.Clicked += async (_, _) => await LoadResultsAsync();

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(DriverCareerViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Tells the page which driver to show; called by whoever navigates here.</summary>
    public void Select(string driverId, string displayName)
    {
        _viewModel.Select(driverId, displayName);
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

    private async Task LoadResultsAsync()
    {
        try
        {
            await _viewModel.LoadResultsAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.ResultsStatus = $"career results unavailable: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "driver career results");
        }

        Content = BuildContent();
    }

    private async Task LoadAsync()
    {
        try
        {
            await _viewModel.LoadAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"career unavailable: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "driver career");
        }

        Content = BuildContent();
    }

    private View BuildContent()
    {
        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = 2,
            Children =
            {
                Bind(
                    Surfaces.Text("driver", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
                    Label.TextProperty,
                    nameof(DriverCareerViewModel.Headline)),
                Bind(
                    Surfaces.Mono(string.Empty, 10, Themes.Current.TextSecondary),
                    Label.TextProperty,
                    nameof(DriverCareerViewModel.Subhead)),
            },
        };

        Surfaces.Detach(_loadResults);

        var results = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(results, _viewModel.Results);
        BindableLayout.SetItemTemplate(results, new DataTemplate(BuildFactRow));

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
                                    Surfaces.Mono("CAREER", Tokens.FontCaption, Themes.Current.TextSecondary),
                                    facts,
                                },
                            },
                            Thickness.Zero),
                        Surfaces.Card(
                            new VerticalStackLayout
                            {
                                Spacing = Tokens.Space1,
                                Children =
                                {
                                    Surfaces.Mono("CAREER RESULTS", Tokens.FontCaption, Themes.Current.TextSecondary),
                                    _viewModel.Results.Count == 0 ? _loadResults : results,
                                    Surfaces.Mono(_viewModel.ResultsStatus, 10, Themes.Current.TextSecondary),
                                },
                            },
                            Thickness.Zero),
                    },
                },
            },
            0,
            1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(DriverCareerViewModel.Status), nameof(DriverCareerViewModel.IsBusy)),
            0,
            2);

        return layout;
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

        var label = Surfaces.Mono(string.Empty, 10, Themes.Current.TextSecondary);
        label.SetBinding(Label.TextProperty, nameof(CareerFactRow.Label));

        var value = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        value.SetBinding(Label.TextProperty, nameof(CareerFactRow.Value));

        grid.Add(label, 0);
        grid.Add(value, 1);

        return Surfaces.Row(grid, Thickness.Zero);
    }
}
