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

        _left = NewPicker("Left car", nameof(CompareViewModel.Drivers));
        _right = NewPicker("Right car", nameof(CompareViewModel.Drivers));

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
        if (!_viewModel.RefreshDriverList())
        {
            return;
        }

        if (_viewModel.Drivers.Count > 0)
        {
            var (left, right) = _viewModel.SuggestPicks();
            _left.SelectedIndex = Math.Max(0, left);
            _right.SelectedIndex = Math.Max(0, right);
            _viewModel.LeftIndex = _left.SelectedIndex;
            _viewModel.RightIndex = _right.SelectedIndex;
            _viewModel.Build();
            _canvas?.InvalidateSurface();
        }
    }

    private View BuildContent()
    {
        // Controls created once in the constructor must leave the old tree before the rebuild.
        Surfaces.Detach(_left, _right, _canvas);

        var header = new VerticalStackLayout
        {
            Padding = new Thickness(Tokens.Space4, Tokens.Space3),
            Spacing = Tokens.Space2,
            Children =
            {
                Bind(new Label
                {
                    FontSize = Tokens.FontTitle,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Themes.Current.TextPrimary,
                }, Label.TextProperty, nameof(CompareViewModel.Headline)),
                Surfaces.PageIntro(
                    "Two drivers' speed traces over the same window of the session being replayed, plotted against "
                    + "elapsed time rather than distance; Results is where that session is chosen."),
                Surfaces.Field(_left, Tokens.MinTouchTarget),
                Surfaces.Field(_right, Tokens.MinTouchTarget),
                Bind(new Label
                {
                    FontSize = Tokens.FontCaption,
                    FontFamily = Tokens.MonoFont,
                    TextColor = Themes.Current.TextSecondary,
                }, Label.TextProperty, nameof(CompareViewModel.Status)),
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
        return layout;
    }

    private static Picker NewPicker(string title, string itemsPath)
    {
        var picker = new Picker
        {
            Title = title,
            TextColor = Themes.Current.TextPrimary,
            TitleColor = Themes.Current.TextSecondary,
            BackgroundColor = Colors.Transparent,
            MinimumHeightRequest = Tokens.MinPickerHeight,
        };

        picker.SetBinding(Picker.ItemsSourceProperty, itemsPath);
        return picker;
    }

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
