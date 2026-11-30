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

        // Facts is the record book's front door; the tables behind it are one tap away.
        ToolbarItems.Add(new ToolbarItem("Standings", "Standings", async () =>
            await Shell.Current.GoToAsync("standings")));
        ToolbarItems.Add(new ToolbarItem("Pit stops", "Pit stops", async () =>
            await Shell.Current.GoToAsync("pitstops")));
        ToolbarItems.Add(new ToolbarItem("Regulations", "Regulations", async () =>
            await Shell.Current.GoToAsync("regulations")));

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
            Header = BuildColumnHeader(),
        };

        var status = Surfaces.StatusBar(_viewModel, nameof(FactsViewModel.Status), nameof(FactsViewModel.IsBusy));

        var refresh = new RefreshView { Content = list };
        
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
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            BackgroundColor = Themes.Current.Background,
        };

        layout.Add(refresh, 0, 0);
        layout.Add(status, 0, 1);

        return layout;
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
            _viewModel.Status = $"could not load facts: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "facts page");
        }
    }

    private static View BuildColumnHeader() => new VerticalStackLayout
    {
        Spacing = Tokens.Space1,
        Children =
        {
            // Standings, Pit stops and Regulations exist only as toolbar items, so the page has to say that they do.
            Surfaces.PageIntro(
                "One world champion per season, newest first. Standings, Pit stops and Regulations, in the toolbar, "
                + "open the season tables, the quickest pit-lane stops and the FIA's own regulation PDFs."),
            ColumnHeaderLabel(),
        },
    };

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
