using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>Every world champion, newest first.</summary>
public sealed class FactsPage : ContentPage
{
    private readonly FactsViewModel _viewModel;
    private bool _loaded;

    public FactsPage(FactsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Facts";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        // Keep the title and Refresh readable at large text sizes; use the native menu for destinations.
        ToolbarItems.Add(new ToolbarItem("Standings", null, async () =>
            await Shell.Current.GoToAsync("standings"), ToolbarItemOrder.Secondary, priority: 0));
        ToolbarItems.Add(new ToolbarItem("Pit stops", null, async () =>
            await Shell.Current.GoToAsync("pitstops"), ToolbarItemOrder.Secondary, priority: 1));
        ToolbarItems.Add(new ToolbarItem("Regulations", null, async () =>
            await Shell.Current.GoToAsync("regulations"), ToolbarItemOrder.Secondary, priority: 2));

        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(FactsViewModel.Status), () => _viewModel.Status);

        ToolbarItems.Add(new ToolbarItem("Refresh", null, async () => await LoadAsync(force: true)));
        Themes.RebuildOnChange(this, BuildContent);
    }

    private View BuildContent()
    {
        var list = new CollectionView
        {
            ItemsSource = _viewModel.Champions,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
            EmptyView = EmptyStatus(),
        };

        var refresh = new RefreshView { Content = list };
        var status = Surfaces.StatusBar(_viewModel, nameof(FactsViewModel.FooterStatus), nameof(FactsViewModel.IsBusy),
            wrap: true, pullToRefresh: refresh);
        var loading = Surfaces.LoadingPlaceholder(_viewModel, nameof(FactsViewModel.IsColdLoading), "Loading champions…", "facts.loading");
        HideWhen(refresh, _viewModel, nameof(FactsViewModel.IsColdLoading), true);
        HideWhen(status, _viewModel, $"{nameof(FactsViewModel.Champions)}.Count", 0);

        refresh.Command = new Command(async () =>
        {
            await LoadAsync(force: true);

            // The pull's own spinner; a load that runs by itself must not spin it.
            refresh.IsRefreshing = false;
        });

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

        var intro = Surfaces.PageIntro("World champions by season from Jolpica. More records are in the toolbar menu.");
        intro.Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space1);
        layout.Add(new VerticalStackLayout { Children = { intro, ColumnHeaderLabel() } }, 0, 0);
        layout.Add(refresh, 0, 1);
        layout.Add(loading, 0, 1);
        layout.Add(status, 0, 2);

        return layout;
    }

    private static void HideWhen(View view, object source, string path, object value)
    {
        view.Triggers.Add(new DataTrigger(view.GetType())
        {
            Binding = new Binding(path, source: source),
            Value = value,
            Setters = { new Setter { Property = IsVisibleProperty, Value = false } },
        });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_loaded)
        {
            return;
        }

        _loaded = true;
        _ = LoadAsync(force: false);
    }

    private async Task LoadAsync(bool force)
    {
        try
        {
            await _viewModel.LoadAsync(force, CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"could not load facts: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "facts page");
        }
    }

    private View EmptyStatus()
    {
        var label = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextSecondary);
        label.LineBreakMode = LineBreakMode.WordWrap;
        label.SetBinding(Label.TextProperty, nameof(FactsViewModel.Status));
        return new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Children = { label },
        };
    }

    private static Label ColumnHeaderLabel() => new()
    {
        Text = "WORLD CHAMPIONS",
        FontSize = Tokens.FontCaption,
        FontFamily = Tokens.MonoFont,
        TextColor = Themes.Current.TextSecondary,
        Padding = new Thickness(Tokens.Space4, Tokens.Space2),
    };

    private static View BuildRow()
    {
        var season = new Label
        {
            FontSize = Tokens.FontTitle,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,
            VerticalTextAlignment = TextAlignment.Center,
            WidthRequest = 64,
        };
        season.SetBinding(Label.TextProperty, nameof(ChampionRow.Season));

        var driver = new Label
        {
            FontSize = Tokens.FontBody,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
        };
        driver.SetBinding(Label.TextProperty, nameof(ChampionRow.Driver));

        var team = new Label
        {
            FontSize = Tokens.FontCaption,
            TextColor = Themes.Current.TextSecondary,
        };
        team.SetBinding(Label.TextProperty, nameof(ChampionRow.Team));

        var numbers = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,
            HorizontalTextAlignment = TextAlignment.End,
        };
        numbers.SetBinding(Label.TextProperty, nameof(ChampionRow.Numbers));

        var text = new VerticalStackLayout { Spacing = 0, Children = { driver, team } };

        var row = new Grid
        {
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space1, Tokens.Space1),
            ColumnDefinitions =
            {
                new ColumnDefinition(64),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
        };

        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(ChampionRow.AccessibleText));
        row.Add(season, 0);
        row.Add(text, 1);
        row.Add(numbers, 2);

        return Surfaces.Row(row, Thickness.Zero);
    }
}
