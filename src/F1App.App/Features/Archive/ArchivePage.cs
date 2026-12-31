using System.Globalization;
using F1App.Services;
using F1App.Telemetry.Facts;
using F1App.Theme;

namespace F1App.Features.Archive;

/// <summary>The archive: every race since 1950 with its winner, plus the all-time record book.</summary>
/// <remarks>
/// Races and records are two views over one cache, switched by the segmented header rather than stacked:
/// a thousand-row list must not carry a second list under it in the same scroll. The record book is one
/// list with section headers, so drivers and constructors share the scroll they belong to.
/// </remarks>
public sealed class ArchivePage : ContentPage
{
    private readonly ArchiveViewModel _viewModel;
    private readonly ArchiveRaceDetailResolver _detailResolver;
    private readonly IServiceProvider _services;
    private readonly RaceArchiveDetails? _offlineDetails;
    private bool _loaded;
    private bool _openingRace;
    private readonly WidthSwitch _width;

    public ArchivePage(ArchiveViewModel viewModel, ArchiveRaceDetailResolver detailResolver, IServiceProvider services,
        RaceArchiveDetails? offlineDetails = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(detailResolver);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _detailResolver = detailResolver;
        _services = services;
        _offlineDetails = offlineDetails;
        BindingContext = viewModel;
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        Title = "Archive";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(ArchiveViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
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
            _viewModel.Status = $"archive unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "archive page");
        }
    }

