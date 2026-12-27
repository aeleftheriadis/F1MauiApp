using F1App.Domain;
using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Results;

/// <summary>Historical timing: pick a session from the weekend, read its published classification.</summary>
public sealed class ResultsPage : ContentPage
{
    private readonly ResultsViewModel _viewModel;
    private readonly IServiceProvider _services;
    private readonly Picker _picker;
    private readonly Button _replayButton;
    private readonly Button _timingButton;
    private readonly Button _mapButton;
    private WeekendSchedule? _contextSchedule;
    private SessionSlot? _contextSlot;
    private bool _contextLoaded;
    private bool _settingDefaultSession;
    private CancellationTokenSource? _visit;
#if WINDOWS
    private (Page Child, Button Link)? _replayReturn;
#endif

    private readonly WidthSwitch _width;

    public ResultsPage(ResultsViewModel viewModel, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(services);

        _viewModel = viewModel;
        _services = services;
        BindingContext = viewModel;
        Title = "Results";
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _picker = new Picker
        {
            AutomationId = "results.session",
            Title = "Session",
            ItemsSource = viewModel.SessionNames,
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
            HorizontalOptions = LayoutOptions.Fill,
        };
        _picker.SelectedIndexChanged += async (_, _) =>
        {
            if (!_settingDefaultSession && _picker.SelectedIndex >= 0 && _visit is { } visit)
            {
                await _viewModel.SelectSessionAsync(_picker.SelectedIndex, visit.Token);
            }
        };

        var replay = new Button
        {
            AutomationId = "results.replay",
            Text = "Replay this session",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HeightRequest = Tokens.MinTouchTarget,
        };

        replay.Clicked += async (_, _) =>
        {
            replay.IsEnabled = false;
            try
            {
                await _viewModel.ReplaySelectedAsync(CancellationToken.None);
            }
            catch (Exception exception)
            {
                _viewModel.ReplayStatus = $"could not switch replay: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }
            finally
            {
                replay.IsEnabled = true;
            }
        };

        _replayButton = replay;

        _timingButton = new Button
        {
            Text = "View replay timing",
            AutomationId = "results.replay.timing",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HeightRequest = Tokens.MinTouchTarget,
        };
        _timingButton.SetBinding(IsVisibleProperty, nameof(ResultsViewModel.HasReplayLinks));
        _timingButton.Clicked += async (_, _) => await OpenReplayAsync(timing: true);

        _mapButton = new Button
        {
            Text = "View replay map",
            AutomationId = "results.replay.map",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            HeightRequest = Tokens.MinTouchTarget,
        };
        _mapButton.SetBinding(IsVisibleProperty, nameof(ResultsViewModel.HasReplayLinks));
        _mapButton.Clicked += async (_, _) => await OpenReplayAsync(timing: false);

        // No button at all rather than a dead one: a disabled Button keeps its colours on both platforms, so the only
        // unambiguous "this cannot be replayed" is its absence plus the sentence the status line carries.
        replay.SetBinding(IsVisibleProperty, nameof(ResultsViewModel.CanReplay));
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);

        A11y.WatchStatus(_viewModel, nameof(ResultsViewModel.Status), () => _viewModel.Status);
        A11y.WatchStatus(_viewModel, nameof(ResultsViewModel.ReplayStatus), () => _viewModel.ReplayStatus);

        ToolbarItems.Add(new ToolbarItem("Reload", null, async () => await LoadAsync(reload: true), ToolbarItemOrder.Secondary));
    }

    /// <summary>Fixes this pushed visit to one Weekend session; the shared picker is not touched.</summary>
    public void SetSessionContext(WeekendSchedule schedule, SessionSlot slot)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        ArgumentNullException.ThrowIfNull(slot);

        _contextSchedule = schedule;
        _contextSlot = slot;
        _contextLoaded = false;
        _viewModel.SetSessionContext(schedule, slot);
        Title = slot.Name;
        Content = BuildContent();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        _width.Observe(width);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _visit ??= new CancellationTokenSource();
        if (_viewModel.IsContextual)
        {
            if (!_contextLoaded)
            {
                _contextLoaded = true;
                _ = LoadContextAsync();
            }

            return;
        }

