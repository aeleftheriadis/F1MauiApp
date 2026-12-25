using F1App.Services;
using F1App.Telemetry.Facts;
using F1App.Theme;
using Mapsui;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling;
using Mapsui.Tiling.Layers;
using Mapsui.UI.Maui;
using BruTile.Cache;

namespace F1App.Features.Facts;

/// <summary>An interactive OpenStreetMap view of the venue's exact published coordinate.</summary>
public sealed class CircuitLocationMapPage : ContentPage
{
    private const string UserAgent =
        "f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)";

    private readonly CircuitLocationMapViewModel _viewModel;
    private readonly MapControl _mapControl;
    private TileLayer? _tiles;
    private double _latitude;
    private double _longitude;
    private double _initialResolution;

    public CircuitLocationMapPage(CircuitLocationMapViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Venue map";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        // Software avoids SKGLView, which Mapsui warns breaks with the app's pinned SkiaSharp 4.159.0.
        _mapControl = new MapControl(RenderBackend.Software)
        {
            BackgroundColor = Themes.Current.Background,
        };
        Content = BuildContent();

        A11y.WatchStatus(_viewModel, nameof(CircuitLocationMapViewModel.Status), () => _viewModel.Status);
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Themes.RebuildOnChange(this, BuildContent);
    }

    /// <summary>Sets the venue snapshot before the page is pushed.</summary>
    public void Select(string name, string subhead, VenueCoordinates? coordinates)
    {
        _viewModel.Select(name, subhead, coordinates);
        ConfigureMap();
        Content = BuildContent();
    }

    private void ConfigureMap()
    {
        var map = _mapControl.Map;
        if (map is null)
        {
            return;
        }

        map.Layers.Clear();
        _tiles = null;

        if (_viewModel.Coordinates is not { } coordinates)
        {
            return;
        }

        _latitude = coordinates.Latitude;
        _longitude = coordinates.Longitude;

        var cacheDirectory = Path.Combine(FileSystem.CacheDirectory, "osm-tiles");
        try
        {
            Directory.CreateDirectory(cacheDirectory);
            OpenStreetMap.DefaultCache = new FileCache(cacheDirectory, "png", TimeSpan.FromDays(7));
        }
        catch (IOException)
        {
            // A cache directory failure must not stop the map; tiles simply stay in memory.
        }
        catch (UnauthorizedAccessException)
        {
        }

        _tiles = OpenStreetMap.CreateTileLayer(UserAgent);
        _tiles.DataChanged += (_, args) =>
        {
            if (args.Error is { } error)
            {
                MainThread.BeginInvokeOnMainThread(() => _viewModel.TileLayerFailed(error.Message));
            }
            else if (_tiles is { Busy: false })
            {
                MainThread.BeginInvokeOnMainThread(_viewModel.TileLayerSettled);
            }
        };
        map.Layers.Add(_tiles);

        var (x, y) = SphericalMercator.FromLonLat(_longitude, _latitude);
        var point = new MPoint(x, y);
        var location = new MemoryLayer("circuit location")
        {
            Features = new Mapsui.IFeature[] { Marker(point, _viewModel.VenueName) },
        };
        map.Layers.Add(location);

        var resolutions = map.Navigator.Resolutions;
        var zoomIndex = Math.Min(14, Math.Max(0, resolutions.Count - 1));
        _initialResolution = resolutions[zoomIndex];
        map.Navigator.CenterOnAndZoomTo(point, _initialResolution);
    }

