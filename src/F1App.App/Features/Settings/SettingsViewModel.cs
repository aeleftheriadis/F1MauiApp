using System.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using F1App.Services;
using F1App.Telemetry.LiveFeed;
using F1App.Telemetry.Providers;
using F1App.Theme;

namespace F1App.Features.Settings;

/// <summary>App settings, including the opt-in for the unofficial live feed.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly JolpicaEnrollment? _jolpicaEnrollment;

    public SettingsViewModel(AppSettings settings, TimeProvider timeProvider, JolpicaEnrollment? jolpicaEnrollment = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _settings = settings;
        _timeProvider = timeProvider;
        _jolpicaEnrollment = jolpicaEnrollment;

        Observation = string.Empty;
    }

    /// <summary>
    /// Enables the unofficial Formula 1 live-timing hub. Off by default: undocumented endpoint, outside
    /// the project's open-API rule, and not something to turn on without deciding to.
    /// </summary>
    public bool LiveFeedEnabled
    {
        get => _settings.LiveFeedEnabled;
        set
        {
            if (_settings.LiveFeedEnabled == value)
            {
                return;
            }

            _settings.LiveFeedEnabled = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Whether an unhandled exception may be reported to the build's crash project. Only shown when the build carries a
    /// DSN, so a local build never offers a switch that changes nothing.
    /// </summary>
    public bool SendCrashReports
    {
        get => _settings.SendCrashReports;
        set
        {
            if (_settings.SendCrashReports == value)
            {
                return;
            }

            _settings.SendCrashReports = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Whether this build can report at all: the DSN was injected at build time.</summary>
    public bool CanReportCrashes => Diagnostics.SentryConfigured;

    /// <summary>Base address of the reader's own Blacktop gateway; empty means off.</summary>
    public string GatewayAddress
    {
        get => _settings.GatewayAddress;
        set
        {
            if (_settings.GatewayAddress == value)
            {
                return;
            }

            _settings.GatewayAddress = value;
            OnPropertyChanged();
        }
    }

    /// <summary>The <c>x-proxy-token</c> that gateway expects; empty means off.</summary>
    public string GatewayToken
    {
        get => _settings.GatewayToken;
        set
        {
            if (_settings.GatewayToken == value)
            {
                return;
            }

            _settings.GatewayToken = value;
            OnPropertyChanged();
        }
    }

    public bool HasJolpicaEnrollment => _jolpicaEnrollment is not null;
    public bool CanManageJolpicaKey => !IsManagingJolpicaKey;

    [ObservableProperty]
    public partial string? JolpicaKeyInput { get; set; }

    [ObservableProperty]
    public partial string JolpicaKeyStatus { get; set; } = "Checking enrollment…";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanManageJolpicaKey))]
    public partial bool IsManagingJolpicaKey { get; set; }

    [RelayCommand]
    private Task RefreshJolpicaKeyStatusAsync() => ManageJolpicaKeyAsync(async enrollment =>
        JolpicaKeyStatus = await enrollment.IsEnrolledAsync() ? "Key saved on this device." : "No key saved. Using direct Jolpica data.");

    [RelayCommand]
    private Task SaveJolpicaKeyAsync() => ManageJolpicaKeyAsync(async enrollment =>
    {
        var key = JolpicaKeyInput?.Trim();
        JolpicaKeyInput = null;
        if (!JolpicaSnapshotClient.IsValidKey(key))
        {
            JolpicaKeyStatus = "Enter a valid enrollment key. No changes were saved.";
            return;
        }

        await enrollment.SaveAsync(key!);
        JolpicaKeyStatus = "Key saved on this device.";
    });

    [RelayCommand]
    private Task ClearJolpicaKeyAsync() => ManageJolpicaKeyAsync(async enrollment =>
    {
        JolpicaKeyInput = null;
        await enrollment.ClearAsync();
        JolpicaKeyStatus = "No key saved. Using direct Jolpica data.";
    });

    private async Task ManageJolpicaKeyAsync(Func<JolpicaEnrollment, Task> action)
    {
        if (_jolpicaEnrollment is null || IsManagingJolpicaKey)
        {
            return;
        }

        IsManagingJolpicaKey = true;
        try
        {
            await action(_jolpicaEnrollment);
        }
        catch (Exception)
        {
            JolpicaKeyStatus = "Could not access secure storage. Try again or ask the operator to revoke the key.";
        }
        finally
        {
            IsManagingJolpicaKey = false;
        }
    }

    [ObservableProperty]
    public partial string Observation { get; set; }

    [ObservableProperty]
    public partial bool IsTesting { get; set; }

    /// <summary>Labels for the theme picker, in <see cref="ThemeMode"/> order.</summary>
    public IList ThemeModes { get; } = new List<string> { "Follow system", "Light", "Dark" };

    /// <summary>Selected index into <see cref="ThemeModes"/>.</summary>
    public int ThemeIndex
    {
        get => (int)Themes.Mode;
        set
        {
            if (value < 0 || value > 2 || (int)Themes.Mode == value)
            {
                return;
            }

            Themes.Apply((ThemeMode)value);
            OnPropertyChanged();
        }
    }

    /// <summary>False while a probe is running, so the button cannot fire twice.</summary>
    public bool CanTest => !IsTesting;

    /// <summary>Opens the live-timing hub for a few seconds and reports exactly what happened.</summary>
    public async Task TestLiveFeedAsync(CancellationToken cancellationToken)
    {
        if (IsTesting)
        {
            return;
        }

        IsTesting = true;
        OnPropertyChanged(nameof(CanTest));
        Observation = "negotiating…";

        try
        {
            var started = _timeProvider.GetUtcNow();

            // Frames are captured so the next live session yields an offline fixture for the parser.
            var capturePath = Path.Combine(FileSystem.AppDataDirectory, "live-frames.jsonl");

            var observation = await OfficialLiveTimingClient
                .ObserveAsync(TimeSpan.FromSeconds(8), capturePath, cancellationToken)
                .ConfigureAwait(true);

            var elapsed = _timeProvider.GetUtcNow() - started;

            Observation = observation switch
            {
                { Error: { Length: > 0 } error } => $"failed: {error}",
                { FramesObserved: 0 } =>
                    $"connected and subscribed in {elapsed.TotalSeconds:F1}s, no frames " +
                    "(expected outside a live session)",
                _ =>
                    $"{observation.FramesObserved} frames, standings parsed: {observation.StandingsParsed}, " +
                    $"captured {observation.FramesCaptured} to {observation.CapturePath} " +
                    $"· targets: {string.Join(", ", observation.FrameTargets)}",
            };
        }
        catch (OperationCanceledException)
        {
            Observation = "cancelled";
        }
        catch (Exception exception)
        {
            Observation = $"failed: {exception.GetType().Name}";
        }
        finally
        {
            IsTesting = false;
            OnPropertyChanged(nameof(CanTest));
        }
    }
}