        if (_picker.SelectedIndex < 0)
        {
            _ = LoadAsync();
        }
    }

    protected override void OnDisappearing()
    {
        var visit = _visit;
        _visit = null;
        visit?.Cancel();
        visit?.Dispose();
        base.OnDisappearing();
    }

    private async Task LoadContextAsync()
    {
        if (_contextSchedule is { } schedule && _contextSlot is { } slot && _visit is { } visit && !_viewModel.IsBusy)
        {
            await _viewModel.LoadContextAsync(schedule, slot, visit.Token);
        }
    }

    private async Task OpenReplayAsync(bool timing)
    {
        try
        {
            if (_viewModel.ReplayGeneration is not > 0)
            {
                return;
            }

            if (Shell.Current.CurrentPage != this)
            {
                return;
            }

            if (timing
                && _services.GetService(typeof(TimingTower.TimingTowerPage)) is TimingTower.TimingTowerPage timingPage)
            {
                timingPage.SetReplayContext(_viewModel.ReplayGeneration);
                await Shell.Current.Navigation.PushAsync(timingPage);
#if WINDOWS
                RememberReturn(timingPage, _timingButton);
#endif
            }
            else if (!timing
                && _services.GetService(typeof(TrackMap.TrackMapPage)) is TrackMap.TrackMapPage mapPage)
            {
                mapPage.SetReplayContext(_viewModel.ReplayGeneration);
                await Shell.Current.Navigation.PushAsync(mapPage);
#if WINDOWS
                RememberReturn(mapPage, _mapButton);
#endif
            }
        }
        catch (Exception exception)
        {
            _viewModel.ReplayStatus = $"could not open replay view: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "results -> replay view");
        }
    }

#if WINDOWS
    private void RememberReturn(Page child, Button link)
    {
        if (Shell.Current.CurrentPage == child)
        {
            _replayReturn = (child, link);
        }
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);

        var target = _replayReturn;
        _replayReturn = null;
        // Only a Back from the replay child this page opened returns focus to the link that opened it.
        if (target is not { } origin || args.PreviousPage != origin.Child
            || args.NavigationType is not (NavigationType.Pop or NavigationType.PopToRoot))
        {
            return;
        }

        // Let WinUI finish arranging the retained list before asking for focus (as Season Hub does).
        Dispatcher.Dispatch(() =>
        {
            if (Shell.Current?.CurrentPage == this && origin.Link.IsLoaded && origin.Link.Window == Window
                && origin.Link.IsVisible && origin.Link.IsEnabled)
            {
                origin.Link.Focus();
            }
        });
    }