    private View BuildContent()
    {
        var search = new Entry
        {
            AutomationId = "archive.search",
            Placeholder = "Search GP, circuit, country, winner…",
            PlaceholderColor = Themes.Current.TextSecondary,
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Colors.Transparent,
            FontFamily = Tokens.MonoFont,
            FontSize = Tokens.FontCaption,
            VerticalOptions = LayoutOptions.Center,
        };
        search.SetBinding(Entry.TextProperty, nameof(ArchiveViewModel.SearchText));
        search.Margin = new Thickness(Tokens.Space3, 0);

        var decade = new Picker
        {
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumWidthRequest = 88,
            VerticalOptions = LayoutOptions.Center,
            ItemsSource = (System.Collections.IList)_viewModel.Decades,
        };
        decade.SetBinding(Picker.SelectedIndexProperty, nameof(ArchiveViewModel.DecadeIndex));
        decade.Margin = new Thickness(Tokens.Space3, 0);

        // The fields sit in the app's own surface rather than the platform's underlined box: a search input and a
        // filter beside a rounded panel should look like the same screen.
        var searchField = Surfaces.Field(search, Tokens.MinTouchTarget);
        var decadeField = Surfaces.Field(decade, Tokens.MinTouchTarget);

        var onThisDay = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.LiveText, bold: true);
        onThisDay.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.OnThisDay));
        onThisDay.SetBinding(IsVisibleProperty, new Binding(nameof(ArchiveViewModel.OnThisDay), converter: new NotNullOrEmptyConverter()));
        onThisDay.Padding = new Thickness(Tokens.Space4, Tokens.Space1, Tokens.Space4, 0);

        var races = new CollectionView
        {
            AutomationId = "archive.races",
            ItemsSource = _viewModel.Races,
            Header = new VerticalStackLayout
            {
                Spacing = 0,
                Padding = new Thickness(0),
                Children =
                {
                    onThisDay,
                },
            },
            ItemTemplate = new DataTemplate(BuildRaceRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
            EmptyView = EmptyState(),
        };
        races.SetBinding(IsVisibleProperty, nameof(ArchiveViewModel.ShowRaces));
#if WINDOWS
        races.HandlerChanging += (_, args) =>
        {
            if (args.OldHandler?.PlatformView is Microsoft.UI.Xaml.Controls.ItemsView list)
            {
                list.ItemInvoked -= OnRaceItemInvoked;
            }
        };
        races.HandlerChanged += (_, _) =>
        {
            if (races.Handler?.PlatformView is Microsoft.UI.Xaml.Controls.ItemsView list)
            {
                list.IsItemInvokedEnabled = true;
                list.ItemInvoked += OnRaceItemInvoked;
            }
        };
#endif

        var records = RecordsPane();
        records.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(ArchiveViewModel.ShowRaces), converter: new InverseBoolConverter()));

        var syncPanel = SyncPanel();
        var coveragePanel = CoveragePanel();

        // Both lists live in the same cell; the segmented header decides which is on screen.
        var lists = new Grid { BackgroundColor = Themes.Current.Background, Children = { races, records } };

        var refresh = new RefreshView { Content = lists };
        refresh.Triggers.Add(new DataTrigger(typeof(RefreshView))
        {
            Binding = new Binding(nameof(ArchiveViewModel.IsSyncing)),
            Value = true,
            Setters = { new Setter { Property = RefreshView.IsRefreshingProperty, Value = false } },
        });
        refresh.Command = new Command(async () =>
        {
            await LoadAsync();

            // The pull spinner is the reader's; the vault download has its own progress above the list.
            refresh.IsRefreshing = false;
        });

        // Wide: races and the record book are both visible, so the segment is not needed. Phone: one at a time.
        if (_width.IsWide)
        {
            // Both panes are on screen at once here, so the RACES/RECORDS toggle does not apply: drop the
            // visibility bindings rather than leaving something that could hide a pane later.
            races.RemoveBinding(IsVisibleProperty);
            records.RemoveBinding(IsVisibleProperty);
            races.IsVisible = true;
            records.IsVisible = true;

            var split = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(0.62, GridUnitType.Star)),
                    new ColumnDefinition(new GridLength(0.38, GridUnitType.Star)),
                },
                ColumnSpacing = Tokens.Space3,
                BackgroundColor = Themes.Current.Background,
            };

            var wideLayout = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star),
                },
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = Tokens.Space2,
                BackgroundColor = Themes.Current.Background,
            };

            wideLayout.Add(searchField, 0, 0);
            wideLayout.Add(decadeField, 1, 0);

            // The races pane goes in with its RefreshView, not around it: the list is the refresh wrapper's
            // content, and adding it elsewhere would re-parent it out from under its own pull-to-refresh.
            Surfaces.Detach(records);

            split.Add(refresh, 0);
            split.Add(records, 1);

            wideLayout.Add(syncPanel, 0, 1);
            Grid.SetColumnSpan(syncPanel, 2);
            wideLayout.Add(coveragePanel, 0, 2);
            Grid.SetColumnSpan(coveragePanel, 2);
            var wideStatus = RestingStatus(refresh);
            wideLayout.Add(wideStatus, 0, 3);
            Grid.SetColumnSpan(wideStatus, 2);
            wideLayout.Add(split, 0, 4);
            Grid.SetColumnSpan(split, 2);
            return wideLayout;
        }

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            BackgroundColor = Themes.Current.Background,
        };

        var segment = Segment();
        layout.Add(segment, 0, 0);
        Grid.SetColumnSpan(segment, 2);

        layout.Add(searchField, 0, 1);
        layout.Add(decadeField, 1, 1);
        layout.Add(syncPanel, 0, 2);
        Grid.SetColumnSpan(syncPanel, 2);
        layout.Add(coveragePanel, 0, 3);
        Grid.SetColumnSpan(coveragePanel, 2);
        var status = RestingStatus(refresh);
        layout.Add(status, 0, 4);
        Grid.SetColumnSpan(status, 2);
        layout.Add(refresh, 0, 5);
        Grid.SetColumnSpan(refresh, 2);

        return layout;
    }

    /// <summary>
    /// What an empty list says, and — when there is nothing to show because nothing was ever downloaded — the
    /// button that starts the download.
    /// </summary>
    /// <remarks>
    /// A bare monospace "no races match" was the first thing a new reader saw. The empty state is the only screen
    /// that can explain where the data comes from, so it explains, and it offers the action instead of telling the
    /// reader to find one.
    /// </remarks>
    private View EmptyState()
    {
        var title = Surfaces.Text(string.Empty, Tokens.FontSubtitle, Themes.Current.TextPrimary, bold: true);
        title.AutomationId = "archive.empty.title";
        title.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.EmptyTitle));
        title.HorizontalTextAlignment = TextAlignment.Center;

        var body = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextSecondary);
        body.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.EmptyMessage));
        body.HorizontalTextAlignment = TextAlignment.Center;

        var download = new Button
        {
            AutomationId = "archive.download",
            Text = "Download the archive",
            BackgroundColor = Themes.Current.Live,
            TextColor = Colors.White,
            FontSize = Tokens.FontBody,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = Tokens.MinTouchTarget,
        };
        download.SetBinding(VisualElement.IsVisibleProperty, nameof(ArchiveViewModel.CanDownload));
        download.SetBinding(Button.CommandProperty, nameof(ArchiveViewModel.DownloadCommand));

        var stack = new VerticalStackLayout
        {
            Spacing = Tokens.Space3,
            Padding = new Thickness(Tokens.Space6, Tokens.Space6),
            VerticalOptions = LayoutOptions.Center,
            Children = { title, body, download },
        };

        return new Grid { Children = { stack } };
    }

    /// <summary>
    /// How much of the sport the podium and fastest-lap tables cover, with the action that fills in the rest.
    /// </summary>
    /// <remarks>
    /// Those tables are computed from season classifications, which are cached per season only once something opens
    /// that season. Without this strip a reader who has looked at one race sees a "MOST PODIUMS" table that looks like
    /// the record book of the whole sport. It states the coverage and offers the 38-minute pass as a choice.
    /// </remarks>
    private View CoveragePanel()
    {
        var caption = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        caption.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.CoverageCaption));

        var running = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        running.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.BackfillCaption));
        running.SetBinding(
            VisualElement.IsVisibleProperty,
            nameof(ArchiveViewModel.IsBackfilling));

        var fill = new Button
        {
            AutomationId = "archive.fill-records",
            Text = "Fill in the rest",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            FontSize = Tokens.FontCaption,
            HeightRequest = Tokens.MinTouchTarget,
        };
        fill.SetBinding(Button.CommandProperty, nameof(ArchiveViewModel.BackfillCommand));
        fill.SetBinding(
            VisualElement.IsVisibleProperty,
            new Binding(nameof(ArchiveViewModel.HasMissingClassifications)));

        var card = Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space2,
                Children = { caption, running, fill },
            },
            new Thickness(Tokens.Space3));

        // Only meaningful on the records view: the races list does not depend on classifications.
        card.SetBinding(
            VisualElement.IsVisibleProperty,
            new Binding(
                nameof(ArchiveViewModel.ShowRaces),
                converter: new InverseBoolConverter()));

        return card;
    }

    /// <summary>The archive download's own progress, shown while it runs and gone afterwards.</summary>
    private View SyncPanel()
    {
        var title = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        title.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.SyncTitle));

        var bar = new ProgressBar
        {
            ProgressColor = Themes.Current.Live,
            HeightRequest = 4,
            VerticalOptions = LayoutOptions.Center,
            BindingContext = _viewModel,
        };
        bar.SetBinding(ProgressBar.ProgressProperty, nameof(ArchiveViewModel.SyncFraction));
        SemanticProperties.SetDescription(bar, "Seasons downloaded");

        var caption = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        caption.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.SyncCaption));

        var card = Surfaces.Card(
            new VerticalStackLayout { Spacing = Tokens.Space2, Children = { title, bar, caption } },
            new Thickness(Tokens.Space3));

        card.SetBinding(VisualElement.IsVisibleProperty, nameof(ArchiveViewModel.IsSyncing));
        return card;
    }

    /// <summary>
    /// The strip along the bottom: how many races are stored, or why the archive could not be read.
    /// </summary>
    /// <remarks>
    /// Hidden while the download runs — the panel above the list owns that sentence, and a strip repeating
    /// "archive not synced yet" under a progress bar reads like a second, contradictory message.
    /// </remarks>
    private View RestingStatus(RefreshView refresh)
    {
        var status = Surfaces.StatusBar(
            _viewModel,
            nameof(ArchiveViewModel.Status),
            nameof(ArchiveViewModel.IsBusy),
            wrap: true,
            pullToRefresh: refresh);

        status.SetBinding(
            VisualElement.IsVisibleProperty,
            new Binding(nameof(ArchiveViewModel.IsSyncing), converter: new InverseBoolConverter()));

        var credit = new Button
        {
            AutomationId = "archive.seed-credit",
            BackgroundColor = Colors.Transparent,
            TextColor = Themes.Current.TextSecondary,
            FontSize = Tokens.FontCaption,
            LineBreakMode = LineBreakMode.WordWrap,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            HorizontalOptions = LayoutOptions.Start,
        };
        credit.SetBinding(Button.TextProperty, static (ArchiveViewModel vm) => vm.SeedCredit);
        credit.SetBinding(VisualElement.IsVisibleProperty,
            new Binding(nameof(ArchiveViewModel.SeedCredit), converter: new NotNullOrEmptyConverter()));
        SemanticProperties.SetHint(credit, "Opens the Creative Commons license");
        credit.Clicked += async (_, _) =>
        {
            try
            {
                await Launcher.OpenAsync("https://creativecommons.org/licenses/by/4.0/");
            }
            catch (Exception exception)
            {
                Diagnostics.Write("PAGE", exception, "archive attribution link");
            }
        };

        var intro = Surfaces.PageIntro("Find past race winners and records. Select a race for details.");
        intro.Margin = new Thickness(Tokens.Space4, Tokens.Space1);
        return new VerticalStackLayout { Children = { intro, credit, status } };
    }

    /// <summary>
    /// The record book with its official/normalised mode switch; normalised rows come from cached classifications only.
    /// </summary>
    private View RecordsPane()
    {
        var official = new CollectionView
        {
            ItemsSource = _viewModel.Records,
            ItemTemplate = new RecordRowTemplate(BuildRecordRow, BuildSectionHeader),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
        };
        official.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(ArchiveViewModel.IsNormalisedPoints), converter: new InverseBoolConverter()));

        var normalised = new CollectionView
        {
            ItemsSource = _viewModel.NormalisedRecords,
            ItemTemplate = new RecordRowTemplate(BuildRecordRow, BuildSectionHeader),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
        };
        normalised.SetBinding(IsVisibleProperty, nameof(ArchiveViewModel.IsNormalisedPoints));

        var rule = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        rule.LineBreakMode = LineBreakMode.WordWrap;
        rule.Padding = new Thickness(Tokens.Space4, Tokens.Space1, Tokens.Space4, 0);
        rule.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.NormalisedRuleCaption));
        rule.SetBinding(IsVisibleProperty, nameof(ArchiveViewModel.IsNormalisedPoints));

        var coverage = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        coverage.LineBreakMode = LineBreakMode.WordWrap;
        coverage.Padding = new Thickness(Tokens.Space4, Tokens.Space1, Tokens.Space4, Tokens.Space2);
        coverage.SetBinding(Label.TextProperty, nameof(ArchiveViewModel.NormalisedCoverageCaption));
        coverage.SetBinding(IsVisibleProperty, nameof(ArchiveViewModel.IsNormalisedPoints));

        var lists = new Grid
        {
            BackgroundColor = Themes.Current.Background,
            Children = { official, normalised },
        };

        var header = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { NormalisedMode(), rule, coverage },
        };

        var pane = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            BackgroundColor = Themes.Current.Background,
        };
        pane.Add(header, 0, 0);
        pane.Add(lists, 0, 1);
        return pane;
    }

    /// <summary>Official record book versus normalised current-points totals.</summary>
    private View NormalisedMode()
    {
        var official = SegmentButton("OFFICIAL", selected: true);
        official.AutomationId = "archive.official-points";
        official.SetBinding(
            Button.BackgroundColorProperty,
            new Binding(
                nameof(ArchiveViewModel.IsNormalisedPoints),
                converter: new SegmentSelectedConverter(),
                converterParameter: "inverse"));
        official.Clicked += (_, _) => _viewModel.IsNormalisedPoints = false;
        SemanticProperties.SetDescription(official, "Show the official record book");

        var normalised = SegmentButton("NORMALISED", selected: false);
        normalised.AutomationId = "archive.normalised-points";
        normalised.SetBinding(
            Button.BackgroundColorProperty,
            new Binding(
                nameof(ArchiveViewModel.IsNormalisedPoints),
                converter: new SegmentSelectedConverter()));
        normalised.Clicked += (_, _) => _viewModel.IsNormalisedPoints = true;
        SemanticProperties.SetDescription(normalised, "Show normalised points from cached Grand Prix classifications");

        return new HorizontalStackLayout
        {
            Spacing = Tokens.Space1,
            Padding = new Thickness(Tokens.Space4, Tokens.Space2, Tokens.Space4, 0),
            Children = { official, normalised },
        };
    }

    /// <summary>The two views: the races vault and the record book.</summary>
    private View Segment()
    {
        var racesButton = SegmentButton("RACES", selected: true);
        racesButton.AutomationId = "archive.segment.races";
        var recordsButton = SegmentButton("RECORDS", selected: false);
        recordsButton.AutomationId = "archive.segment.records";

        racesButton.SetBinding(
            Button.BackgroundColorProperty,
            new Binding(nameof(ArchiveViewModel.ShowRaces), converter: new SegmentSelectedConverter()));
        recordsButton.SetBinding(
            Button.BackgroundColorProperty,
            new Binding(
                nameof(ArchiveViewModel.ShowRaces),
                converter: new SegmentSelectedConverter(),
                converterParameter: "inverse"));

        racesButton.Clicked += (_, _) => _viewModel.ShowRaces = true;
        recordsButton.Clicked += (_, _) => _viewModel.ShowRaces = false;

        return new HorizontalStackLayout
        {
            Spacing = Tokens.Space1,
            Padding = new Thickness(Tokens.Space3, Tokens.Space2),
            Children = { racesButton, recordsButton },
        };
    }

    private static Button SegmentButton(string text, bool selected) => new()
    {
        Text = text,
        FontFamily = Tokens.MonoFont,
        FontSize = Tokens.FontCaption,
        FontAttributes = FontAttributes.Bold,
        TextColor = Themes.Current.TextPrimary,
        BackgroundColor = selected ? Themes.Current.SurfaceRaised : Themes.Current.SurfaceMuted,
        Padding = new Thickness(Tokens.Space3, Tokens.Space1),
    };

    private View BuildRaceRow()
    {
        var season = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary, bold: true);
        season.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Season));
        season.SetBinding(IsVisibleProperty, nameof(ArchiveRaceRow.ShowSeason));
        season.WidthRequest = 44;

        var round = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary);
        round.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Round));
        round.WidthRequest = 32;

        var name = Surfaces.Text("—", Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        name.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.RaceName));

        // 22x15 is the size the Track screen already uses for this artwork: the countries with no published flag
        // (Korea, Argentina, Morocco - measured) simply hide the image rather than show a placeholder.
        var flag = new Image
        {
            Aspect = Aspect.AspectFit,
            WidthRequest = 22,
            HeightRequest = 15,
            VerticalOptions = LayoutOptions.Center,
        };
        flag.SetBinding(Image.SourceProperty, nameof(ArchiveRaceRow.FlagUrl));
        flag.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(ArchiveRaceRow.FlagUrl), converter: new NotNullOrEmptyConverter()));

        var circuit = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary);
        circuit.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Circuit));

        var date = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary);
        date.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Date));

        var winner = Surfaces.Text("—", Tokens.FontCaption, Themes.Current.LiveText, bold: true);
        winner.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Winner));

        var detail = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary);
        detail.SetBinding(Label.TextProperty, nameof(ArchiveRaceRow.Detail));

        var body = new VerticalStackLayout
        {
            Spacing = 1,
            Children =
            {
                new HorizontalStackLayout { Spacing = Tokens.Space2, Children = { season, round, flag, name } },
                circuit,
                new HorizontalStackLayout { Spacing = Tokens.Space2, Children = { date, winner, detail } },
            },
        };

        var card = Surfaces.Row(body, Thickness.Zero);

        card.SetBinding(SemanticProperties.DescriptionProperty, nameof(ArchiveRaceRow.AccessibleText));

