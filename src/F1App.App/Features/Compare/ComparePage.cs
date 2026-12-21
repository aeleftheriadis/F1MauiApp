using F1App.Theme;
using F1App.Visuals;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace F1App.Features.Compare;

/// <summary>Two cars' speed traces over the replay window, drawn on a Skia surface.</summary>
/// <remarks>
/// Speed against elapsed time, not against distance: distance is not in the payload, and inventing it by
/// integrating GPS would be a different (and wrong) claim. Time is what the samples actually carry.
/// </remarks>
public sealed class ComparePage : ContentPage, IDisposable
{
    private readonly CompareViewModel _viewModel;
    private readonly SKCanvasView _canvas;
    private readonly Picker _left;
    private readonly Picker _right;
    // Device pixels, not points: the renderer draws on a raw Skia canvas and cannot ask a device for its density.
    private readonly CompareRenderer _renderer =
        new((float)(Tokens.FontCaption * DeviceDisplay.MainDisplayInfo.Density));
    private readonly IDispatcherTimer _timer;
    private bool _disposed;

    public ComparePage(CompareViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        BindingContext = viewModel;
        Title = "Compare";
        BackgroundColor = Themes.Current.Background;
        SafeAreaEdges = SafeAreaEdges.Container;

        _left = NewPicker("Left car");
        _right = NewPicker("Right car");

        _left.SelectedIndexChanged += (_, _) =>
        {
            _viewModel.LeftIndex = _left.SelectedIndex;
            _viewModel.Build();
            _canvas?.InvalidateSurface();
        };

        _right.SelectedIndexChanged += (_, _) =>
        {
            _viewModel.RightIndex = _right.SelectedIndex;
            _viewModel.Build();
            _canvas?.InvalidateSurface();
        };

        _canvas = new SKCanvasView { BackgroundColor = Themes.Current.Background };
        _canvas.SetBinding(IsVisibleProperty, nameof(CompareViewModel.ShowChart));
        _canvas.PaintSurface += OnPaintSurface;

        A11y.WatchStatus(_viewModel, nameof(CompareViewModel.Status), () => _viewModel.Status);
        Content = BuildContent();

        // The palette swap is the C# equivalent of a dictionary swap: rebuild from the new palette.
        Themes.RebuildOnChange(this, BuildContent);

        // The replay can be switched from another screen, so poll the runner once a second.
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (_, _) => SyncDrivers();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _timer.Start();
        SyncDrivers();
    }

    protected override void OnDisappearing()
    {
        _timer.Stop();
        base.OnDisappearing();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _timer.Stop();
        _canvas.PaintSurface -= OnPaintSurface;
        _renderer.Dispose();
        _disposed = true;
    }

    private void SyncDrivers()
    {
        var previousReason = _viewModel.EmptyReason;
        var driversChanged = _viewModel.RefreshDriverList();
        if (driversChanged && _viewModel.Drivers.Count > 0)
        {
            var (left, right) = _viewModel.SuggestPicks();
            _left.SelectedIndex = Math.Max(0, left);
            _right.SelectedIndex = Math.Max(0, right);
            _viewModel.LeftIndex = _left.SelectedIndex;
            _viewModel.RightIndex = _right.SelectedIndex;
            _viewModel.Build();
        }

        if (driversChanged || previousReason != _viewModel.EmptyReason)
        {
            _canvas.InvalidateSurface();
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_left, _right, _canvas);

        var headline = Bind(new Label
        {
            FontSize = Tokens.FontTitle,
            FontAttributes = FontAttributes.Bold,
            TextColor = Themes.Current.TextPrimary,
        }, Label.TextProperty, nameof(CompareViewModel.Headline));
        SemanticProperties.SetHeadingLevel(headline, SemanticHeadingLevel.Level1);

        var status = Bind(new Label
        {
            FontSize = Tokens.FontCaption,
            FontFamily = Tokens.MonoFont,
            TextColor = Themes.Current.TextSecondary,
        }, Label.TextProperty, nameof(CompareViewModel.Status));
        status.SetBinding(IsVisibleProperty, nameof(CompareViewModel.ShowChart));

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                headline,
                Surfaces.PageIntro(
                    "Two drivers' speed traces over the replay window, by time."),
                Surfaces.Field(_left, Tokens.MinTouchTarget),
                Surfaces.Field(_right, Tokens.MinTouchTarget),
                status,
            },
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
        layout.Add(_canvas, 0, 1);
        layout.Add(Surfaces.LoadingPlaceholder(_viewModel, nameof(CompareViewModel.IsLoading), "Loading comparison…", "compare.loading"), 0, 1);
        return layout;
    }

    private Picker NewPicker(string title) => new()
    {
        Title = title,
        ItemsSource = _viewModel.Drivers,
        TextColor = Themes.Current.TextPrimary,
        TitleColor = Themes.Current.TextSecondary,
        BackgroundColor = Colors.Transparent,
        MinimumHeightRequest = Tokens.MinPickerHeight,
    };

    private void OnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        _renderer.Draw(
            e.Surface.Canvas,
            e.Info.Width,
            e.Info.Height,
            _viewModel.Left,
            _viewModel.Right,
            ChartPalettes.From(Themes.Current),
            _viewModel.EmptyReason);
    }

    private static T Bind<T>(T target, BindableProperty property, string path)
        where T : BindableObject
    {
        target.SetBinding(property, path);
        return target;
    }
}
