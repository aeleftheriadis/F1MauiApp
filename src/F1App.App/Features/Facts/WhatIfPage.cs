using System.Collections.Immutable;
using F1App.Domain;
using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>
/// On-demand simulated championship calculator, pushed from the Standings screen.
/// </summary>
/// <remarks>
/// The page shows a row per official standings driver for one remaining cached Grand Prix round at a time. Blank
/// entries stay unassigned and score nothing; nothing is inferred or written back. All state is local to the
/// transient view model, so leaving and re-entering starts from official totals.
/// </remarks>
public sealed class WhatIfPage : ContentPage
{
    private readonly WhatIfViewModel _viewModel;
    private readonly Picker _roundPicker;
    private readonly Button _reset;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private bool _loaded;
    private bool _suppressEntries;
    private bool _suppressRound;

    public WhatIfPage(WhatIfViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Simulated what-if";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _roundPicker = new Picker
        {
            Title = "Remaining round",
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
            ItemsSource = _viewModel.RoundLabels,
            AutomationId = "whatif.round",
        };
        SemanticProperties.SetDescription(
            _roundPicker,
            "Simulated: choose which remaining Grand Prix round's finishing positions to enter");
        _roundPicker.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressRound)
            {
                return;
            }

            _viewModel.SelectRound(_roundPicker.SelectedIndex);
            UpdateEntries();
        };

        _reset = new Button
        {
            AutomationId = "whatif.reset",
            Text = "Reset simulation",
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            CornerRadius = 6,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            FontSize = 13,
            HorizontalOptions = LayoutOptions.Fill,
        };
        SemanticProperties.SetDescription(
            _reset,
            "Clears every simulated finishing position and restores the official points");
        _reset.Clicked += (_, _) =>
        {
            _viewModel.Reset();
            UpdateEntries();
        };

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(WhatIfViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Tells the page which season and official standings to simulate; called from Standings.</summary>
    /// <param name="season">Season whose official standings are shown on Standings.</param>
    /// <param name="officialDrivers">Official drivers' standings rows, copied as immutable input.</param>
    public void Select(int season, ImmutableArray<StandingRow> officialDrivers)
    {
        _viewModel.Select(season, officialDrivers);
        _loaded = false;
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
            _viewModel.Status = $"Simulated unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "what-if page");
        }

        _suppressRound = true;
        _roundPicker.SelectedIndex = _viewModel.SelectedRoundIndex;
        _suppressRound = false;
        Content = BuildContent();
    }

    private void UpdateEntries()
    {
        _suppressEntries = true;
        foreach (var (driverId, entry) in _entries)
        {
            entry.Text = _viewModel.PositionText(driverId);
        }

        _suppressEntries = false;
    }

    private View BuildContent()
    {
        Surfaces.Detach(_roundPicker, _reset);
        _roundPicker.TextColor = Themes.Current.TextPrimary;
        _roundPicker.TitleColor = Themes.Current.TextSecondary;
        _reset.TextColor = Themes.Current.TextPrimary;
        _reset.BackgroundColor = Themes.Current.SurfaceRaised;
        _entries.Clear();

        var headline = Surfaces.Text(string.Empty, Tokens.FontTitle, Themes.Current.TextPrimary, bold: true);
        headline.SetBinding(Label.TextProperty, nameof(WhatIfViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var notice = Surfaces.Text(WhatIfChampionship.Notice, Tokens.FontSubtitle, Themes.Current.LiveText, bold: true);
        notice.LineBreakMode = LineBreakMode.WordWrap;

        var seasons = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary, bold: true);
        seasons.SetBinding(Label.TextProperty, nameof(WhatIfViewModel.SeasonLabel));

        var sections = new VerticalStackLayout
        {
            Spacing = Tokens.Space3,
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space4),
            Children =
            {
                headline,
                notice,
                Surfaces.PageIntro(WhatIfChampionship.RuleDescription),
                seasons,
            },
        };

        if (_viewModel.IsSimulationAvailable)
        {
            var roundCaption = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
            roundCaption.LineBreakMode = LineBreakMode.WordWrap;
            roundCaption.SetBinding(Label.TextProperty, nameof(WhatIfViewModel.RoundCaption));

            sections.Children.Add(Surfaces.Field(_roundPicker, Tokens.MinTouchTarget));
            sections.Children.Add(roundCaption);
            sections.Children.Add(_reset);
            sections.Children.Add(BuildRows());
        }
        else
        {
            var unavailable = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextSecondary);
            unavailable.LineBreakMode = LineBreakMode.WordWrap;
            unavailable.SetBinding(Label.TextProperty, nameof(WhatIfViewModel.Status));
            SemanticProperties.SetDescription(unavailable, "Simulated what-if status");
            sections.Children.Add(Surfaces.Card(unavailable, new Thickness(0, Tokens.Space1, 0, 0)));
        }

        sections.Children.Add(Surfaces.JolpicaCredit());

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
            },
            BackgroundColor = Themes.Current.Background,
        };

        layout.Add(new ScrollView { BackgroundColor = Themes.Current.Background, Content = sections }, 0, 0);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(WhatIfViewModel.Status), nameof(WhatIfViewModel.IsBusy), wrap: true),
            0,
            1);

        return layout;
    }

    private View BuildRows()
    {
        var list = new VerticalStackLayout { Spacing = 0 };

        foreach (var row in _viewModel.Rows)
        {
            var line = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(36)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                },
                ColumnSpacing = Tokens.Space2,
                Padding = new Thickness(0, 6),
            };

            var position = Surfaces.Mono(string.Empty, Tokens.FontBody, Themes.Current.TextSecondary, bold: true);
            position.BindingContext = row;
            position.SetBinding(Label.TextProperty, nameof(WhatIfDriverRow.ProjectedPosition));

            var body = new VerticalStackLayout
            {
                Spacing = 1,
                BindingContext = row,
                Children =
                {
                    Surfaces.Text(row.DriverName, Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
                },
            };

            var summary = Surfaces.Text(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
            summary.LineBreakMode = LineBreakMode.WordWrap;
            summary.SetBinding(Label.TextProperty, nameof(WhatIfDriverRow.Summary));
            body.Children.Add(summary);
            body.SetBinding(SemanticProperties.DescriptionProperty, nameof(WhatIfDriverRow.AccessibleText));

            var entry = new Entry
            {
                AutomationId = row.EntryAutomationId,
                Text = _viewModel.PositionText(row.DriverId),
                Placeholder = "—",
                PlaceholderColor = Themes.Current.TextSecondary,
                TextColor = Themes.Current.TextPrimary,
                BackgroundColor = Colors.Transparent,
                Keyboard = Keyboard.Numeric,
                HorizontalTextAlignment = TextAlignment.Center,
                FontSize = Tokens.FontBody,
                WidthRequest = 56,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(Tokens.Space2, 0),
            };
            entry.TextChanged += (_, args) =>
            {
                if (_suppressEntries)
                {
                    return;
                }

                _viewModel.SetPosition(row.DriverId, args.NewTextValue);
            };
            SemanticProperties.SetDescription(
                entry,
                $"Simulated finishing position for {row.DriverName} in this remaining round; leave blank to leave unassigned");

            var field = Surfaces.Field(entry, Tokens.MinTouchTarget);
            field.HorizontalOptions = LayoutOptions.End;
            _entries[row.DriverId] = entry;

            line.Add(position, 0);
            line.Add(body, 1);
            line.Add(field, 2);
            list.Add(Surfaces.Row(line, Thickness.Zero));
        }

        return Surfaces.Card(list, new Thickness(0, Tokens.Space1, 0, 0));
    }
}
