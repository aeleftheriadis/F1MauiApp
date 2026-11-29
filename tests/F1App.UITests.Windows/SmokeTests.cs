using NUnit.Framework;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace F1App.UITests.Windows;

/// <summary>
/// Three smoke flows: the app starts, the shell navigates, and the report form is reachable and usable.
/// </summary>
/// <remarks>
/// Deliberately narrow. What the screens *say* is covered by the unit and visual tests for free; the only thing a real
/// build proves that they cannot is that a tap reaches the right page and that the accessibility tree exposes the
/// elements the data tests assume. Each flow therefore asserts existence and navigation, never content.
///
/// On Windows, <c>AutomationId</c> is reached through <c>MobileBy.AccessibilityId</c> — <c>MobileBy.Id</c> is the
/// Android/iOS/macOS form. That difference is why <see cref="Find"/> exists instead of calling the selector everywhere.
/// </remarks>
[TestFixture]
public sealed class SmokeTests
{
    [Test]
    public void TheAppStartsAndShowsAWindow()
    {
        Assert.That(Require().Title, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void TheMoreListExposesTheReportRow()
    {
        // On a phone the row lives in More; on desktop the same route is in the flyout. Both carry more.<route>.
        Assert.That(Find("more.report").Displayed, Is.True);
    }

    [Test]
    public void TheReportFormTakesATitleAndOffersTheTwoActions()
    {
        Find("more.report").Click();

        var title = Find("report.title");
        title.SendKeys("smoke test title");

        Assert.That(title.Text, Does.Contain("smoke test"));
        Assert.That(Find("report.open").Displayed, Is.True);
        Assert.That(Find("report.copy").Displayed, Is.True);
    }

    private static WindowsDriver Require()
    {
        if (AppiumSession.Driver is { } driver)
        {
            return driver;
        }

        Assert.Fail("no Appium session — see docs/deploy/ui-tests.md for the three prerequisites");
        throw new InvalidOperationException("Assert.Fail always throws");
    }

    private static AppiumElement Find(string automationId) =>
        Require().FindElement(MobileBy.AccessibilityId(automationId));
}