#endif

    private async Task LoadAsync(bool reload = false)
    {
        if (_viewModel.IsBusy || _visit is not { } visit)
        {
            return;
        }

        if (_viewModel.IsContextual)
        {
            await LoadContextAsync();
            return;
        }

        try
        {
            // The timetable belongs to shared race selection, not this visit. Only the classification is cancelled on Back.
            var index = await _viewModel.EnsureScheduleAsync(refresh: reload, CancellationToken.None);
            if (_visit is not { } current || !ReferenceEquals(current, visit))
            {
                return;
            }

            if (index >= 0)
            {
                _settingDefaultSession = true;
                _picker.SelectedIndex = index;
                _settingDefaultSession = false;
                await _viewModel.SelectSessionAsync(index, visit.Token);
            }
        }
        catch (Exception exception)
        {
            if (ReferenceEquals(_visit, visit))
            {
                _viewModel.Status = $"could not load results: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "results page");
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_picker, _replayButton, _timingButton, _mapButton);
        _replayButton.TextColor = Themes.Current.TextPrimary;
        _replayButton.BackgroundColor = Themes.Current.SurfaceMuted;
        _timingButton.TextColor = Themes.Current.TextPrimary;
        _timingButton.BackgroundColor = Themes.Current.SurfaceMuted;
        _mapButton.TextColor = Themes.Current.TextPrimary;
        _mapButton.BackgroundColor = Themes.Current.SurfaceMuted;
        _picker.IsVisible = !_viewModel.IsContextual;

        var replayStatus = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        replayStatus.LineBreakMode = LineBreakMode.WordWrap;
        replayStatus.SetBinding(Label.TextProperty, nameof(ResultsViewModel.ReplayStatus));
        replayStatus.SetBinding(IsVisibleProperty, new Binding(nameof(ResultsViewModel.ReplayStatus), converter: new NotNullOrEmptyConverter()));

        var status = Surfaces.StatusBar(_viewModel, nameof(ResultsViewModel.Status), nameof(ResultsViewModel.IsBusy), wrap: true);
        var loading = Surfaces.LoadingPlaceholder(_viewModel, nameof(ResultsViewModel.IsColdLoading), "Loading session results…", "results.loading");
        status.SetBinding(IsVisibleProperty, nameof(ResultsViewModel.ShowResults));

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                Bind(new Label
                {
                    FontSize = Tokens.FontTitle,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Themes.Current.TextPrimary,
                }, Label.TextProperty, nameof(ResultsViewModel.Headline)),
                Field(_picker),
                Capped(_replayButton),
                Capped(_timingButton),
                Capped(_mapButton),
                // The one stateful action in the app: pressing it changes what Timing and Track show, and neither of
                // those screens is visible from here. Saying so costs one line and removes the guesswork.
                Surfaces.PageIntro("Session results from OpenF1, or a Jolpica race classification when OpenF1 is restricted. Replay a recorded session when available."),
                replayStatus,
                status,
            },
        };

        var list = new CollectionView
        {
            ItemsSource = _viewModel.Rows,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
            Header = BuildColumnHeader(_width.IsWide),

            // A header over zero rows is not an empty state: it is a table that looks broken. Say what is missing.
            EmptyView = Surfaces.Text(
                "No rows to display. Check the status above for details.",
                Tokens.FontBody,
                Themes.Current.TextSecondary),
        };

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            BackgroundColor = Themes.Current.Background,
        };

        list.SetBinding(IsVisibleProperty, nameof(ResultsViewModel.ShowResults));
        layout.Add(header, 0, 0);
        layout.Add(list, 0, 1);
        layout.Add(loading, 0, 1);
        return layout;
    }

    /// <summary>
    /// Column widths, wide or narrow.
    /// </summary>
    /// <remarks>
    /// A 390 pt phone cannot hold ten columns: the last four fell off the right edge and were unreachable, which
    /// is worse than not showing them. Narrow keeps position, driver, best lap, gap and official result - the
    /// columns a classification is read for - and drops the three sector times, the tyre and the pit count.
    /// Zero hides a column; -1 lets the official result use the remaining width on a phone.
    /// </remarks>
    private static double[] ColumnWidths(bool wide) =>
        wide
            ? [4, 34, 54, 82, 58, 58, 58, 72, 68, 30, -1]
            : [4, 30, 44, 78, 0, 0, 0, -1, 0, 0, 0];

    private static View BuildColumnHeader(bool wide)
    {
        var widths = ColumnWidths(wide);
        var grid = Grid(widths);

        string[] captions = ["", "P", "DRV", "BEST LAP", "S1", "S2", "S3", "GAP", "TYRE", "PIT", "OFFICIAL"];

        for (var i = 0; i < captions.Length; i++)
        {
            if (widths[i] == 0 || captions[i].Length == 0)
            {
                continue;
            }

            grid.Add(new Label
            {
                Text = captions[i],
                FontSize = Tokens.FontCaption,
                FontFamily = Tokens.MonoFont,
                TextColor = Themes.Current.TextSecondary,
                HorizontalTextAlignment = i == 1 ? TextAlignment.End : TextAlignment.Start,
            }, i);
        }

        return grid;
    }

    private View BuildRow()
    {
        var wide = _width.IsWide;
        var widths = ColumnWidths(wide);

        var grid = Grid(widths);
        var columns = new List<int>();
        for (var i = 0; i < widths.Length; i++)
        {
            if (widths[i] != 0)
            {
                columns.Add(i);
            }
        }

        grid.Padding = new Thickness(Tokens.Space2, Tokens.Space1);

        var teamRule = new BoxView
        {
            WidthRequest = 3,
            HeightRequest = 20,
            CornerRadius = 1.5f,
            VerticalOptions = LayoutOptions.Center,
        };
        teamRule.SetBinding(BoxView.ColorProperty, nameof(TimingDisplayRow.TeamColor));

        void Place(View view, int column)
        {
            if (columns.Contains(column))
            {
                grid.Add(view, column);
            }
        }

        // The rule lives in its own 4 dp column: overlapping the rank cell hid the first digit of 10 and 11.
        Place(teamRule, 0);
        Place(Cell(nameof(TimingDisplayRow.Position), Themes.Current.TextSecondary, TextAlignment.End), 1);
        Place(Cell(nameof(TimingDisplayRow.Code), Themes.Current.TextPrimary, TextAlignment.Start, bold: true), 2);
        Place(Cell(nameof(TimingDisplayRow.BestLap), Themes.Current.TextPrimary, TextAlignment.Start), 3);
        Place(Cell(nameof(TimingDisplayRow.Sector1), nameof(TimingDisplayRow.Sector1Color), TextAlignment.Start), 4);
        Place(Cell(nameof(TimingDisplayRow.Sector2), nameof(TimingDisplayRow.Sector2Color), TextAlignment.Start), 5);
        Place(Cell(nameof(TimingDisplayRow.Sector3), nameof(TimingDisplayRow.Sector3Color), TextAlignment.Start), 6);
        Place(Cell(nameof(TimingDisplayRow.Gap), Themes.Current.TextSecondary, TextAlignment.Start), 7);
        Place(Cell(nameof(TimingDisplayRow.Tyre), Themes.Current.TextSecondary, TextAlignment.Start), 8);
        Place(Cell(nameof(TimingDisplayRow.Pits), Themes.Current.TextSecondary, TextAlignment.End), 9);
        var official = Cell(nameof(TimingDisplayRow.Official), Themes.Current.TextSecondary, TextAlignment.Start);
        official.LineBreakMode = LineBreakMode.WordWrap;
        Place(official, 10);

        if (wide)
        {
            grid.SetBinding(SemanticProperties.DescriptionProperty, nameof(TimingDisplayRow.AccessibleText));
            return grid;
        }

        var phoneDetail = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,
            LineBreakMode = LineBreakMode.WordWrap,
        };
        phoneDetail.SetBinding(Label.TextProperty, nameof(TimingDisplayRow.PhoneDetail));
        var phoneRow = new VerticalStackLayout { Spacing = 0, Children = { grid, phoneDetail } };
        phoneRow.SetBinding(SemanticProperties.DescriptionProperty, nameof(TimingDisplayRow.AccessibleText));
        return phoneRow;
    }

    private static Grid Grid(params double[] widths)
    {
        var grid = new Grid { ColumnSpacing = Tokens.Space1, MinimumHeightRequest = 40 };

        foreach (var width in widths)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(width < 0 ? GridLength.Star : new GridLength(width)));
        }

        return grid;
    }

    private static Label Cell(string path, string colourPath, TextAlignment alignment)
    {
        var label = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            HorizontalTextAlignment = alignment,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
        };

        label.SetBinding(Label.TextProperty, path);
        label.SetBinding(Label.TextColorProperty, colourPath);
        return label;
    }

    private static Label Cell(string path, Color color, TextAlignment alignment, bool bold = false)
    {
        var label = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = bold ? Tokens.MonoFont : Tokens.MonoFont,
            TextColor = color,
            HorizontalTextAlignment = alignment,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
        };

        label.SetBinding(Label.TextProperty, path);
        return label;
    }

    private View Field(View input)
    {
        var field = Surfaces.Field(input, Tokens.MinTouchTarget);
        if (_width.IsWide)
        {
            field.WidthRequest = 520;
            field.HorizontalOptions = LayoutOptions.Start;
        }

        return field;
    }

    private Button Capped(Button button)
    {
        if (_width.IsWide)
        {
            button.WidthRequest = 260;
            button.HorizontalOptions = LayoutOptions.Start;
        }

        return button;
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