#if !WINDOWS
        var tap = new TapGestureRecognizer();
        tap.Tapped += (sender, args) =>
        {
            if (sender is BindableObject { BindingContext: ArchiveRaceRow race })
            {
                _ = OpenRaceAsync(race);
            }
        };

        card.GestureRecognizers.Add(tap);
#endif
        return card;
    }

#if WINDOWS
    private void OnRaceItemInvoked(Microsoft.UI.Xaml.Controls.ItemsView sender, Microsoft.UI.Xaml.Controls.ItemsViewItemInvokedEventArgs args)
    {
        // MAUI wraps each item for WinUI; the ungrouped native source is in the same order as Races.
        if (sender.ItemsSource is IList<object> items
            && items.IndexOf(args.InvokedItem) is var index
            && (uint)index < (uint)_viewModel.Races.Count)
        {
            _ = OpenRaceAsync(_viewModel.Races[index]);
        }
    }
#endif

    private async Task OpenRaceAsync(ArchiveRaceRow race)
    {
        if (_openingRace)
        {
            return;
        }

        _openingRace = true;
        try
        {
            var bundled = _offlineDetails?.Covers(race.SeasonNumber, race.RaceDate) == true;
            var round = bundled && race.RoundNumber > 0
                ? race.RoundNumber
                : race.RoundNumber > 0
                    ? race.RoundNumber
                    : await _detailResolver.ResolveRoundAsync(race.SeasonNumber, race.RaceDate, CancellationToken.None);

            if (round is null)
            {
                _viewModel.Status = "Jolpica race detail could not be verified.";
                return;
            }

            if (Shell.Current.CurrentPage == this
                && _services.GetService(typeof(Races.RaceDetailPage)) is Races.RaceDetailPage page)
            {
                page.Select(race.SeasonNumber, round.Value, race.RaceDate, race.RaceName, race.Circuit);
                await Shell.Current.Navigation.PushAsync(page);
            }
        }
        catch (Exception exception)
        {
            _viewModel.Status = "Race detail could not be opened.";
            Diagnostics.Write("PAGE", exception, "archive -> race detail");
        }
        finally
        {
            _openingRace = false;
        }
    }

    private View BuildRecordRow()
    {
        var rank = Surfaces.Mono("—", Tokens.FontBody, Themes.Current.TextSecondary, bold: true);
        rank.SetBinding(Label.TextProperty, nameof(RecordRow.Rank));
        rank.WidthRequest = 36;

        var name = Surfaces.Text("—", Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        name.SetBinding(Label.TextProperty, nameof(RecordRow.Name));

        var numbers = Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary);
        numbers.SetBinding(Label.TextProperty, nameof(RecordRow.Numbers));

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(36),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = Tokens.Space2,
        };

        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(RecordRow.AccessibleText));
        row.Add(rank, 0);
        row.Add(name, 1);
        row.Add(numbers, 2);

        return Surfaces.Row(row, Thickness.Zero);
    }

    private static View BuildSectionHeader()
    {
        var label = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextSecondary,
            Padding = new Thickness(Tokens.Space4, Tokens.Space2, Tokens.Space4, Tokens.Space1),
        };
        label.SetBinding(Label.TextProperty, nameof(RecordRow.Name));
        return label;
    }
}

/// <summary>Record-book rows: section titles get their own flat caption template.</summary>
internal sealed class RecordRowTemplate(Func<View> row, Func<View> section) : DataTemplateSelector
{
    private readonly DataTemplate _row = new(row);
    private readonly DataTemplate _section = new(section);

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        item is RecordRow { IsSection: true } ? _section : _row;
}

/// <summary>Bool to visibility: true shows the races vault, false the record book.</summary>
internal sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;
}

/// <summary>Highlights the active segment of the archive header.</summary>
internal sealed class SegmentSelectedConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var selected = parameter as string == "inverse" ? value is not true : value is true;
        return selected ? Themes.Current.SurfaceRaised : Themes.Current.SurfaceMuted;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
