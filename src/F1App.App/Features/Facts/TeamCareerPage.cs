using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>A team's record across every name it raced under.</summary>
public sealed class TeamCareerPage : ContentPage
{
    private readonly TeamCareerViewModel _viewModel;
    private bool _loaded;

    public TeamCareerPage(TeamCareerViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Team";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        Content = BuildContent();
        A11y.WatchStatus(_viewModel, nameof(TeamCareerViewModel.Status), () => _viewModel.Status);
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Tells the page which team to show; called by whoever navigates here.</summary>
    public void Select(string constructorId, string displayName)
    {
        _viewModel.Select(constructorId, displayName);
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
            _viewModel.Status = $"team record unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "team career");
        }

        Content = BuildContent();
    }

    private View BuildContent()
    {
        var headline = Bind(
            Surfaces.Text("team", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(TeamCareerViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = 2,
            Children =
            {
                headline,
                Bind(
                    Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
                    Label.TextProperty,
                    nameof(TeamCareerViewModel.Subhead)),
            },
        };

        var facts = new VerticalStackLayout { Spacing = 0 };
        BindableLayout.SetItemsSource(facts, _viewModel.Facts);
        BindableLayout.SetItemTemplate(facts, new DataTemplate(BuildFactRow));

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
                Content = new VerticalStackLayout
                {
                    Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space3),
                    Children =
                    {
                        Surfaces.Card(
                            new VerticalStackLayout
                            {
                                Spacing = Tokens.Space1,
                                Children =
                                {
                                    Surfaces.Mono("RECORD", Tokens.FontCaption, Themes.Current.TextSecondary),
                                    facts,
                                },
                            },
                            Thickness.Zero),
                    },
                },
            },
            0,
            1);
        layout.Add(
            Surfaces.StatusBar(_viewModel, nameof(TeamCareerViewModel.Status), nameof(TeamCareerViewModel.IsBusy)),
            0,
            2);

        return layout;
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, new Binding(path, BindingMode.OneWay));
        return target;
    }

    private static View BuildFactRow()
    {
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(132)),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = Tokens.Space2,
            Padding = new Thickness(0, 6),
        };

        var label = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        label.SetBinding(Label.TextProperty, nameof(CareerFactRow.Label));

        var value = Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary, bold: true);
        value.SetBinding(Label.TextProperty, nameof(CareerFactRow.Value));

        grid.Add(label, 0);
        grid.Add(value, 1);

        return Surfaces.Row(grid, Thickness.Zero);
    }
}
