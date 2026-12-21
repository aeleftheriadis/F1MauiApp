using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.Android.Interfaces;

namespace F1App.UITests.Android;

/// <summary>
/// The Appium session for the Android build, started once per run and shared by the whole test collection.
/// </summary>
/// <remarks>
/// <para>
/// Uses Appium's <c>uiautomator2</c> driver. Two setup facts cost time to discover and are recorded here: the Appium
/// server must be **restarted** after installing a driver, or it answers "Could not find a driver for automationName
/// 'UiAutomator2'"; and on this machine <c>ANDROID_HOME</c> points at a directory that does not exist, so the server needs it
/// overridden to the real SDK. See <c>docs/deploy/ui-tests.md</c>.
/// </para>
/// <para>
/// <b>Debug builds and Fast Deployment:</b> a Debug APK installed with a bare <c>adb install</c> does not contain the
/// managed assemblies — they are pushed into the app's data directory by the build. Installing the APK alone makes the
/// app abort at startup with `Failed to initialize CoreCLR. Error code: 80070002`, which looks like a broken emulator and
/// is not. Use <c>dotnet build -f net11.0-android -c Debug -t:Install</c>, then attach with <c>noReset</c> so the driver
/// does not wipe what was deployed.
/// </para>
/// </remarks>
[CollectionDefinition(Name)]
public sealed class AppiumCollection : ICollectionFixture<AppiumSession>
{
    /// <summary>Collection name shared by the UI test classes.</summary>
    public const string Name = "android-appium";
}

/// <summary>Owns the one shared AndroidDriver for the test collection.</summary>
public sealed class AppiumSession : IDisposable
{
    /// <summary>Package name of the Android build.</summary>
    public const string AppPackage = "org.f1telemetry.companion";

    /// <summary>Launcher activity, as resolved on the emulator.</summary>
    public const string AppActivity = "crc6423ba25389b48a36e.MainActivity";

    /// <summary>How long a lookup waits for its element before reporting it missing.</summary>
    internal static readonly TimeSpan ImplicitWait = TimeSpan.FromSeconds(15);

    internal static AndroidDriver? Driver { get; private set; }

    public AppiumSession()
    {
        var options = new AppiumOptions
        {
            PlatformName = "Android",
            AutomationName = "UiAutomator2",
            App = null,
        };

        // UiAutomator2 treats deviceName as a label; udid selects the emulator when several are connected.
        options.AddAdditionalAppiumOption("udid", Environment.GetEnvironmentVariable("F1APP_UDID") ?? "emulator-5554");
        options.AddAdditionalAppiumOption("appPackage", AppPackage);
        options.AddAdditionalAppiumOption("appActivity", AppActivity);

        // Keep what Fast Deployment deployed, and start from a known screen.
        options.AddAdditionalAppiumOption("noReset", true);
        options.AddAdditionalAppiumOption("forceAppLaunch", true);
        options.AddAdditionalAppiumOption("newCommandTimeout", 180);

        Driver = new AndroidDriver(new Uri("http://127.0.0.1:4723/"), options, TimeSpan.FromSeconds(240));
        Driver.Manage().Timeouts().ImplicitWait = ImplicitWait;

        // uiautomator answers a query only once the window is idle: the timing tower rewrites its status line 30
        // times a second and a focused Entry blinks, so on those screens every query stalled until it failed.
        ((IHasSettings)Driver).SetSetting("waitForIdleTimeout", 0);
    }

    public void Dispose()
    {
        Driver?.Quit();
        Driver?.Dispose();
        Driver = null;
    }
}
