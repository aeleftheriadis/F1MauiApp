using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Season;

/// <summary>Season hub: pick a year, see the rounds in local time with the next race called out.</summary>
public sealed class SeasonHubPage : ContentPage
{
    private readonly SeasonHubViewModel _viewModel;
    private readonly Picker _year;
    private readonly Image _heroArt = new();

    /// <summary>The frame around <see cref="_heroArt"/>, hidden while there is nothing to put in it.</summary>
    private readonly Border _heroArtFrame = new()
    {
        StrokeThickness = 0,
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
        BackgroundColor = Themes.Current.SurfaceMuted,
        Content = null,
    };
    private readonly F1Images _images;
    private readonly IServiceProvider _services;
    private bool _loaded;
    private readonly WidthSwitch _width;
#if WINDOWS
    private (Races.RaceDetailPage Page, Button Action, SeasonRound Round)? _raceDetailsReturn;
#endif

    public SeasonHubPage(SeasonHubViewModel viewModel, F1Images images, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _images = images;
        _services = services;
        BindingContext = viewModel;
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        Title = "Season";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _year = new Picker
        {
            AutomationId = "SeasonYearPicker",
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
            ItemsSource = (System.Collections.IList)_viewModel.Years,
            SelectedIndex = _viewModel.YearIndex,
        };
        _year.SelectedIndexChanged += async (_, _) =>
        {
            if (_year.SelectedIndex >= 0)
            {
                _viewModel.YearIndex = _year.SelectedIndex;
                await LoadAsync(refresh: false);
            }
        };

        Content = BuildContent();

        Themes.RebuildOnChange(this, BuildContent);
        A11y.WatchStatus(_viewModel, nameof(SeasonHubViewModel.Status), () => _viewModel.Status);
    }

    /// <inheritdoc />
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        _width.Observe(width);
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

#if WINDOWS
    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var target = _raceDetailsReturn;
        _raceDetailsReturn = null;
        // Shell can report a Back to the section root as PopToRoot, even with one detail page.
        if (target is not { } origin || args.PreviousPage != origin.Page
            || args.NavigationType is not (NavigationType.Pop or NavigationType.PopToRoot))
        {
            return;
        }

        // Let WinUI finish arranging the retained list before asking for focus.
        Dispatcher.Dispatch(() =>
        {
            if (Shell.Current?.CurrentPage == this && origin.Action.IsLoaded && origin.Action.Window == Window
                && origin.Action.IsVisible && origin.Action.IsEnabled
                && ReferenceEquals(origin.Action.BindingContext, origin.Round))
            {
                origin.Action.Focus();
            }
        });
    }
