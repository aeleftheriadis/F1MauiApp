using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace F1App.UITests.Windows;

/// <summary>
/// The Appium session for the Windows build, started once per run and shared by the whole test collection.
/// </summary>
/// <remarks>
/// <para>
/// Uses Appium's **WinCore** driver (<c>appium-wincore-driver</c>), which automates Windows desktop apps through UI
/// Automation from a server it spawns per session. WinCore needs no WinAppDriver: there is no separate binary, no
/// Developer Mode, no <c>install-wad</c>, and no <c>APPIUM_WAD_PATH</c> — the dependencies the deprecated
/// <c>appium-windows-driver</c> (a proxy to Microsoft's archived WinAppDriver) required. The one capability that changed
/// is <c>AutomationName</c>, which is <c>Wincore</c> rather than <c>Windows</c>; every locator used here is unchanged.
/// </para>
/// <para>
/// Setup, once:
/// <code>
/// npm install -g appium@4          # WinCore 4.x needs Appium 4
/// appium driver install wincore
/// </code>
/// The drive under test must be published unpackaged (no MSIX, no certificate) and the session needs a live, unlocked
/// desktop — UI Automation cannot drive a locked or headless session. See <c>docs/deploy/ui-tests.md</c>.
/// </para>
/// </remarks>
[CollectionDefinition(Name)]
public sealed class AppiumCollection : ICollectionFixture<AppiumSession>
{
    /// <summary>Collection name shared by the UI test classes.</summary>
    public const string Name = "windows-appium";
}

/// <summary>Owns the one shared WindowsDriver for the test collection.</summary>
public sealed class AppiumSession : IDisposable
{
    /// <summary>How long a lookup waits for its element before reporting it missing.</summary>
    internal static readonly TimeSpan ImplicitWait = TimeSpan.FromSeconds(5);

    internal static WindowsDriver? Driver { get; private set; }

    /// <summary>The published executable, or <c>F1APP_EXE</c> when set.</summary>
    /// <remarks>
    /// The runtime identifier is <em>probed</em>, never hardcoded: an unpackaged build lands in <c>win-x64</c> and a
    /// packaged one in <c>win10-x64</c>, and a hardcoded identifier means the suite reports three failures that are
    /// really one wrong path — which is exactly what it did until 2026-11-29.
    /// </remarks>
    private static string AppPath =>
        Environment.GetEnvironmentVariable("F1APP_EXE") ?? ProbeExecutable();

    private static string ProbeExecutable()
    {
        var root = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "src", "F1App.App", "bin", "Debug", "net11.0-windows10.0.19041.0"));

        foreach (var rid in new[] { "win-x64", "win10-x64" })
        {
            var candidate = Path.Combine(root, rid, "F1App.App.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            $"No F1App.App.exe under {root} in a known runtime folder. Build it first (see docs/deploy/ui-tests.md), " +
            "or set F1APP_EXE.");
    }

    public AppiumSession()
    {
        var options = new AppiumOptions
        {
            PlatformName = "Windows",
            AutomationName = "Wincore",
            App = Path.GetFullPath(AppPath),
        };

        Driver = new WindowsDriver(new Uri("http://127.0.0.1:4723/"), options, TimeSpan.FromSeconds(120));
        Driver.Manage().Timeouts().ImplicitWait = ImplicitWait;
    }

    public void Dispose()
    {
        Driver?.Quit();
        Driver?.Dispose();
        Driver = null;
    }
}
