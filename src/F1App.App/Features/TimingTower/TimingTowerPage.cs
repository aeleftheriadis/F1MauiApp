using F1App.Theme;

namespace F1App.Features.TimingTower;

/// <summary>The recorded timing tower: virtualized rows updated in place.</summary>
public sealed class TimingTowerPage : ContentPage
{
    // Android's scaled monospace needs more room for two-digit car numbers and the DRIVER caption.
    private static readonly double[] ColumnWidths = DeviceInfo.Current.Platform == DevicePlatform.Android
        ? [35d, 62d, 46d, 40d, 30d, 43d, 34d]
        : [30d, 54d, 54d, 46d, 28d, 40d, 28d];

    private static readonly string[] ColumnCaptions = ["#", "DRIVER", "SPEED", "GEAR", "DRS", "THR", "BRK"];

    private readonly TimingTowerViewModel _viewModel;
    private readonly IDispatcherTimer _renderTimer;

    public TimingTowerPage(TimingTowerViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Timing";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);

        _renderTimer = Dispatcher.CreateTimer();
        _renderTimer.Interval = TimeSpan.FromMilliseconds(33);
        _renderTimer.Tick += (_, _) =>
        {
            if (_viewModel.Render() is { } reason)
            {
                A11y.Announce(reason);
            }
        };
    }

    /// <summary>Limits this pushed visit to one accepted replay generation.</summary>
    public void SetReplayContext(long expectedGeneration)
    {
        _viewModel.SetReplayContext(expectedGeneration);
        Title = "Replay timing";
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _renderTimer.Start();
    }

    protected override void OnDisappearing()
    {
        _renderTimer.Stop();
        base.OnDisappearing();
    }

    private View BuildContent()
    {
        var headline = new Label
        {
            FontSize = Tokens.FontTitle,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
            Text = "Recorded timing",
        };
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space1,
            Children =
            {
                BuildSourceBadge(),
                headline,
                Surfaces.PageIntro(
                    "Car telemetry from OpenF1 recordings. Numbers are car IDs, not positions."),
            },
        };
        var status = Bind(new Label
        {
            FontSize = Tokens.FontBody,
            TextColor = Themes.Current.TextSecondary,
            FontFamily = Tokens.MonoFont,
        }, Label.TextProperty, nameof(TimingTowerViewModel.StatusLine));
        status.SetBinding(IsVisibleProperty, nameof(TimingTowerViewModel.ShowTiming));
        header.Children.Add(status);

        // Conditions and flags sit above the tower: they explain the numbers underneath rather than replacing them.
        header.Children.Add(Bind(new Label
        {
            FontSize = Tokens.FontCaption,
            TextColor = Themes.Current.TextSecondary,
            FontFamily = Tokens.MonoFont,
        }, Label.TextProperty, nameof(TimingTowerViewModel.Conditions)));

        header.Children.Add(Bind(new Label
        {
            FontSize = Tokens.FontCaption,
            TextColor = Themes.Current.TextSecondary,
            FontFamily = Tokens.MonoFont,
            LineBreakMode = LineBreakMode.WordWrap,
        }, Label.TextProperty, nameof(TimingTowerViewModel.RaceControl)));

        var columnHeader = BuildColumnHeader();

