using System.Globalization;
using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Replay;
using F1App.Theme;
using F1App.Visuals;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace F1App.Features.TrackMap;

/// <summary>Circuit atlas: every circuit of the season, drawn from its own recorded GPS lap.</summary>
/// <remarks>
/// <para>
/// Atlas maps show a GPS lap without car markers; the atlas lap length is measured from its coordinates.
/// A matching replay uses its own GPS outline and real recorded car positions.
/// </para>
/// <para>
/// <see cref="SKCanvasView"/> is CPU-rendered; the path is rebuilt only when a new outline arrives, so a
/// frame costs one path draw plus a caption.
/// </para>
/// </remarks>
public sealed class TrackMapPage : ContentPage, IDisposable
{
    private const string AtlasCaption = "Circuit atlas · no replay cars";

    private readonly CircuitMapViewModel _viewModel;
    private readonly TelemetrySnapshotStore _store;
    private readonly IDispatcherTimer _markerTimer;
    private readonly TelemetryFrame[] _frameBuffer = new TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber];
    private readonly TrackRenderer _renderer = new();
    private readonly TrackMarker[] _markers = new TrackMarker[TelemetrySnapshotStore.MaxDriverNumber + 1];
    private readonly SKCanvasView _canvas;
    private readonly Label _mapCaption;
    private readonly Picker _picker;
    private bool _loaded;
    private long _offeredReplayGeneration = -1;
    private ReplaySession? _paintedReplay;
    private readonly WidthSwitch _width;
    private bool _disposed;

    public TrackMapPage(CircuitMapViewModel viewModel, TelemetrySnapshotStore store)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(store);

        _viewModel = viewModel;
        _store = store;
        BindingContext = viewModel;
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        Title = "Track";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _mapCaption = Surfaces.PageIntro(AtlasCaption);
        _canvas = new SKCanvasView { BackgroundColor = Themes.Current.Background };
        SemanticProperties.SetDescription(_canvas, AtlasCaption);
        _canvas.PaintSurface += OnPaintSurface;

        _picker = new Picker
        {
            Title = "Circuit",
            ItemsSource = viewModel.Circuits,
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Themes.Current.SurfaceMuted,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };
        _picker.SelectedIndexChanged += async (_, _) =>
        {
            if (_picker.SelectedIndex >= 0)
            {
                await _viewModel.SelectAsync(_picker.SelectedIndex, CancellationToken.None);
            }
        };

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        A11y.WatchStatus(_viewModel, nameof(CircuitMapViewModel.Status), () => _viewModel.Status);
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);

        // Markers only exist while the map on screen is the session being replayed.
        _markerTimer = Dispatcher.CreateTimer();
        _markerTimer.Interval = TimeSpan.FromMilliseconds(33);
        _markerTimer.Tick += (_, _) =>
        {
            if (_paintedReplay is not null || _viewModel.ReplayForSelection is not null)
            {
                _canvas.InvalidateSurface();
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
        _markerTimer.Start();

        if (_loaded)
        {
            SelectReplayCircuitIfNew();
            _canvas.InvalidateSurface();
            return;
        }

        _loaded = true;
        _ = LoadAsync();
    }

    protected override void OnDisappearing()
    {
        _markerTimer.Stop();
        base.OnDisappearing();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _canvas.PaintSurface -= OnPaintSurface;
        _markerTimer.Stop();
        _renderer.Dispose();
        _disposed = true;
    }

    private async Task LoadAsync()
    {
        try
        {
            var index = await _viewModel.LoadSeasonAsync(CancellationToken.None);

            if (index >= 0)
            {
                SelectReplayCircuitIfNew();
                if (_picker.SelectedIndex < 0)
                {
                    _picker.SelectedIndex = index;
                }
            }
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"could not load circuits: {exception.GetType().Name}";
            F1App.Services.Diagnostics.Write("PAGE", exception, "track page");
        }
    }

    private void SelectReplayCircuitIfNew()
    {
        var generation = _viewModel.ReplayGeneration;
        if (_offeredReplayGeneration == generation)
        {
            return;
        }

        var index = _viewModel.ReplayCircuitIndex();
        if (index >= 0)
        {
            _offeredReplayGeneration = generation;
            _picker.SelectedIndex = index;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(CircuitMapViewModel.Outline))
        {
            _canvas.InvalidateSurface();
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_picker, _canvas, _mapCaption);
        _mapCaption.TextColor = Themes.Current.TextSecondary;

        var flag = ProviderImage(nameof(CircuitMapViewModel.CountryFlagUrl), 22, 15);
        Grid.SetColumn(flag, 1);
        var trackIcon = ProviderImage(nameof(CircuitMapViewModel.TrackIconUrl), 44, 33);
        Grid.SetColumn(trackIcon, 2);

        var titleRow = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
            },
            ColumnSpacing = Tokens.Space2,
            Children =
            {
                // A Grid, not a stack: the headline is a sentence ("… 2 not in the Jolpica calendar") and a horizontal
                // stack gives a label its full desired width, so on a phone it was cut off at the screen edge mid-word
                // rather than wrapping. The star column lets it wrap; the flag and the track icon keep their size.
                Bind(new Label
                {
                    FontSize = Tokens.FontTitle,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Themes.Current.TextPrimary,
                    VerticalTextAlignment = TextAlignment.Center,
                }, Label.TextProperty, nameof(CircuitMapViewModel.Headline)),
                flag,
                trackIcon,
            },
        };

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                titleRow,
                _mapCaption,
                _picker,
                Bind(new Label
                {
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                }, Label.TextProperty, nameof(CircuitMapViewModel.Facts)),
                Bind(new Label
                {
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                }, Label.TextProperty, nameof(CircuitMapViewModel.Winners)),
                Bind(new Label
                {
                    FontSize = 9,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                }, Label.TextProperty, nameof(CircuitMapViewModel.ImageCredit)),
                CircuitPhoto(),
                Surfaces.StatusBar(_viewModel, nameof(CircuitMapViewModel.Status), nameof(CircuitMapViewModel.IsBusy)),
            },
        };

        // Wide: the map takes the room and the facts sit beside it. Phone: facts above the map, as before.
        if (Responsive.IsWide)
        {
            return Responsive.Panes(_canvas, header, primaryShare: 0.68, wide: _width.IsWide);
        }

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
        layout.Add(_canvas, 0, 1);
        return layout;
    }

    /// <summary>A provider-published image, hidden when the field is empty rather than drawn as a blank box.</summary>
    private static View ProviderImage(string path, double width, double height)
    {
        var image = new Image
        {
            Aspect = Aspect.AspectFit,
            WidthRequest = width,
            HeightRequest = height,
            VerticalOptions = LayoutOptions.Center,
        };
        image.SetBinding(Image.SourceProperty, path);
        image.SetBinding(
            IsVisibleProperty,
            new Binding(path, converter: new NotNullOrEmptyConverter()));

        return image;
    }

    /// <summary>
    /// The circuit's Commons photo with its attribution. Hidden entirely when there is none, because a
    /// grey box reads as a broken image rather than as "no photo published".
    /// </summary>
    private View CircuitPhoto()
    {
        var image = new Image
        {
            Aspect = Aspect.AspectFill,
            HeightRequest = 132,
            BackgroundColor = Themes.Current.SurfaceMuted,
        };
        image.SetBinding(Image.SourceProperty, nameof(CircuitMapViewModel.PhotoSource));

        var caption = Surfaces.Mono(string.Empty, 9, Themes.Current.TextSecondary);
        caption.SetBinding(Label.TextProperty, nameof(CircuitMapViewModel.PhotoCaption));

        // One binding hides the whole block: an Image bound to null still takes its height and draws an
        // empty rectangle, which reads as a broken picture.
        var block = new VerticalStackLayout { Spacing = 2, Children = { image, caption } };
        block.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(CircuitMapViewModel.PhotoSource), converter: new NotNullOrEmptyConverter()));

        return block;
    }

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var replay = _viewModel.ReplayForSelection;
        var markers = replay is null ? ReadOnlySpan<TrackMarker>.Empty : CollectMarkers(replay);
        if (!ReferenceEquals(replay, _viewModel.ReplayForSelection))
        {
            replay = null;
            markers = ReadOnlySpan<TrackMarker>.Empty;
        }

        if (!ReferenceEquals(replay, _paintedReplay))
        {
            var caption = replay is null ? AtlasCaption : $"Recorded replay: {replay.Label}";
            _mapCaption.Text = caption;
            SemanticProperties.SetDescription(_canvas, caption);
            _paintedReplay = replay;
        }

        _renderer.Draw(
            e.Surface.Canvas,
            e.Info.Width,
            e.Info.Height,
            replay?.Outline ?? _viewModel.Outline,
            markers,
            replay is not null,
            ChartPalettes.From(Themes.Current),
            _viewModel.IsBusy ? "loading circuit…" : "no circuit selected");
    }

    /// <summary>
    /// The cars on the map, resolved here because this is where a driver number becomes a code and a team colour.
    /// </summary>
    /// <remarks>
    /// Writes into a reused buffer and hands back a span: the map is invalidated from a timer, so allocating a
    /// twenty-entry array here was one allocation per frame for the life of the session. The renderer takes a span
    /// precisely so this need not be an array at all.
    /// </remarks>
    private ReadOnlySpan<TrackMarker> CollectMarkers(ReplaySession replay)
    {
        var count = _store.ReadInto(_frameBuffer);

        for (var index = 0; index < count; index++)
        {
            ref readonly var frame = ref _frameBuffer[index];
            var identity = replay.DriverFor(frame.DriverNumber);

            _markers[index] = new TrackMarker(
                X: frame.X,
                Y: frame.Y,
                Code: identity?.Code ?? frame.DriverNumber.ToString("00", CultureInfo.InvariantCulture),
                Colour: identity is null ? Themes.Current.TextPrimary.ToSKColor() : ParseColour(identity.TeamColorHex),
                Braking: frame.Braking,
                DrsActive: frame.Drs == DrsState.Active);
        }

        return _markers.AsSpan(0, count);
    }

    private static SKColor ParseColour(string hex)
    {
        try
        {
            return SkiaSharp.SKColor.Parse(hex);
        }
        catch (ArgumentException)
        {
            return Themes.Current.TextPrimary.ToSKColor();
        }
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