    private static PointFeature Marker(MPoint point, string label)
    {
        var feature = new PointFeature(point);
        feature["name"] = label;
        feature.Styles.Add(new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = 0.85,
            Fill = new Mapsui.Styles.Brush { Color = Mapsui.Styles.Color.FromArgb(255, 225, 6, 0) },
            Outline = new Pen { Color = Mapsui.Styles.Color.White, Width = 2 },
        });
        feature.Styles.Add(new LabelStyle
        {
            LabelColumn = "name",
            ForeColor = Mapsui.Styles.Color.White,
            BackColor = new Mapsui.Styles.Brush { Color = Mapsui.Styles.Color.FromArgb(220, 21, 21, 30) },
        });
        return feature;
    }

    private View BuildContent()
    {
        Surfaces.Detach(_mapControl);
        _mapControl.BackgroundColor = Themes.Current.Background;

        var headline = Surfaces.Text("venue", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true);
        headline.SetBinding(Label.TextProperty, nameof(CircuitLocationMapViewModel.VenueName));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var subhead = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        subhead.SetBinding(Label.TextProperty, nameof(CircuitLocationMapViewModel.Subhead));

        var intro = Surfaces.PageIntro(
            "Published venue coordinates on OpenStreetMap tiles. This is the venue's location, not the circuit layout.");

        var mapCard = Surfaces.Card(_mapControl, new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space2));
        mapCard.SetBinding(IsVisibleProperty, nameof(CircuitLocationMapViewModel.HasLocation));
        mapCard.MinimumHeightRequest = 260;
        SemanticProperties.SetDescription(_mapControl, _viewModel.MapAccessibleDescription);

        var zoomIn = MapButton("Zoom in", "circuit-map.zoom-in", () => _mapControl.Map?.Navigator.ZoomIn(250));
        var zoomOut = MapButton("Zoom out", "circuit-map.zoom-out", () => _mapControl.Map?.Navigator.ZoomOut(250));
        var recenter = MapButton("Centre on pin", "circuit-map.recenter", Recenter);
        var controls = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
            },
            ColumnSpacing = Tokens.TouchSpacing,
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space2),
        };
        controls.Add(zoomIn, 0, 0);
        controls.Add(zoomOut, 1, 0);
        controls.Add(recenter, 2, 0);
        controls.SetBinding(IsVisibleProperty, nameof(CircuitLocationMapViewModel.HasLocation));

        var latitude = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextPrimary);
        latitude.SetBinding(Label.TextProperty, nameof(CircuitLocationMapViewModel.LatitudeText));
        latitude.AutomationId = "circuit-map.latitude";
        var longitude = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextPrimary);
        longitude.SetBinding(Label.TextProperty, nameof(CircuitLocationMapViewModel.LongitudeText));
        longitude.AutomationId = "circuit-map.longitude";
        var coordinates = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space2),
            Spacing = Tokens.Space1,
            AutomationId = "circuit-map.coordinates",
            Children =
            {
                Surfaces.Mono("LAT", Tokens.FontCaption, Themes.Current.TextSecondary),
                latitude,
                Surfaces.Mono("LON", Tokens.FontCaption, Themes.Current.TextSecondary),
                longitude,
            },
        };
        coordinates.SetBinding(SemanticProperties.DescriptionProperty, nameof(CircuitLocationMapViewModel.MapAccessibleDescription));

        var attribution = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = Tokens.Space1,
            Padding = new Thickness(Tokens.Space3, 0, Tokens.Space3, Tokens.Space2),
        };
        var osm = new Button
        {
            Text = "© OpenStreetMap contributors",
            AutomationId = "circuit-map.osm-attribution",
            TextColor = Themes.Current.TextPrimary,
            BackgroundColor = Themes.Current.SurfaceRaised,
            MinimumHeightRequest = Tokens.MinTouchTarget,
            FontSize = Tokens.FontCaption,
            Padding = new Thickness(Tokens.Space1),
        };
        SemanticProperties.SetHint(osm, "Opens the OpenStreetMap copyright page in your browser");
        osm.Clicked += async (_, _) => await OpenCopyrightAsync();
        attribution.Add(osm, 0, 0);
        attribution.Add(Surfaces.JolpicaCredit(), 1, 0);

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
        layout.Add(new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3, Tokens.Space4, Tokens.Space2),
            Spacing = Tokens.Space2,
            Children = { headline, subhead, intro },
        }, 0, 0);
        layout.Add(new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Spacing = 0,
                Children = { mapCard, controls, coordinates, attribution },
            },
        }, 0, 1);
        layout.Add(Surfaces.StatusBar(
            _viewModel,
            nameof(CircuitLocationMapViewModel.Status),
            nameof(CircuitLocationMapViewModel.IsBusy),
            wrap: true), 0, 2);
        return layout;
    }

    private Button MapButton(string text, string automationId, Action action)
    {
        var button = new Button
        {
            Text = text,
            AutomationId = automationId,
            FontSize = Tokens.FontCaption,
            BackgroundColor = Themes.Current.SurfaceRaised,
            TextColor = Themes.Current.TextPrimary,
            MinimumHeightRequest = Tokens.MinTouchTarget,
        };
        button.Clicked += (_, _) => action();
        return button;
    }

    private void Recenter()
    {
        if (_viewModel.Coordinates is null || _mapControl.Map is not { } map)
        {
            return;
        }

        var (x, y) = SphericalMercator.FromLonLat(_longitude, _latitude);
        map.Navigator.CenterOnAndZoomTo(new MPoint(x, y), _initialResolution);
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(CircuitLocationMapViewModel.MapAccessibleDescription))
        {
            SemanticProperties.SetDescription(_mapControl, _viewModel.MapAccessibleDescription);
        }
    }

    private async Task OpenCopyrightAsync()
    {
        try
        {
            await Launcher.OpenAsync(new Uri("https://www.openstreetmap.org/copyright"));
        }
        catch (Exception exception)
        {
            Diagnostics.Write("PAGE", exception, "OpenStreetMap attribution link");
        }
    }
}
