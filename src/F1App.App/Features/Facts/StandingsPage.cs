using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>Championship tables for any season, and the archive's retirements by cause.</summary>
/// <remarks>
/// Pushed from Facts rather than folded into it: the champions wall holds seventy-odd rows in a virtualised list, and
/// turning that page into a stack of sections would cost the virtualisation to gain nothing.
/// </remarks>
public sealed class StandingsPage : ContentPage
{
    private readonly StandingsViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly Picker _season;
    private readonly Button _loadCauses;
    private bool _loaded;

    public StandingsPage(StandingsViewModel viewModel, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _services = services;
        BindingContext = viewModel;
        Title = "Standings";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _season = new Picker
        {
            Title = "Season",
            TextColor = Themes.Current.TextPrimary,
            HorizontalOptions = LayoutOptions.Fill,
            ItemDisplayBinding = null,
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

        SemanticProperties.SetDescription(_season, "Season whose championship tables are shown");

        _loadCauses = new Button
        {
            Text = "Load non-finishes",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            HeightRequest = 40,
            FontSize = 13,
        };

        SemanticProperties.SetDescription(
            _loadCauses,
            "Load this season's non-finishes by status: reads the season's classifications once, then cached");

        _loadCauses.Clicked += async (_, _) => await LoadCausesAsync();

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(StandingsViewModel.Status), () => _viewModel.Status);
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

    private async Task LoadCausesAsync()
    {
        try
        {
            await _viewModel.LoadCausesAsync(CancellationToken.None);
        }
        catch (Exception exception)
        {
            _viewModel.CauseHeadline = $"retirements unavailable: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "standings causes");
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
            _viewModel.Status = $"standings unavailable: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "standings page");
        }
        finally
        {
            // The tables are built from the view model's collections, and this page builds its layout once per load.
            // Without the rebuild the rows load (the status line says "25 drivers") and the screen stays empty - which
            // is what a reader reported as a failure, and what the 404 pass proved was not a 404 at all.
            Content = BuildContent();
        }
    }

    private View BuildContent()
    {
        Surfaces.Detach(_season, _loadCauses);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = Tokens.Space1,
            Children =
            {
                Surfaces.Text("STANDINGS", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
                _season,
            },
        };

        var sections = new VerticalStackLayout
        {
            Spacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space3),
            Children =
            {
                Table("DRIVERS' CHAMPIONSHIP", _viewModel.Drivers, openCareer: true),
                Table("CONSTRUCTORS' CHAMPIONSHIP", _viewModel.Constructors, openCareer: true, team: true),
                Causes(),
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
        layout.Add(new ScrollView { BackgroundColor = Themes.Current.Background, Content = sections }, 0, 1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(StandingsViewModel.Status), nameof(StandingsViewModel.IsBusy)),
            0,
            2);

        return layout;
    }

    private View Table(
        string title,
        System.Collections.ObjectModel.ObservableCollection<StandingDisplayRow> rows,
        bool openCareer = false,
        bool team = false)
    {
        var list = new VerticalStackLayout { Spacing = 0 };

        foreach (var row in rows)
        {
            var line = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(40)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(new GridLength(56)),
                },
                ColumnSpacing = Tokens.Space2,
                Padding = new Thickness(0, 6),
            };

            var position = Surfaces.Mono(row.Position, Tokens.FontBody, Themes.Current.TextSecondary, bold: true);
            var name = Surfaces.Text(row.Name, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
            var detail = Surfaces.Text(row.Detail, Tokens.FontCaption, Themes.Current.TextSecondary);
            var points = Surfaces.Mono(row.Points, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
            points.HorizontalTextAlignment = TextAlignment.End;

            line.Add(position, 0);
            line.Add(name, 1);
            line.Add(detail, 2);
            line.Add(points, 3);
            SemanticProperties.SetDescription(line, row.AccessibleText);

            if (openCareer && row.SubjectId.Length > 0)
            {
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) => await OpenCareerAsync(row, team);
                line.GestureRecognizers.Add(tap);
                SemanticProperties.SetHint(
                    line,
                    team ? "Opens the team's record across its names" : "Opens the driver's career sheet");
            }

            list.Add(Surfaces.Row(line, Thickness.Zero));
        }

        return Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space1,
                Children =
                {
                    Surfaces.Mono(title, Tokens.FontCaption, Themes.Current.TextSecondary),
                    list,
                },
            },
            new Thickness(0, 0, 0, Tokens.Space2));
    }

    private async Task OpenCareerAsync(StandingDisplayRow row, bool team)
    {
        try
        {
            if (team)
            {
                if (_services.GetService(typeof(TeamCareerPage)) is not TeamCareerPage sheet)
                {
                    return;
                }

                sheet.Select(row.SubjectId, row.Name);
                await Shell.Current.Navigation.PushAsync(sheet);
                return;
            }

            if (_services.GetService(typeof(DriverCareerPage)) is not DriverCareerPage page)
            {
                return;
            }

            page.Select(row.SubjectId, row.Name);
            await Shell.Current.Navigation.PushAsync(page);
        }
        catch (Exception exception)
        {
            F1App.Services.Diagnostics.Write("PAGE", exception, "standings -> driver");
        }
    }

    private View Causes()
    {
        var list = new VerticalStackLayout { Spacing = 0 };

        foreach (var row in _viewModel.Causes)
        {
            var line = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(72)),
                    new ColumnDefinition(GridLength.Star),
                },
                ColumnSpacing = Tokens.Space2,
                Padding = new Thickness(0, 6),
            };

            var count = Surfaces.Mono(row.Count, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
            var status = Surfaces.Text(row.Status, Tokens.FontBody, Themes.Current.TextSecondary);

            line.Add(count, 0);
            line.Add(status, 1);
            SemanticProperties.SetDescription(line, row.AccessibleText);
            list.Add(Surfaces.Row(line, Thickness.Zero));
        }

        return Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space1,
                Children =
                {
                    Surfaces.Mono("NON-FINISHES BY STATUS", Tokens.FontCaption, Themes.Current.TextSecondary),
                    _viewModel.Causes.Count == 0 ? _loadCauses : list,
                    Surfaces.Mono(_viewModel.CauseHeadline, Tokens.FontCaption, Themes.Current.TextSecondary),
                },
            },
            new Thickness(0, 0, 0, Tokens.Space2));
    }
}