        var list = new CollectionView
        {
            ItemsSource = _viewModel.Rows,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
            Margin = new Thickness(Tokens.Space2, 0),
        };

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            BackgroundColor = Themes.Current.Background,
        };

        columnHeader.SetBinding(IsVisibleProperty, nameof(TimingTowerViewModel.ShowTiming));
        list.SetBinding(IsVisibleProperty, nameof(TimingTowerViewModel.ShowTiming));
        layout.Add(header, 0, 0);
        layout.Add(columnHeader, 0, 1);
        layout.Add(list, 0, 2);
        layout.Add(Surfaces.LoadingPlaceholder(_viewModel, nameof(TimingTowerViewModel.IsLoading), "Loading timing…", "timing.loading",
            statusPath: nameof(TimingTowerViewModel.StatusLine)), 0, 2);

        return layout;
    }

    private View BuildSourceBadge()
    {
        var badge = Bind(new Label
        {
            AutomationId = "timing.session",
            FontSize = Tokens.FontCaption,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
            FontFamily = Tokens.MonoFont,
            Padding = new Thickness(Tokens.Space2, Tokens.Space1),
            HorizontalOptions = LayoutOptions.Start,
            BackgroundColor = Themes.Current.SurfaceMuted,
        }, Label.TextProperty, nameof(TimingTowerViewModel.SessionLabel));

        // Keep the bound badge text accessible: it may identify a failure rather than a loaded session.
        return badge;
    }

    private static View BuildColumnHeader()
    {
        var grid = ColumnGrid(new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space1));

        for (var i = 0; i < ColumnCaptions.Length; i++)
        {
            grid.Add(new Label
            {
                Text = ColumnCaptions[i],
                FontSize = Tokens.FontCaption,
                TextColor = Themes.Current.TextSecondary,
                FontFamily = Tokens.MonoFont,
                HorizontalTextAlignment = i == 0 ? TextAlignment.End : TextAlignment.Start,
            }, i);
        }

        return grid;
    }

    /// <summary>A grid whose columns match the header's, plus a trailing star so the row rule reaches the edge.</summary>
    private static Grid ColumnGrid(Thickness padding)
    {
        var grid = new Grid
        {
            ColumnSpacing = DeviceInfo.Current.Platform == DevicePlatform.Android ? 5 : Tokens.Space2,
            Padding = padding,
            BackgroundColor = Themes.Current.Background,
        };

        foreach (var width in ColumnWidths)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(width));
        }

        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        return grid;
    }

    private static View BuildRow()
    {
        var grid = ColumnGrid(new Thickness(Tokens.Space3, 0));
        grid.HeightRequest = 40;

        grid.SetBinding(SemanticProperties.DescriptionProperty, nameof(TimingRow.AccessibleText));

        // Team colour as a 3pt rule on the leading edge: identity, not information.
        var teamRule = new BoxView
        {
            WidthRequest = 3,
            HeightRequest = 22,
            CornerRadius = 1.5f,
            VerticalOptions = LayoutOptions.Center,
        };
        teamRule.SetBinding(BoxView.ColorProperty, nameof(TimingRow.TeamColor));

        var number = Cell(Themes.Current.TextSecondary, TextAlignment.End);
        number.SetBinding(Label.TextProperty, nameof(TimingRow.DriverNumber));

        // Leave the two-digit car number enough space beside the team rule.
        var numberCell = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(3d), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = Tokens.Space1,
        };
        numberCell.Add(teamRule, 0);
        numberCell.Add(number, 1);

        var code = Cell(Themes.Current.TextPrimary, TextAlignment.Start, bold: true);
        code.SetBinding(Label.TextProperty, nameof(TimingRow.Code));

        var speed = Cell(Themes.Current.TextPrimary, TextAlignment.End);
        speed.SetBinding(Label.TextProperty, nameof(TimingRow.Speed));

        var gear = Cell(Themes.Current.TextSecondary, TextAlignment.End);
        gear.SetBinding(Label.TextProperty, nameof(TimingRow.Gear));

        var drs = Cell(Themes.Current.SectorPersonal, TextAlignment.Start, size: Tokens.FontCaption);
        drs.SetBinding(Label.TextProperty, nameof(TimingRow.Drs));

        // Text, like DRS and BRK, so throttle is never carried by a bar's fill alone.
        var throttle = Cell(Themes.Current.SectorPersonal, TextAlignment.End, size: Tokens.FontCaption);
        throttle.SetBinding(Label.TextProperty, nameof(TimingRow.Throttle));

        // Text, like DRS, so braking is never carried by the red bar alone.
        var brake = Cell(Themes.Current.LiveText, TextAlignment.Start, size: Tokens.FontCaption);
        brake.SetBinding(Label.TextProperty, nameof(TimingRow.Brake));

        grid.Add(numberCell, 0);
        grid.Add(code, 1);
        grid.Add(speed, 2);
        grid.Add(gear, 3);
        grid.Add(drs, 4);
        grid.Add(throttle, 5);
        grid.Add(brake, 6);

        var rule = new BoxView
        {
            HeightRequest = 1,
            Color = Themes.Current.Border,
            VerticalOptions = LayoutOptions.End,
        };
        Grid.SetColumnSpan(rule, ColumnWidths.Length + 1);
        grid.Add(rule, 0);

        return grid;
    }

    private static Label Cell(
        Color color,
        TextAlignment alignment,
        bool bold = false,
        double size = Tokens.FontBody) =>
        new()
        {
            FontSize = size,
            FontFamily = bold ? Tokens.MonoFont : Tokens.MonoFont,
            TextColor = color,
            HorizontalTextAlignment = alignment,
            VerticalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.NoWrap,
        };

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
