using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;

namespace F1App.UITests.Android;

/// <summary>
/// Three smoke flows on the phone idiom: the app starts on the season hub, the More list lists every destination, and the
/// report form is reachable, focusable and offers both actions.
/// </summary>
/// <remarks>
/// <para>
/// **This lane reaches what the Windows lane could not.** On a phone the destinations live in the `More` list, whose rows
/// carry `AutomationId`s, so the report form — behind an unexpandable flyout group on desktop — is scriptable here.
/// </para>
/// <para>
/// **Android locator facts, all measured:** a bottom tab is found by its accessible name
/// (<c>MobileBy.AccessibilityId("More")</c>); a MAUI `AutomationId` surfaces as the **resource-id**, fully qualified
/// (<c>com.companyname.f1mauiapp:id/report.title</c>), *not* as an accessibility id; and a `Grid` carrying a
/// `TapGestureRecognizer` reports `clickable="false"` yet still responds to `Click()` once the tap handler is not throwing
/// (it was: see `Feedback`).
/// </para>
/// </remarks>
[Collection(AppiumCollection.Name)]
public sealed class SmokeTests : IDisposable
{
    private const string Id = AppiumSession.AppPackage + ":id/";

    public void Dispose()
    {
        // xUnit owns ordering; leave the shared session on the tab the next test expects.
        for (var attempt = 0; attempt < 3 && Require().FindElements(MobileBy.AccessibilityId("Navigate up")).Any(); attempt++)
        {
            Require().FindElement(MobileBy.AccessibilityId("Navigate up")).Click();
            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        Require().FindElement(MobileBy.AccessibilityId("Season")).Click();
    }

    [Fact]
    public void TheAppStartsOnTheSeasonHub()
    {
        // "2026 season" is the hub's own subtitle: page content, not shell chrome.
        Assert.True(
            Require().FindElement(MobileBy.XPath("//*[@text='2026 season']")).Displayed,
            "the season hub did not show its current-season subtitle");
    }

    [Fact]
    public void TheMoreListExposesEveryDestination()
    {
        OpenMore();

        foreach (var route in new[] { "weekend", "results", "strategy", "track", "compare", "timing", "facts", "news", "settings", "report" })
        {
            Assert.True(Find(Id + "more." + route).Displayed, $"missing row for '{route}'");
        }
    }

    [Fact]
    public void TheReportFormTakesATitleAndOffersTheTwoActions()
    {
        OpenMore();
        Find(Id + "more.report").Click();

        var title = Find(Id + "report.title");
        title.SendKeys("smoke test title");

        Assert.Contains("smoke test", title.Text);
        Assert.True(Find(Id + "report.open").Displayed, "the open action is missing");
        Assert.True(Find(Id + "report.copy").Displayed, "the copy action is missing");
        Assert.True(Find(Id + "report.kind.Enhancement").Displayed, "the enhancement choice is missing");
    }

    /// <summary>Taps the More bottom tab and waits for its list to be on screen.</summary>
    private static void OpenMore()
    {
        Require().FindElement(MobileBy.AccessibilityId("More")).Click();
        Assert.True(Find(Id + "more.report").Displayed, "the More list did not open");
    }

    private static AppiumElement Find(string id) => Require().FindElement(MobileBy.Id(id));

    private static AndroidDriver Require()
    {
        if (AppiumSession.Driver is { } driver)
        {
            return driver;
        }

        Assert.Fail("no Appium session — see docs/deploy/ui-tests.md for the setup");
        throw new InvalidOperationException("Assert.Fail always throws");
    }
}
