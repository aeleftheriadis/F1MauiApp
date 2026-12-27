using System.Globalization;
using F1App.Domain;
using F1App.Services;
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
    private readonly SessionRunner _runner;
    private readonly RaceSelectionService _selection;
    private readonly IDispatcherTimer _markerTimer;
    private readonly TelemetryFrame[] _frameBuffer = new TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber];
    private readonly TrackRenderer _renderer = new();
    private readonly TrackMarker[] _markers = new TrackMarker[TelemetrySnapshotStore.MaxDriverNumber + 1];
    private readonly SKCanvasView _canvas;
    private readonly ActivityIndicator _replayProgress;
    private readonly Label _mapCaption;
    private readonly Picker _picker;
    private bool _loaded;
    private long _loadGeneration;
    private long _offeredReplayGeneration = -1;
    private long? _expectedGeneration;
    private ReplayState? _paintedState;
    private bool _paintedReplay;
    private readonly WidthSwitch _width;
    private readonly Label _raceTitle;
    private bool _atlasMode;
    private bool _disposed;

    public TrackMapPage(CircuitMapViewModel viewModel, SessionRunner runner, RaceSelectionService selection)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);

        _viewModel = viewModel;
        _runner = runner;
        _selection = selection;
        BindingContext = viewModel;
        _width = new WidthSwitch(Responsive.IsWideAt(Width), () => Content = BuildContent());
        Title = "Track";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _replayProgress = new ActivityIndicator { WidthRequest = 16, HeightRequest = 16, IsVisible = false };
        AutomationProperties.SetIsInAccessibleTree(_replayProgress, false);
        _mapCaption = Surfaces.PageIntro(AtlasCaption);
        _raceTitle = Surfaces.Text("Selected race", Tokens.FontTitle, Themes.Current.TextPrimary, bold: true);
        _raceTitle.LineBreakMode = LineBreakMode.WordWrap;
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
            var state = _runner.State;
            if ((state.IsDrawable && IsReplayForMap(state)) || !ReferenceEquals(state, _paintedState))
            {
                _canvas.InvalidateSurface();
            }
        };
        _selection.Changed += OnSelectionChanged;
    }

    /// <summary>Limits this contextual visit to one accepted replay; never falls back to the atlas.</summary>
    public void SetReplayContext(long expectedGeneration)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expectedGeneration);
        _loadGeneration++;
        _expectedGeneration = expectedGeneration;
        _loaded = true;
        Title = "Replay map";
        _mapCaption.Text = "Loading replay map";
        SemanticProperties.SetDescription(_canvas, _mapCaption.Text);
        Content = BuildContent();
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

        if (_expectedGeneration.HasValue)
        {
            _canvas.InvalidateSurface();
            return;
        }

        if (_atlasMode)
        {
            if (_loaded)
            {
                SelectReplayCircuitIfNew();
                _canvas.InvalidateSurface();
                return;
            }

            _loaded = true;
            _ = LoadAsync();
            return;
        }

        _raceTitle.Text = _selection.Current?.Title ?? "No race selected";
        _ = LoadSelectedRaceAsync();
    }

    private void OnSelectionChanged(object? sender, EventArgs args)
    {
        if (_disposed || _atlasMode || _expectedGeneration.HasValue)
        {
            return;
        }

        _ = LoadSelectedRaceAsync();
    }

    private async Task LoadSelectedRaceAsync()
    {
        var generation = ++_loadGeneration;
        try
        {
            await _selection.EnsureInitializedAsync(CancellationToken.None);
            if (generation != _loadGeneration)
            {
                return;
            }

            if (_selection.Current is not { } snapshot)
            {
                return;
            }

            _raceTitle.Text = snapshot.Title;
            _offeredReplayGeneration = -1;
            await _viewModel.LoadSelectedRaceAsync(snapshot, CancellationToken.None);
            if (generation == _loadGeneration)
            {
                _canvas.InvalidateSurface();
            }
        }
        catch (Exception exception)
        {
            if (generation == _loadGeneration)
            {
                _viewModel.Status = $"could not load selected race: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            Diagnostics.Write("PAGE", exception, "track selected race");
        }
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

        _selection.Changed -= OnSelectionChanged;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _canvas.PaintSurface -= OnPaintSurface;
        _markerTimer.Stop();
        // A load still in flight belongs to a page that no longer exists.
        _loadGeneration++;
        _renderer.Dispose();
        _disposed = true;
    }

    private void RebuildContent()
    {
        try
        {
            Content = BuildContent();
        }
        catch (Exception exception)
        {
            _viewModel.Status = $"could not rebuild the track page: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Diagnostics.Write("PAGE", exception, "track page rebuild");
        }
    }

    private async Task LoadAsync()
    {
        var generation = ++_loadGeneration;
        try
        {
            var index = await _viewModel.LoadSeasonAsync(CancellationToken.None);
            if (generation != _loadGeneration)
            {
                return;
            }

            if (index >= 0 && _viewModel.SelectedIndex < 0)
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
            if (generation == _loadGeneration && _picker.SelectedIndex < 0)
            {
                _viewModel.Status = $"could not load circuits: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
                _viewModel.IsBusy = false;
            }

            Diagnostics.Write("PAGE", exception, "track page");
        }
    }

    private void SelectReplayCircuitIfNew()
    {
        var state = _runner.State;
        if (_offeredReplayGeneration == state.Generation)
        {
            return;
        }

        var index = _viewModel.FindCircuitIndex(state.Request?.CircuitId);
        if (index >= 0)
        {
            _offeredReplayGeneration = state.Generation;
            _picker.SelectedIndex = index;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(CircuitMapViewModel.Outline) or nameof(CircuitMapViewModel.IsBusy)
            or nameof(CircuitMapViewModel.SelectedIndex))
        {
            _canvas.InvalidateSurface();
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_picker, _canvas, _mapCaption, _raceTitle, _replayProgress);
        _mapCaption.TextColor = Themes.Current.TextSecondary;
        _raceTitle.TextColor = Themes.Current.TextPrimary;
        _replayProgress.Color = Themes.Current.TextSecondary;
        _paintedState = null;

        var header = _expectedGeneration.HasValue
            ? BuildReplayCaption(new Thickness(Tokens.Space4, Tokens.Space3))
            : _atlasMode ? BuildAtlasHeader() : BuildFollowHeader();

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

    private Grid BuildReplayCaption(Thickness padding = default)
    {
        var caption = new Grid
        {
            Padding = padding,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = Tokens.Space2,
        };
        caption.Add(_replayProgress);
        caption.Add(_mapCaption, 1, 0);
        return caption;
    }

    private View BuildFollowHeader()
    {
        var atlas = new Button
        {
            Text = "Circuit atlas",
            AutomationId = "TrackAtlasMode",
            FontSize = Tokens.FontCaption,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
        };
        atlas.Clicked += (_, _) =>
        {
            _atlasMode = true;
            _loaded = true;
            _loadGeneration++;
            _picker.SelectedIndex = -1;
            RebuildContent();
            _ = LoadAsync();
        };

        return new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                Surfaces.Mono("SELECTED RACE", Tokens.FontCaption, Themes.Current.TeleCyan, bold: true),
                _raceTitle,
                BuildReplayCaption(),
                atlas,
                Bind(new Label
                {
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                    LineBreakMode = LineBreakMode.WordWrap,
                }, Label.TextProperty, nameof(CircuitMapViewModel.Facts)),
                Surfaces.StatusBar(_viewModel, nameof(CircuitMapViewModel.Status), nameof(CircuitMapViewModel.IsBusy)),
            },
        };
    }

    private View BuildAtlasHeader()
    {
        var follow = new Button
        {
            Text = "Follow selected race",
            AutomationId = "TrackFollowMode",
            FontSize = Tokens.FontCaption,
            FontAttributes = FontAttributes.Bold,
            HeightRequest = Tokens.MinTouchTarget,
            BackgroundColor = Themes.Current.SurfaceMuted,
            TextColor = Themes.Current.TextPrimary,
        };
        follow.Clicked += (_, _) =>
        {
            _atlasMode = false;
            _loadGeneration++;
            RebuildContent();
            _ = LoadSelectedRaceAsync();
        };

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

        return new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                titleRow,
                _mapCaption,
                follow,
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
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                }, Label.TextProperty, nameof(CircuitMapViewModel.ImageCredit)),
                CircuitPhoto(),
                Surfaces.StatusBar(_viewModel, nameof(CircuitMapViewModel.Status), nameof(CircuitMapViewModel.IsBusy)),
            },
        };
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

        var caption = Surfaces.Mono(string.Empty, Tokens.FontCaption, Themes.Current.TextSecondary);
        caption.SetBinding(Label.TextProperty, nameof(CircuitMapViewModel.PhotoCaption));

        // One binding hides the whole block: an Image bound to null still takes its height and draws an
        // empty rectangle, which reads as a broken picture.
        var block = new VerticalStackLayout { Spacing = 2, Children = { image, caption } };
        block.SetBinding(
            IsVisibleProperty,
            new Binding(nameof(CircuitMapViewModel.PhotoSource), converter: new NotNullOrEmptyConverter()));

        return block;
    }

    private bool IsReplayForMap(ReplayState state) => _expectedGeneration is { } expected
        ? state.Generation == expected
        : _atlasMode
            ? _viewModel.SelectedCircuitId is { } selected && selected == state.Request?.CircuitId
            : _selection.IsReplayForSelection(state.Request);

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var state = _runner.State;
        var markers = ReadOnlySpan<TrackMarker>.Empty;
        ReplaySession? replay = null;
        if (state.IsDrawable && IsReplayForMap(state))
        {
            if (_runner.TryReadReplay(state.Generation, _frameBuffer, out state, out var count) && state.Session is { } session)
            {
                replay = session;
                markers = CollectMarkers(session, count);
            }
        }

        if (!ReferenceEquals(state, _paintedState) || (replay is not null) != _paintedReplay)
        {
            var matches = IsReplayForMap(state);
            var loading = matches && state.Phase == ReplayPhase.Loading;
            _replayProgress.IsVisible = _replayProgress.IsRunning = !_atlasMode && loading;
            var caption = replay is not null
                ? state.Phase == ReplayPhase.Ended ? $"Replay ended · {replay.Label}" : $"Recorded replay: {replay.Label}"
                : _expectedGeneration switch
                {
                    null when !_atlasMode && loading => "Loading replay cars…",
                    null when !_atlasMode && matches && state.Phase == ReplayPhase.Unavailable => state.Status,
                    null when !_atlasMode => _selection.Current?.Title is { Length: > 0 } title
                        ? $"{title} · selected race · no replay cars"
                        : "No race selected",
                    null => AtlasCaption,
                    var expected when expected != state.Generation => "This replay was replaced",
                    _ => state.Status,
                };
            _mapCaption.Text = caption;
            SemanticProperties.SetDescription(_canvas, caption);
            _paintedState = state;
            _paintedReplay = replay is not null;
        }

        _renderer.Draw(
            e.Surface.Canvas,
            e.Info.Width,
            e.Info.Height,
            replay?.Outline ?? (_expectedGeneration.HasValue ? null : _viewModel.Outline),
            markers,
            replay is not null,
            ChartPalettes.From(Themes.Current),
            _expectedGeneration.HasValue ? _mapCaption.Text
                : _viewModel.IsBusy ? "loading circuit…"
                : _viewModel.Status.Length > 0 ? _viewModel.Status
                : _atlasMode ? "no atlas outline" : "no replay geometry for the selected race",
            uiScale: (float)DeviceDisplay.Current.MainDisplayInfo.Density);
    }

    /// <summary>
    /// The cars on the map, resolved here because this is where a driver number becomes a code and a team colour.
    /// </summary>
    /// <remarks>
    /// Writes into a reused buffer and hands back a span: the map is invalidated from a timer, so allocating a
    /// twenty-entry array here was one allocation per frame for the life of the session. The renderer takes a span
    /// precisely so this need not be an array at all.
    /// </remarks>
    private ReadOnlySpan<TrackMarker> CollectMarkers(ReplaySession replay, int count)
    {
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
