using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>One driver's career sheet: who they are, and what the archive can count about them.</summary>
/// <remarks>
/// The career table is a <see cref="CollectionView"/>, not a stack of rows: a long career is several hundred entries, and
/// a stack materialises every one of them on open. The facts card is the list's header instead of a sibling inside a
/// <see cref="ScrollView"/>, because a virtualised list nested in a scroller scrolls inside a scroller.
/// </remarks>
public sealed class DriverCareerPage : ContentPage
{
    private readonly DriverCareerViewModel _viewModel;
    private readonly Button _loadResults;
    private readonly CollectionView _results;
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

        _loadResults.SetBinding(IsEnabledProperty, nameof(DriverCareerViewModel.CanLoadResults));
        _loadResults.Clicked += async (_, _) => await LoadResultsAsync();

        _results = new CollectionView
        {
            ItemsSource = _viewModel.Results,
            ItemTemplate = new DataTemplate(BuildResultRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,

            // Uniform rows are measured once, which is what keeps recycling cheap on a long career.
            ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
        };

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

    private async Task LoadAsync()
    {
        try
        {
            await _viewModel.LoadAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"career unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "driver career");
        }

        Content = BuildContent();
    }

    private async Task LoadResultsAsync()
    {
        try
        {
            await _viewModel.LoadResultsAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.ResultsStatus = $"career results unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "driver career results");
        }

        Content = BuildContent();
    }

    private View BuildContent()
    {
        // Both are long-lived: the button moves between header and card, and the list itself is reused, so a rebuild
        // that re-parented it without this would leave the old tree holding it.
        Surfaces.Detach(_results, _loadResults);

        var headline = Bind(
            Surfaces.Text("driver", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(DriverCareerViewModel.Headline));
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
                    nameof(DriverCareerViewModel.Subhead)),
            },
        };

        _results.Header = BuildListHeader();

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
        layout.Add(_results, 0, 1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(DriverCareerViewModel.Status), nameof(DriverCareerViewModel.IsBusy)),
            0,
            2);

        return layout;
    }

    /// <summary>The list's header: the career facts, then the control that loads the races.</summary>
    private View BuildListHeader()
    {
        var facts = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(facts, _viewModel.Facts);
        BindableLayout.SetItemTemplate(facts, new DataTemplate(BuildFactRow));

        var card = Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space1,
                Children =
                {
                    Surfaces.Mono("CAREER", Tokens.FontCaption, Themes.Current.TextSecondary),
                    facts,
                },
            },
            Thickness.Zero);

        _loadResults.IsVisible = _viewModel.Results.Count == 0;
        var resultsCard = Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space1,
                Children =
                {
                    Surfaces.Mono("CAREER RESULTS", Tokens.FontCaption, Themes.Current.TextSecondary),
                    _loadResults,
                    Surfaces.StatusBar(_viewModel, nameof(DriverCareerViewModel.ResultsStatus), nameof(DriverCareerViewModel.IsLoadingResults), wrap: true),
                },
            },
            Thickness.Zero);

        return new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space2),
            Spacing = Tokens.Space2,
            Children = { card, resultsCard },
        };
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, new Binding(path, BindingMode.OneWay));
        return target;
    }

    /// <summary>A career row: finishing position, then the race it belongs to.</summary>
    private static View BuildResultRow()
    {
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(44)),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space3, 6),
        };

        var place = Surfaces.Mono(string.Empty, Tokens.FontBody, Themes.Current.TextSecondary, bold: true);
        place.SetBinding(Label.TextProperty, nameof(CareerFactRow.Label));

        var detail = Surfaces.Text(string.Empty, Tokens.FontCaption, Themes.Current.TextPrimary);
        detail.SetBinding(Label.TextProperty, nameof(CareerFactRow.Value));
        detail.SetBinding(SemanticProperties.DescriptionProperty, nameof(CareerFactRow.AccessibleText));

        grid.Add(place, 0);
        grid.Add(detail, 1);

        return grid;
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
