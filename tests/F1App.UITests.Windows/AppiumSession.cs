using NUnit.Framework;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace F1App.UITests.Windows;

/// <summary>
/// The Appium session for the Windows build, started once per run.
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
[SetUpFixture]
public sealed class AppiumSession
{
    internal static WindowsDriver? Driver { get; private set; }

    /// <summary>The published executable, or <c>F1APP_EXE</c> when set.</summary>
    private static string AppPath =>
        Environment.GetEnvironmentVariable("F1APP_EXE")
        ?? Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "src", "F1App.App", "bin", "Debug", "net11.0-windows10.0.19041.0", "win10-x64", "F1App.App.exe");

    [OneTimeSetUp]
    public void StartSession()
    {
        var options = new AppiumOptions
        {
            PlatformName = "Windows",
            AutomationName = "Wincore",
            App = Path.GetFullPath(AppPath),
        };

        Driver = new WindowsDriver(new Uri("http://127.0.0.1:4723/"), options, TimeSpan.FromSeconds(120));
        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
    }

    [OneTimeTearDown]
    public void StopSession()
    {
        Driver?.Quit();
        Driver?.Dispose();
        Driver = null;
    }
}
