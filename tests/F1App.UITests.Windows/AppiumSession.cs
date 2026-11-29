using NUnit.Framework;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace F1App.UITests.Windows;

/// <summary>
/// The Appium session for the Windows build, started once per run.
/// </summary>
/// <remarks>
/// <para>
/// This is the platform half of Microsoft's documented shape
/// (<c>learn.microsoft.com/dotnet/maui/deployment/ui-testing</c>): one process-wide session configured before the first
/// test, located by <c>AutomationId</c> — which on Windows is reached through <c>MobileBy.AccessibilityId</c>, not
/// <c>MobileBy.Id</c>.
/// </para>
/// <para>
/// It needs three things that this repository does not provision: the app published unpackaged, Appium running
/// (<c>npx appium</c>) with the windows driver installed, and <b>WinAppDriver 1.2.1</b> — which Microsoft has frozen
/// ("no longer under active development"). That single archived dependency is why this lane is opt-in and not part of
/// CI; see <c>docs/research/2026-11-28-testing.md</c> and <c>docs/deploy/ui-tests.md</c>.
/// </para>
/// <para>
/// Nothing here has ever run. The project compiles; no session has been established against a real build.
/// </para>
/// </remarks>
[SetUpFixture]
public sealed class AppiumSession
{
    internal static WindowsDriver? Driver { get; private set; }

    /// <summary>Set this to the published executable, or leave it to the default below.</summary>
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
            AutomationName = "Windows",
            PlatformName = "Windows",
            App = Path.GetFullPath(AppPath),
        };

        Driver = new WindowsDriver(new Uri("http://127.0.0.1:4723"), options, TimeSpan.FromSeconds(90));
    }

    [OneTimeTearDown]
    public void StopSession()
    {
        Driver?.Quit();
        Driver?.Dispose();
        Driver = null;
    }
}
