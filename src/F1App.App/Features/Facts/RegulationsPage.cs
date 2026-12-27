using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>The FIA's Formula One regulations library as a reading list, newest season first.</summary>
/// <remarks>
/// Titles, dates and links only. The library carries no licence this app could find, so every row opens the FIA's own
/// PDF in the browser and no regulation text is reproduced here.
/// </remarks>
public sealed class RegulationsPage : ContentPage
{
    private readonly RegulationsViewModel _viewModel;
    private bool _loaded;

    public RegulationsPage(RegulationsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Regulations";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(RegulationsViewModel.Status), () => _viewModel.Status);

        ToolbarItems.Add(new ToolbarItem("Refresh", null, async () => await LoadAsync(refresh: true)));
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
        _ = LoadAsync(refresh: false);
    }

    private async Task LoadAsync(bool refresh)
    {
        try
        {
            await _viewModel.LoadAsync(refresh, CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"regulations unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "regulations page");
        }
        finally
        {
            // The rows arrive after the first read, so the layout is rebuilt rather than bound to a list that did not
            // exist when it was first built.
            Content = BuildContent();
        }
    }

    private View BuildContent()
    {
        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = Tokens.Space1,
            Children =
            {
                Surfaces.PageIntro(
                    "Every Formula One regulation document the FIA library publishes, newest season first. Each row is "
                    + "the FIA's own title and publication date and opens the PDF at fia.com; the app shows no "
                    + "regulation text."),
            },
        };

        View body = _viewModel.Seasons.Count > 0
            ? BuildList()
            : new Grid
            {
                Children =
                {
                    new ScrollView
                    {
                        BackgroundColor = Themes.Current.Background,
                        Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space6 * 2),
                        Content = BuildEmpty(),
                    },
                    Surfaces.LoadingPlaceholder(
                        _viewModel,
                        nameof(RegulationsViewModel.IsBusy),
                        "Loading regulations…",
                        "regulations.loading",
                        nameof(RegulationsViewModel.Status)),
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
        layout.Add(body, 0, 1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(RegulationsViewModel.Status), nameof(RegulationsViewModel.IsBusy)),
            0,
            2);

        return layout;
    }

    private View BuildList()
    {
        var list = new CollectionView
        {
            ItemsSource = _viewModel.Seasons,
            IsGrouped = true,
            GroupHeaderTemplate = new DataTemplate(BuildGroupHeader),
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.Single,
            BackgroundColor = Themes.Current.Background,
        };

        list.SelectionChanged += async (_, args) =>
        {
            if (args.CurrentSelection.FirstOrDefault() is RegulationRow row)
            {
                list.SelectedItem = null;

                // Opens in the platform browser: the FIA keeps the page view and the copyright.
                await Launcher.OpenAsync(row.Link);
            }
        };

        return list;
    }

    private View BuildEmpty()
    {
        // Not an empty list: a read that failed leaves the sentence saying what failed in the status line, and until a
        // read finishes there is nothing to claim either way.
        return _viewModel.Status.Length == 0
            ? new VerticalStackLayout()
            : Surfaces.Card(
                Surfaces.Text(_viewModel.Status, Tokens.FontBody, Themes.Current.TextSecondary),
                new Thickness(0, Tokens.Space2, 0, 0));
    }

    private static View BuildGroupHeader()
    {
        var season = Surfaces.Mono(string.Empty, Tokens.FontSubtitle, Themes.Current.TextSecondary, bold: true);
        season.SetBinding(Label.TextProperty, nameof(RegulationSeason.Header));
        season.Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space1);

        return season;
    }

    private static View BuildRow()
    {
        var title = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary);
        title.SetBinding(Label.TextProperty, nameof(RegulationRow.Title));

        var meta = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        meta.SetBinding(Label.TextProperty, nameof(RegulationRow.Meta));

        var date = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        date.SetBinding(Label.TextProperty, nameof(RegulationRow.Date));
        date.HorizontalTextAlignment = TextAlignment.End;

        var text = new VerticalStackLayout { Spacing = 1, Children = { title, meta } };

        var row = new Grid
        {
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space1, Tokens.Space2),
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
        };

        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(RegulationRow.AccessibleText));
        row.Add(text, 0);
        row.Add(date, 1);

        return Surfaces.Row(row, Thickness.Zero);
    }
}
