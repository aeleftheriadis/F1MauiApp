using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>The quickest pit stops of a season, pushed from Facts.</summary>
/// <remarks>
/// Every row is a full pit-lane stop, which is what Jolpica publishes (about 24 s, not the ~2.4 s stationary time F1's
/// graphics show), and the headline says so once rather than on every row.
/// </remarks>
public sealed class PitStopLeadersPage : ContentPage
{
    private readonly PitStopLeadersViewModel _viewModel;
    private readonly Picker _season;
    private bool _loaded;

    public PitStopLeadersPage(PitStopLeadersViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Pit stops";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _season = new Picker
        {
            Title = "Season",
            TextColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.Fill,
        };

        foreach (var season in _viewModel.Seasons)
        {
            _season.Items.Add(season);
        }

        _season.SelectedIndex = _viewModel.SelectedSeason;
        _season.SelectedIndexChanged += async (_, _) =>
        {
            _viewModel.SelectedSeason = _season.SelectedIndex;
            await LoadAsync();
            Content = BuildContent();
        };

        SemanticProperties.SetDescription(_season, "Season whose pit-stop board is shown");

        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(PitStopLeadersViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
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
            _viewModel.Status = $"pit stops unavailable: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "pit stop leaders");
        }
        finally
        {
            // The page is built once per load, not bound: the rows and the headline both arrive after the first read,
            // and a layout built before it would show an empty board beside a status line saying the season was read.
            Content = BuildContent();
        }
    }

    private View BuildContent()
    {
        Surfaces.Detach(_season);

        var headline = Surfaces.Text("PIT STOPS", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true);
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = Tokens.Space1,
            Children =
            {
                headline,
                Surfaces.PageIntro(
                    "The quickest pit-lane stops of a season, ranked across races."),
                Surfaces.Mono(_viewModel.Headline, Tokens.FontCaption, Themes.Current.TextSecondary),
                _season,
            },
        };

        var list = new VerticalStackLayout { Spacing = 0 };

        foreach (var row in _viewModel.Rows)
        {
            var line = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(32)),
                    new ColumnDefinition(new GridLength(64)),
                    new ColumnDefinition(GridLength.Star),
                },
                ColumnSpacing = Tokens.Space2,
                Padding = new Thickness(0, 6),
            };

            var rank = Surfaces.Mono(row.Rank, Tokens.FontBody, Themes.Current.TextSecondary, bold: true);
            var time = Surfaces.Mono(row.Time, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);

            var where = new VerticalStackLayout
            {
                Spacing = 1,
                Children =
                {
                    Surfaces.Text(row.Where, Tokens.FontBody, Themes.Current.TextPrimary),
                    Surfaces.Text(row.Detail, Tokens.FontCaption, Themes.Current.TextSecondary),
                },
            };

            line.Add(rank, 0);
            line.Add(time, 1);
            line.Add(where, 2);
            SemanticProperties.SetDescription(line, row.AccessibleText);

            list.Add(Surfaces.Row(line, Thickness.Zero));
        }

        // No "nothing to rank" placeholder: while a cold board is being read, the status line already says which race
        // it is on, and a card claiming there is nothing would be a statement about the season that has not been read
        // yet. When a season genuinely has nothing, the service's own sentence says so in the same place.
        View body = _viewModel.Rows.Count == 0
            ? new VerticalStackLayout()
            : Surfaces.Card(list, new Thickness(0, 0, 0, Tokens.Space2));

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
                Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space3),
                Content = body,
            },
            0,
            1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(PitStopLeadersViewModel.Status), nameof(PitStopLeadersViewModel.IsBusy)),
            0,
            2);

        return layout;
    }
}
