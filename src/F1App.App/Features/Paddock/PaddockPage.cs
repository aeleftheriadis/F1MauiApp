using F1App.Domain;
using F1App.Services;
using F1App.Theme;

namespace F1App.Features.Paddock;

/// <summary>Paddock: the session roster, and a dossier with a freely licensed photo.</summary>
public sealed class PaddockPage : ContentPage
{
    private readonly PaddockViewModel _viewModel;
    private readonly Image _portrait;
    private readonly Label _noPhoto;
    private readonly ContentView _carCard;
    private readonly Picker _driver;
    private readonly WidthSwitch _width;
    private CollectionView? _roster;
    private bool _suppressDriver;

    public PaddockPage(PaddockViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        Title = "Paddock";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _portrait = new Image
        {
            // Driver headshots are square and small (93x93 from the provider); filling a 190 pt box cropped
            // them to a chin. Fitting keeps the whole face and does not upscale-crop.
            Aspect = Aspect.AspectFit,
            HeightRequest = 190,
            BackgroundColor = Themes.Current.SurfaceMuted,
            // MAUI caches the downloaded image on disk: one fetch, then offline.
            Source = null,
        };

        _noPhoto = Surfaces.Text(
            "No freely licensed photo found for this driver.",
            Tokens.FontCaption,
            Themes.Current.TextSecondary);
        _noPhoto.IsVisible = false;

        // The car sits under the portrait, and stays empty until the catalogue resolves one.
        _carCard = new ContentView { Margin = new Thickness(0, Tokens.Space2, 0, 0) };

        _driver = new Picker
        {
            AutomationId = "paddock.driver",
            Title = "Driver",
            ItemsSource = _viewModel.Drivers,
            ItemDisplayBinding = new Binding(nameof(PaddockDriver.Label)),
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };
        _driver.SetBinding(Picker.SelectedIndexProperty, nameof(PaddockViewModel.SelectedIndex), BindingMode.TwoWay);
        _driver.SelectedIndexChanged += async (_, _) =>
        {
            if (!_suppressDriver && _driver.SelectedIndex >= 0)
            {
                await SelectDriverAsync(_driver.SelectedIndex);
            }
        };

        Content = BuildContent();

        Themes.RebuildOnChange(this, BuildContent);
        A11y.WatchStatus(_viewModel, nameof(PaddockViewModel.Status), () => _viewModel.Status);
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(PaddockViewModel.CarImage))
            {
                ApplyCar();
                return;
            }