#endif

    /// <summary>Loads the next race's circuit card, and hides its frame when it cannot.</summary>
    /// <remarks>
    /// The frame used to stay: a 118 pt grey panel above the next-race details, which reads as a broken image rather
    /// than as art that has not arrived. A missing source now takes the frame with it.
    /// </remarks>
    private async Task ApplyHeroArtAsync()
    {
        try
        {
            var title = _viewModel.HeroTitle;
            var circuitImage = _viewModel.HeroCircuitImage;
            var art = await _images
                .CircuitForMeetingAsync(title, circuitImage, CancellationToken.None)
                .ConfigureAwait(true);

            if (!string.Equals(title, _viewModel.HeroTitle, StringComparison.Ordinal)
                || !string.Equals(circuitImage, _viewModel.HeroCircuitImage, StringComparison.Ordinal))
            {
                return;
            }

            _heroArt.Source = art;
            _heroArtFrame.IsVisible = art is not null;
        }
        catch (Exception exception)
        {
            Diagnostics.Write("PAGE", exception, "season hero art");
        }
    }

    private async Task LoadAsync(bool refresh)
    {
        try
        {
            var pending = _viewModel.LoadAsync(refresh, CancellationToken.None);
            if (_viewModel.IsColdLoading)
            {
                _heroArt.Source = null;
                _heroArtFrame.IsVisible = false;
            }

            await pending;
            _ = ApplyHeroArtAsync();
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"calendar unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "season hub");
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_year);


        var headline = Bind(Surfaces.Text("season", Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty, nameof(SeasonHubViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = Tokens.Space1,
            BackgroundColor = Themes.Current.Surface,
            Children =
            {
                new HorizontalStackLayout
                {
                    Spacing = Tokens.Space2,
                    Children =
                    {
                        new BoxView
                        {
                            WidthRequest = 4,
                            HeightRequest = 26,
                            CornerRadius = 2,
                            Color = Themes.Current.Live,
                            VerticalOptions = LayoutOptions.Center,
                        },
                        headline,
                    },
                },
                Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
                    Label.TextProperty, nameof(SeasonHubViewModel.Subhead)),
                Surfaces.PageIntro(
                    "Jolpica race calendar. Open a round for details or replay its race."),
                Surfaces.Mono("Times shown in your timezone", Tokens.FontCaption, Themes.Current.TextSecondary),
                // The last picker outside a surface: FlatFields removes the platform's underline and the fill with it,
                // so a bare picker reads as loose text. This one is the app's home screen.
                YearField(),
            },
        };

        // The next race is the screen's focal point, so it carries the circuit artwork; the rounds keep their
        // text rows. A thumbnail on every row would put 23 remote images behind a scroll for one screenful.
        _heroArt.Aspect = Aspect.AspectFill;
        _heroArt.HeightRequest = _width.IsWide ? 118 : 84;
        // The frame is a field so its visibility can follow the art, so it must leave the previous tree first - the
        // same rule every other page follows with its reused controls. Without this, a theme change rebuilds the page
        // and Android throws "The specified child already has a parent".
        Surfaces.Detach(_heroArtFrame);
        _heroArtFrame.BackgroundColor = Themes.Current.SurfaceMuted;
        _heroArtFrame.Content = _heroArt;
        var heroArtFrame = _heroArtFrame;

        var hero = Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    heroArtFrame,
                    Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true),
                        Label.TextProperty, nameof(SeasonHubViewModel.HeroLabel)),
                    Bind(Surfaces.Text("—", Tokens.FontSubtitle, Themes.Current.TextPrimary, bold: true),
                        Label.TextProperty, nameof(SeasonHubViewModel.HeroTitle)),
                    Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
                        Label.TextProperty, nameof(SeasonHubViewModel.HeroDetail)),
                    Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TeleCyan, bold: true),
                        Label.TextProperty, nameof(SeasonHubViewModel.HeroCountdown)),
                },
            },
            new Thickness(Tokens.Space3, Tokens.Space1));

        var list = new CollectionView
        {
            ItemsSource = _viewModel.Rounds,
            ItemTemplate = new DataTemplate(BuildRow),
            Footer = Surfaces.JolpicaCredit(),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
        };

        var refresh = new RefreshView { Content = list };
        refresh.Command = new Command(async () =>
        {
            if (_viewModel.Rounds.Count == 0)
            {
                refresh.IsRefreshing = false;
            }

            await LoadAsync(refresh: true);
            refresh.IsRefreshing = false;
        });

        refresh.SetBinding(IsVisibleProperty, nameof(SeasonHubViewModel.ShowCalendar));
        var loading = Surfaces.LoadingPlaceholder(_viewModel, nameof(SeasonHubViewModel.IsColdLoading), "Loading calendar…", "season.loading");
        var rounds = new Grid { Children = { refresh, loading } };
        var status = Surfaces.StatusBar(_viewModel, nameof(SeasonHubViewModel.Status), nameof(SeasonHubViewModel.IsBusy),
            wrap: true, pullToRefresh: refresh);
        status.SetBinding(IsVisibleProperty, nameof(SeasonHubViewModel.ShowCalendar));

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

        // Wide: the next-race hero sits beside the rounds instead of pushing them off the first screen.
        // It sizes to its content: a card stretched down an empty column reads as a broken layout.
        hero.VerticalOptions = LayoutOptions.Start;
        layout.Add(header, 0, 0);
        layout.Add(
            Responsive.IsWide
                ? Responsive.Panes(rounds, hero, primaryShare: 0.68, wide: _width.IsWide)
                : StackHeroAbove(hero, rounds),
            0,
            1);
        layout.Add(status, 0, 2);
        return layout;
    }

    /// <summary>Phone: the hero card above the rounds, in one column.</summary>
    private View YearField()
    {
        var field = Surfaces.Field(_year, Tokens.MinTouchTarget);
        if (!Responsive.IsPhone)
        {
            field.WidthRequest = 280;
            field.HorizontalOptions = LayoutOptions.Start;
        }

        return field;
    }

    private static View StackHeroAbove(View hero, View list)
    {
        var grid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            BackgroundColor = Themes.Current.Background,
        };

        grid.Add(hero, 0, 0);
        grid.Add(list, 0, 1);
        return grid;
    }

    private View BuildRow()
    {
        var round = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true),
            Label.TextProperty, nameof(SeasonRound.Round));

        var name = Bind(Surfaces.Text("—", Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty, nameof(SeasonRound.Name));

        var circuit = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty, nameof(SeasonRound.Circuit));

        var when = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TeleCyan),
            Label.TextProperty, nameof(SeasonRound.When));

        var state = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TeleYellow, bold: true),
            Label.TextProperty, nameof(SeasonRound.State));

        var meta = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
        };
        meta.Add(when, 0);
        meta.Add(state, 1);

        var body = new VerticalStackLayout
        {
            Spacing = 1,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            Children = { new HorizontalStackLayout { Spacing = Tokens.Space2, Children = { round, name } }, circuit, meta },
        };

        var details = new Button
        {
            Text = "Open race details",
            FontSize = Tokens.FontCaption,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
        };
        details.SetBinding(AutomationIdProperty, nameof(SeasonRound.DetailsAutomationId));
        details.Clicked += async (_, _) =>
        {
            if (details.BindingContext is SeasonRound round)
            {
                await OpenRaceDetailsAsync(details, round);
            }
        };

        var replay = new Button
        {
            Text = "Replay race",
            FontSize = Tokens.FontCaption,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
        };
        replay.SetBinding(AutomationIdProperty, nameof(SeasonRound.ReplayAutomationId));
        replay.SetBinding(IsEnabledProperty, nameof(SeasonRound.CanReplay));
        replay.Clicked += async (_, _) =>
        {
            if (replay.BindingContext is SeasonRound round)
            {
                try
                {
                    // Switching what every other screen follows is a real action: it gets feedback.
                    Feedback.Click();
                    await _viewModel.ReplayAsync(round, CancellationToken.None);
                }
                catch (Exception exception)
                {
                    _viewModel.Status = $"replay unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
                    Diagnostics.Write("PAGE", exception, "season round replay");
                }
            }
        };

        body.Children.Add(new HorizontalStackLayout
        {
            Spacing = Tokens.Space2,
            Children = { details, replay },
        });

        return Surfaces.Row(body, Thickness.Zero);
    }

    private async Task OpenRaceDetailsAsync(Button action, SeasonRound round)
    {
        try
        {
            await SeasonHubViewModel.TryOpenRaceDetailsAsync(
                round.Race,
                DateTimeOffset.UtcNow,
                async race =>
                {
                    if (Shell.Current.CurrentPage == this
                        && _services.GetService(typeof(Races.RaceDetailPage)) is Races.RaceDetailPage page)
                    {
                        page.Select(
                            race.Season,
                            race.Round,
                            DateOnly.FromDateTime(race.RaceStart.UtcDateTime),
                            race.Name,
                            race.Circuit.Name);
                        await Shell.Current.Navigation.PushAsync(page);
#if WINDOWS
                        if (Shell.Current.CurrentPage == page)
                        {
                            _raceDetailsReturn = (page, action, round);
                        }
#endif
                    }
                },
                reason => _viewModel.Status = reason);
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"race details unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "season race details");
        }
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
