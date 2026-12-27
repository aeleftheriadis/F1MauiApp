using F1App.Theme;

namespace F1App.Features.Strategy;

/// <summary>Tyre strategy board: one strip per driver, coloured by compound.</summary>
public sealed class StrategyPage : ContentPage
{
    private readonly StrategyViewModel _viewModel;
    private readonly Picker _picker;
    private bool _suppressPicker;

    public StrategyPage(StrategyViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Strategy";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _picker = new Picker
        {
            Title = "Session",
            ItemsSource = viewModel.SessionNames,
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };
        _picker.SelectedIndexChanged += async (_, _) =>
        {
            if (!_suppressPicker && _picker.SelectedIndex >= 0)
            {
                await _viewModel.SelectAsync(_picker.SelectedIndex, CancellationToken.None);
            }
        };

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(StrategyViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_picker);

        var headline = Bind(new Label
        {
            FontSize = Tokens.FontTitle,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
        }, Label.TextProperty, nameof(StrategyViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var pickerField = Surfaces.Field(_picker, Tokens.MinTouchTarget);
        if (!Responsive.IsPhone)
        {
            pickerField.WidthRequest = 520;
            pickerField.HorizontalOptions = LayoutOptions.Start;
        }

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                headline,
                Surfaces.PageIntro(
                    "Tyre stints by driver from OpenF1. Choose a session to compare."),
                pickerField,
                CompoundLegend(),
                LapAxis(),
                Surfaces.StatusBar(_viewModel, nameof(StrategyViewModel.Status), nameof(StrategyViewModel.IsBusy)),
            },
        };

        var list = new CollectionView
        {
            ItemsSource = _viewModel.Rows,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.None,
            BackgroundColor = Themes.Current.Background,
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

        layout.Add(header, 0, 0);
        layout.Add(list, 0, 1);

        return layout;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = LoadAsync();
    }
    /// <summary>
    /// Tells the board how wide its strip column is, so one lap is sized to the screen rather than to a constant.
    /// </summary>
    /// <remarks>
    /// A resize that happens after the rows are built keeps the previous scale until the next load: the widths are
    /// baked into the blocks when they are made. That is deliberate — rebuilding a board of strips on every resize
    /// event would be far heavier than the few dp it corrects.
    /// </remarks>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0)
        {
            _viewModel.SetStripWidth(width - (Tokens.Space3 * 2) - 44 - Tokens.Space2);
        }
    }


    private async Task LoadAsync()
    {
        try
        {
            var index = await _viewModel.EnsureScheduleAsync(CancellationToken.None);
            _suppressPicker = true;
            _picker.SelectedIndex = -1;
            if (index >= 0)
            {
                _picker.SelectedIndex = index;
            }

            _suppressPicker = false;

            if (index >= 0)
            {
                await _viewModel.SelectAsync(index, CancellationToken.None);
            }
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"could not load strategy: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "strategy page");
        }
    }

    private static View CompoundLegend()
    {
        var flex = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var (name, colour) in new (string, Color)[]
        {
            ("SOFT", StrategyViewModel.CompoundColour("SOFT")),
            ("MEDIUM", StrategyViewModel.CompoundColour("MEDIUM")),
            ("HARD", StrategyViewModel.CompoundColour("HARD")),
            ("INTERMEDIATE", StrategyViewModel.CompoundColour("INTERMEDIATE")),
            ("WET", StrategyViewModel.CompoundColour("WET")),
        })
        {
            var swatch = new BoxView { WidthRequest = 10, HeightRequest = 10, Color = colour, CornerRadius = 2, VerticalOptions = LayoutOptions.Center };
            var label = Surfaces.Mono(name, Tokens.FontCaption, Themes.Current.TextSecondary);
            flex.Children.Add(new HorizontalStackLayout
            {
                Spacing = 4,
                Margin = new Thickness(0, 0, Tokens.Space3, 0),
                Children = { swatch, label },
            });
        }

        return flex;
    }

    private View LapAxis()
    {
        var first = Surfaces.Mono("Lap 1", Tokens.FontCaption, Themes.Current.TextSecondary);
        var mid = Bind(Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary), Label.TextProperty, nameof(StrategyViewModel.LapAxisMid));
        mid.HorizontalTextAlignment = TextAlignment.Center;
        var end = Bind(Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary), Label.TextProperty, nameof(StrategyViewModel.LapAxisEnd));
        end.HorizontalTextAlignment = TextAlignment.End;
        var scale = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
            },
            Children = { first, mid, end },
        };
        scale.SetColumn(mid, 1);
        scale.SetColumn(end, 2);
        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(44), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space3, 0),
        };
        row.Add(scale, 1);
        return row;
    }

    private static View BuildRow()
    {
        var code = new Label
        {
            FontSize = Tokens.FontCaption,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
            WidthRequest = 44,
            VerticalTextAlignment = TextAlignment.Center,
        };
        code.SetBinding(Label.TextProperty, nameof(StrategyRow.Code));

        // One box per stint, width proportional to laps, colour from the compound.
        var strip = new HorizontalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
        strip.SetBinding(BindableLayout.ItemsSourceProperty, nameof(StrategyRow.Blocks));
        BindableLayout.SetItemTemplate(strip, new DataTemplate(() =>
        {
            var box = new BoxView { HeightRequest = 16, CornerRadius = 2 };

            box.SetBinding(VisualElement.WidthRequestProperty, nameof(StintBlock.Width));
            box.SetBinding(BoxView.ColorProperty, nameof(StintBlock.Colour));
            // The strip carries information, so each block states its own compound and lap range.
            box.SetBinding(SemanticProperties.DescriptionProperty, nameof(StintBlock.Description));

            return box;
        }));

        var summary = new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,

            // Two lines rather than an ellipsis: on a four-stint row the truncated tail was the last stint's lap range, so
            // the sighted reader lost a fact the screen reader still got in full. A board may be tall; it may not lie.
            LineBreakMode = LineBreakMode.WordWrap,
            MaxLines = 2,
        };
        summary.SetBinding(Label.TextProperty, nameof(StrategyRow.Summary));

        var row = new Grid
        {
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(Tokens.Space3, Tokens.Space2),
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
            },
            ColumnDefinitions =
            {
                new ColumnDefinition(44),
                new ColumnDefinition(GridLength.Star),
            },
        };

        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(StrategyRow.AccessibleText));
        row.Add(code, 0);
        row.SetRowSpan(code, 2);
        row.Add(strip, 1);
        row.Add(summary, 1);
        row.SetRow(summary, 1);

        return row;
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