            if (args.PropertyName is nameof(PaddockViewModel.PortraitUrl)
                or nameof(PaddockViewModel.Portrait)
                or nameof(PaddockViewModel.HasNoPortrait))
            {
                ApplyPortrait();
            }
        };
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
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            await _viewModel.RefreshAsync(CancellationToken.None);
            if (_viewModel.Drivers.Count == 0)
            {
                return;
            }

            var index = Math.Clamp(_viewModel.SelectedIndex, 0, _viewModel.Drivers.Count - 1);
            SyncSelection(index);
            await Task.WhenAll(SelectDriverAsync(index), _viewModel.LoadDuelsAsync(CancellationToken.None));
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"paddock unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "paddock load");
        }
    }

    private void ApplyPortrait()
    {
        if (_viewModel.Portrait is { } resolved)
        {
            _portrait.Source = resolved;
            _portrait.IsVisible = true;
            _noPhoto.IsVisible = false;

            return;
        }

        var url = _viewModel.PortraitUrl;

        if (!string.IsNullOrEmpty(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            _portrait.Source = new UriImageSource
            {
                Uri = uri,
                CachingEnabled = true,
                CacheValidity = TimeSpan.FromDays(30),
            };
            _portrait.IsVisible = true;
            _noPhoto.IsVisible = false;

            return;
        }

        _portrait.Source = null;
        _portrait.IsVisible = false;
        _noPhoto.IsVisible = _viewModel.HasNoPortrait;
    }

    /// <summary>Puts the resolved car cutout in the dossier, or leaves the slot empty.</summary>
    private void ApplyCar()
    {
        var car = _viewModel.CarImage;

        if (car is null)
        {
            _carCard.Content = null;
            return;
        }

        if (_carCard.Content is View existing)
        {
            Surfaces.Detach(existing);
        }

        _carCard.Content = F1Components.TeamCard(
            _viewModel.TeamName,
            Themes.Current.SurfaceMuted,
            car,
            null,
            showCredit: false);
    }

    /// <summary>Wraps the portrait, and disappears entirely when there is no picture to show.</summary>
    private View PhotoFrame()
    {
        var frame = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = Tokens.RadiusCard },
            BackgroundColor = Themes.Current.SurfaceMuted,
            Margin = new Thickness(0, Tokens.Space1, 0, 0),
            Content = _portrait,
        };
        // Bound to the flag, not to the URL: a resolved cutout has no URL string and must still show.
        frame.SetBinding(IsVisibleProperty, nameof(PaddockViewModel.HasPortrait));

        return frame;
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_portrait, _noPhoto, _carCard, _driver);


        // On a phone the dossier is the first thing on screen, and a 190 pt figure plus padding pushed the car
        // and the roster below the fold. The picture keeps its aspect, it just takes less height.
        _portrait.HeightRequest = _width.IsWide ? 190 : 120;

        var driverStatistics = Surfaces.StatusBar(_viewModel, nameof(PaddockViewModel.DossierDataStatus),
            nameof(PaddockViewModel.IsLoadingDossierData), wrap: true);
        driverStatistics.SetBinding(IsVisibleProperty, new Binding(nameof(PaddockViewModel.DossierDataStatus), converter: new NotNullOrEmptyConverter()));
        var seasonProfile = BuildSeasonProfile();
        var driverField = Surfaces.Field(_driver, Tokens.MinTouchTarget);
        driverField.MaximumWidthRequest = 420;
        driverField.IsVisible = !_width.IsWide;

        var definitionsButton = new Button
        {
            Text = _viewModel.ShowDefinitions ? "Hide how this is calculated" : "How this is calculated",
            AutomationId = "paddock.definitions",
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
            FontSize = Tokens.FontCaption,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            HorizontalOptions = LayoutOptions.Start,
            Padding = new Thickness(Tokens.Space3, Tokens.Space1),
        };
        definitionsButton.Clicked += (_, _) =>
        {
            _viewModel.ShowDefinitions = !_viewModel.ShowDefinitions;
            definitionsButton.Text = _viewModel.ShowDefinitions ? "Hide how this is calculated" : "How this is calculated";
        };

        var dossier = Surfaces.Card(
            new VerticalStackLayout
            {
                Spacing = Tokens.Space1,
                Children =
                {
                    driverField,
                    new HorizontalStackLayout
                    {
                        Spacing = Tokens.Space2,
                        Children =
                        {
                            Bind(new BoxView
                            {
                                WidthRequest = 4,
                                HeightRequest = 22,
                                CornerRadius = 2,
                                VerticalOptions = LayoutOptions.Center,
                            }, BoxView.ColorProperty, nameof(PaddockViewModel.DossierColour)),
                            Bind(Surfaces.Text("—", Tokens.FontSubtitle, Themes.Current.TextPrimary, bold: true),
                                Label.TextProperty, nameof(PaddockViewModel.DossierName)),
                        },
                    },
                    Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
                        Label.TextProperty, nameof(PaddockViewModel.DossierDetail)),
                    Bind(Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.LiveText),
                        Label.TextProperty, nameof(PaddockViewModel.DuelLine)),
                    Bind(Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TeleCyan),
                        Label.TextProperty, nameof(PaddockViewModel.ChampionshipLine)),
                    definitionsButton,
                    seasonProfile,
                    driverStatistics,
                    PhotoFrame(),
                    _carCard,
                    _noPhoto,
                    Bind(Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
                        Label.TextProperty, nameof(PaddockViewModel.PortraitCaption)),
                },
            },
            new Thickness(Tokens.Space3, Tokens.Space2));

        dossier.VerticalOptions = LayoutOptions.Start;

        var roster = new CollectionView
        {
            ItemsSource = _viewModel.Drivers,
            ItemTemplate = new DataTemplate(BuildRow),
            SelectionMode = SelectionMode.Single,
            BackgroundColor = Themes.Current.Background,
        };
        _roster = roster;

        roster.SelectionChanged += async (_, args) =>
        {
            if (_suppressDriver)
            {
                return;
            }

            if (args.CurrentSelection.FirstOrDefault() is PaddockDriver picked)
            {
                var index = _viewModel.Drivers.IndexOf(picked);
                if (index >= 0)
                {
                    SyncSelection(index);
                    await SelectDriverAsync(index);
                }
            }
        };

        // Wide: roster beside the dossier. Phone: dossier on top, roster below - as the prototype did.
        var loading = Surfaces.LoadingPlaceholder(_viewModel, nameof(PaddockViewModel.IsColdRosterLoading), "Loading driver roster…", "paddock.loading");
        var rosterRegion = new Grid { Children = { roster, loading } };
        var panes = Responsive.Panes(rosterRegion, dossier, primaryShare: 0.58, secondaryFirstOnPhone: true, wide: _width.IsWide);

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

        var headline = Bind(Surfaces.Text("—", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty, nameof(PaddockViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        layout.Add(
            new VerticalStackLayout
            {
                Padding = new Thickness(Tokens.Space4, Tokens.Space2, Tokens.Space4, 0),
                Children =
                {
                    headline,
                    Surfaces.PageIntro(
                        "Drivers for the selected race; pick one for their dossier."),
                },
            },
            0,
            0);
        layout.Add(panes, 0, 1);
        var status = Surfaces.StatusBar(_viewModel, nameof(PaddockViewModel.Status), nameof(PaddockViewModel.ShowProgress), wrap: true);
        status.Triggers.Add(new DataTrigger(status.GetType())
        {
            Binding = new Binding(nameof(PaddockViewModel.IsColdRosterLoading)),
            Value = true,
            Setters = { new Setter { Property = IsVisibleProperty, Value = false } },
        });
        status.Margin = new Thickness(0, 0, 0, Tokens.Space2);
        layout.Add(status, 0, 2);
        return layout;
    }

    private void SyncSelection(int index)
    {
        _suppressDriver = true;
        try
        {

            if (_roster is not null && index >= 0 && index < _viewModel.Drivers.Count
                && !ReferenceEquals(_roster.SelectedItem, _viewModel.Drivers[index]))
            {
                _roster.SelectedItem = _viewModel.Drivers[index];
            }
        }
        finally
        {
            _suppressDriver = false;
        }
    }

    private async Task SelectDriverAsync(int index)
    {
        try
        {
            SyncSelection(index);
            await _viewModel.SelectAsync(index, CancellationToken.None);
            ApplyPortrait();
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"dossier unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "paddock");
        }
    }

    /// <summary>Compact season-profile panel: honest cached axes, coverage, or an explicit unavailable note.</summary>
    private View BuildSeasonProfile()
    {
        var axes = new VerticalStackLayout { Spacing = Tokens.Space2 };
        BindableLayout.SetItemsSource(axes, _viewModel.SeasonProfileAxes);
        BindableLayout.SetItemTemplate(axes, new DataTemplate(BuildSeasonProfileAxis));
        axes.SetBinding(IsVisibleProperty, nameof(PaddockViewModel.HasSeasonProfile));

        var coverage = Bind(
            Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty,
            nameof(PaddockViewModel.SeasonProfileCoverage));
        var note = Bind(
            Surfaces.Text(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty,
            nameof(PaddockViewModel.SeasonProfileNote));
        note.LineBreakMode = LineBreakMode.WordWrap;
        note.SetBinding(IsVisibleProperty, new Binding(
            nameof(PaddockViewModel.SeasonProfileNote),
            converter: new NotNullOrEmptyConverter()));

        var profile = new VerticalStackLayout
        {
            Spacing = Tokens.Space1,
            Children =
            {
                Bind(
                    Surfaces.Mono("Season profile", Tokens.FontCaption, Themes.Current.TextSecondary),
                    Label.TextProperty,
                    nameof(PaddockViewModel.SeasonProfileTitle)),
                coverage,
                axes,
                note,
            },
        };
        profile.SetBinding(
            SemanticProperties.DescriptionProperty,
            nameof(PaddockViewModel.SeasonProfileAccessibleText));
        return profile;
    }

    private View BuildSeasonProfileAxis()
    {
        var name = Bind(
            Surfaces.Text(string.Empty, Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty,
            nameof(SeasonProfileAxis.Name));
        var value = Bind(
            Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TeleCyan),
            Label.TextProperty,
            nameof(SeasonProfileAxis.Value));
        var definition = Bind(
            Surfaces.Text(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty,
            nameof(SeasonProfileAxis.Definition));
        definition.LineBreakMode = LineBreakMode.WordWrap;
        definition.SetBinding(IsVisibleProperty, new Binding(nameof(PaddockViewModel.ShowDefinitions), source: _viewModel));

        var row = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { name, value, definition },
        };
        row.SetBinding(SemanticProperties.DescriptionProperty, nameof(SeasonProfileAxis.AccessibleText));
        return row;
    }

    private static View BuildRow()
    {
        var teamBar = new BoxView
        {
            WidthRequest = 3,
            HeightRequest = 22,
            CornerRadius = 1.5f,
            VerticalOptions = LayoutOptions.Center,
        };
        teamBar.SetBinding(BoxView.ColorProperty, nameof(PaddockDriver.Colour));

        var name = Bind(Surfaces.Text("—", Tokens.FontBody, Themes.Current.TextPrimary, bold: true),
            Label.TextProperty, nameof(PaddockDriver.Name));

        var team = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TextSecondary),
            Label.TextProperty, nameof(PaddockDriver.Team));

        var label = Bind(Surfaces.Mono("—", Tokens.FontCaption, Themes.Current.TeleCyan, bold: true),
            Label.TextProperty, nameof(PaddockDriver.Label));

        var body = new Grid
        {
            ColumnSpacing = Tokens.Space2,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
            },
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
            },
        };

        body.Add(teamBar, 0);
        body.SetRowSpan(teamBar, 2);
        body.Add(name, 1);
        body.Add(team, 1);
        body.SetRow(team, 1);
        body.Add(label, 2);
        body.SetRowSpan(label, 2);

        return Surfaces.Row(body, Thickness.Zero);
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
