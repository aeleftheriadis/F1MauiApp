using System.Collections.Immutable;
using System.Globalization;
using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Races;

/// <summary>Shared chooser for the one race every race-scoped screen follows.</summary>
public sealed class RacePickerPage : ContentPage
{
    private readonly RaceSelectionService _selection;
    private readonly Picker _seasonPicker;
    private readonly Picker _racePicker;
    private readonly Label _status;
    private ImmutableArray<RaceReference> _options = [];
    private int[] _seasons = [];
    private bool _loading;
    private bool _suppress;

    public bool IsColdLoading => _loading && _options.IsEmpty;
    public bool ShowStatus => !IsColdLoading;

    private void SetLoading(bool value)
    {
        _loading = value;
        OnPropertyChanged(nameof(IsColdLoading));
        OnPropertyChanged(nameof(ShowStatus));
    }

    public RacePickerPage(RaceSelectionService selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        _selection = selection;
        Title = "Change race";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _seasonPicker = new Picker
        {
            Title = "Season",
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };
        _racePicker = new Picker
        {
            Title = "Grand Prix",
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };
        _status = Surfaces.Text("Loading races…", Tokens.FontCaption, Themes.Current.TextSecondary);
        _status.LineBreakMode = LineBreakMode.WordWrap;
        _status.SetBinding(IsVisibleProperty, new Binding(nameof(ShowStatus), source: this));

        _seasonPicker.SelectedIndexChanged += OnSeasonChanged;
        _racePicker.SelectedIndexChanged += async (_, _) => await SelectRaceAsync();
        Content = BuildContent();
        Themes.RebuildOnChange(this, BuildContent);
    }

    private RaceSelectionSnapshot? Current => _selection.Current;

    /// <summary>Loads the chooser's list when the page opens.</summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (_loading)
        {
            return;
        }

        SetLoading(true);
        try
        {
            await _selection.EnsureInitializedAsync(CancellationToken.None);
            _options = await _selection.GetOptionsAsync(CancellationToken.None);
            _seasons = _options.Select(static race => race.Season).Distinct().OrderByDescending(static season => season).ToArray();

            _suppress = true;
            _seasonPicker.ItemsSource = _seasons
                .Select(static season => season.ToString(CultureInfo.InvariantCulture))
                .ToArray();
            _seasonPicker.SelectedIndex = Array.IndexOf(_seasons, Current?.Race.Season ?? _seasons.FirstOrDefault());
            if (_seasonPicker.SelectedIndex < 0 && _seasons.Length > 0)
            {
                _seasonPicker.SelectedIndex = 0;
            }

            _suppress = false;
            PopulateRaces();

            _status.Text = _options.IsEmpty
                ? "No races are available in the archive index."
                : "Pick a season, then a Grand Prix.";
        }
        catch (Exception exception)
        {
            _status.Text = $"Could not load races: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void OnSeasonChanged(object? sender, EventArgs args)
    {
        if (_suppress)
        {
            return;
        }

        PopulateRaces();
    }

    private void PopulateRaces()
    {
        if (_seasonPicker.SelectedIndex < 0 || _seasonPicker.SelectedIndex >= _seasons.Length)
        {
            return;
        }

        var season = _seasons[_seasonPicker.SelectedIndex];
        var races = _options.Where(race => race.Season == season)
            .OrderBy(static race => race.Round)
            .ThenBy(static race => race.Date)
            .ToArray();
        _suppress = true;
        _racePicker.ItemsSource = races
            .Select(race => $"{race.Round:00} · {race.Name} · {race.Date.ToString("ddd dd MMM", Dates.Culture)}")
            .ToArray();

        var current = Current?.Race;
        var index = current is not null && current.Season == season
            ? Array.IndexOf(races, races.FirstOrDefault(race => race.Date == current.Date))
            : -1;
        _racePicker.SelectedIndex = index >= 0 ? index : -1;
        _suppress = false;
    }

    private async Task SelectRaceAsync()
    {
        if (_loading || _suppress || _seasonPicker.SelectedIndex < 0 || _racePicker.SelectedIndex < 0)
        {
            return;
        }

        var season = _seasons[_seasonPicker.SelectedIndex];
        var races = _options.Where(race => race.Season == season)
            .OrderBy(static race => race.Round)
            .ThenBy(static race => race.Date)
            .ToArray();

        if (_racePicker.SelectedIndex >= races.Length)
        {
            return;
        }

        var race = races[_racePicker.SelectedIndex];
        SetLoading(true);
        _status.Text = $"Selecting {race.Label}…";
        try
        {
            await _selection.SelectAsync(race, CancellationToken.None);
            if (Shell.Current.Navigation.NavigationStack.Count > 1)
            {
                await Shell.Current.Navigation.PopAsync();
            }
            else
            {
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception exception)
        {
            _status.Text = $"Could not select race: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
        }
        finally
        {
            SetLoading(false);
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_seasonPicker, _racePicker, _status);
        _seasonPicker.TextColor = Themes.Current.TextPrimary;
        _seasonPicker.TitleColor = Themes.Current.TextSecondary;
        _racePicker.TextColor = Themes.Current.TextPrimary;
        _racePicker.TitleColor = Themes.Current.TextSecondary;
        _status.TextColor = Themes.Current.TextSecondary;
        var intro = Surfaces.Text("Choose the race every race screen should show.", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true);
        intro.LineBreakMode = LineBreakMode.WordWrap;
        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                intro,
                BindCurrent(),
                Surfaces.Field(_seasonPicker, Tokens.MinTouchTarget),
                Surfaces.Field(_racePicker, Tokens.MinTouchTarget),
                Surfaces.LoadingPlaceholder(this, nameof(IsColdLoading), "Loading races…", "racepicker.loading"),
                _status,
            },
        };

        return new ScrollView
        {
            BackgroundColor = Themes.Current.Background,
            Content = header,
        };
    }

    private Label BindCurrent()
    {
        var label = Surfaces.Text(Current?.Title ?? "No race selected", Tokens.FontBody, Themes.Current.LiveText, bold: true);
        label.LineBreakMode = LineBreakMode.WordWrap;
        label.SetBinding(Label.TextProperty, nameof(RaceSelectionSnapshot.Title));
        label.BindingContext = Current;
        return label;
    }
}
