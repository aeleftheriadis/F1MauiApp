using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;

namespace F1App.UITests.Android;

/// <summary>
/// Three flows that assert a change rather than a presence: replaying a session moves the timing tower to the
/// session that was picked, the archive's search box empties the race list, and the RACES/RECORDS segment swaps
/// the list underneath it.
/// </summary>
/// <remarks>
/// <para>
/// The plan lists this as untested — "the interaction side (selecting a driver actually changing the trace, a tap
/// opening the right race)". Every flow here reads a value, performs the interaction, and requires a different
/// value afterwards, so a handler that was never wired fails the test. Nothing is compared against rendered
/// pixels: Android has no golden pipeline here, so a change is always read from text or the accessibility tree.
/// </para>
/// <para>
/// **Compare is deliberately left out.** Picking a car there changes only its two Skia traces: the one text the
/// screen owns ("{n} cars · {k} samples · {hh:mm:ss}") is refreshed from the replay, not from the pick, and the
/// picker's own selected text updates even when its handler is dead — an assertion on this screen would pass on a
/// broken build. Unassertable rather than asserted falsely; the traces stay covered by the offscreen visual tests.
/// </para>
/// <para>
/// Locator facts, measured on the emulator: a MAUI <c>Picker</c> surfaces as an <c>android.widget.EditText</c>
/// whose text is the selected item and whose hint is its Title; its list opens as <c>android:id/text1</c> rows;
/// the timing tower's badge carries the session label as its text and "Data source: a recorded session loaded
/// from OpenF1" as its content-desc; and a pushed page shows a "Navigate up" button that the tab bar does not
/// override — a tab tap on a pushed page is swallowed.
/// </para>
/// </remarks>
[TestFixture]
public sealed class InteractionTests
{
    private const string Id = AppiumSession.AppPackage + ":id/";

    /// <summary>One replay load is a few seconds; a session switch plus a cold weekend timetable is under a minute.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);

    private static readonly By NavigateUp = MobileBy.AccessibilityId("Navigate up");

    [TearDown]
    public void ReturnToTheSeasonTab()
    {
        // The fixture shares one session, and the first smoke flow asserts what the app opened on: leave it where
        // that flow expects to find it rather than wherever this fixture stopped.
        LeavePushedPages();
        Require().FindElement(MobileBy.AccessibilityId("Season")).Click();
    }

    [Test]
    public void ReplayingASessionFromResultsMovesTheTimingTowerToIt()
    {
        OpenSecondary("timing");
        var before = SettledSessionBadge();

        OpenSecondary("results");
        var session = ChooseAnotherSession(before);

        Find(MobileBy.XPath("//*[@text='Replay this session']")).Click();

        OpenSecondary("timing");
        var after = AwaitBadge(session);

        Assert.That(after, Is.Not.EqualTo(before), $"the tower still shows '{before}', the session it had before the tap");
        Assert.That(after, Does.Contain(session), $"the tower names '{after}', not '{session}', the session that was replayed");
        Assert.That(after, Does.Not.Contain("no data"), $"the replay of '{session}' did not load: the tower reports '{after}'");
    }

    [Test]
    public void SearchingTheArchiveEmptiesTheRaceListAndClearingItBringsItBack()
    {
        OpenTab("Archive");

        // The empty state is only in the tree while the race list has nothing to show, so its absence is the
        // "before" value and its arrival is the change a typed query has to produce.
        Assert.That(Present(Text("No races match")), Is.False, "the race list was already empty before anything was typed");

        var search = Find(MobileBy.XPath("//*[contains(@text, 'Search GP, circuit')]"));
        search.SendKeys("zzqqxx");

        Assert.That(Await(MobileBy.XPath("//*[@text='No races match']")), Is.Not.Null, "a query that matches no race left the list as it was");

        search.Clear();

        Assert.That(AwaitAbsent(Text("No races match")), Is.True, "clearing the query did not bring the races back");

        Require().HideKeyboard();
    }

    [Test]
    public void TheArchiveSegmentSwapsTheListUnderneathIt()
    {
        OpenTab("Archive");
        Find(Text("RACES")).Click();

        var recordBook = Text("ALL-TIME WINS · DRIVERS");
        Assert.That(Present(recordBook), Is.False, "the record book was on screen under the RACES segment");

        Find(Text("RECORDS")).Click();
        Assert.That(Await(recordBook), Is.Not.Null, "the RECORDS segment did not draw the record book");

        Find(Text("RACES")).Click();
        Assert.That(AwaitAbsent(recordBook), Is.True, "going back to RACES left the record book on screen");
    }

    /// <summary>The session the tower is showing, once two reads agree.</summary>
    /// <remarks>
    /// A tower that is still loading would otherwise be the "before" value, and the replay would look like it
    /// changed something even if the tap did nothing.
    /// </remarks>
    private static string SettledSessionBadge()
    {
        var previous = string.Empty;
        var deadline = DateTime.UtcNow + Patience;

        while (DateTime.UtcNow < deadline)
        {
            var current = SessionBadge();

            if (current.Length > 0
                && current == previous
                && !current.StartsWith("loading", StringComparison.Ordinal))
            {
                return current;
            }

            previous = current;
            Thread.Sleep(TimeSpan.FromSeconds(2));
        }

        Assert.Fail($"the timing tower never settled on a session (last read: '{previous}')");
        throw new InvalidOperationException("Assert.Fail always throws");
    }

    private static string SessionBadge() =>
        Find(MobileBy.AccessibilityId("Data source: a recorded session loaded from OpenF1")).Text;

    /// <summary>The badge once it names <paramref name="session"/>.</summary>
    private static string AwaitBadge(string session)
    {
        var deadline = DateTime.UtcNow + Patience;

        while (DateTime.UtcNow < deadline)
        {
            var current = SessionBadge();

            if (current.Contains(session, StringComparison.Ordinal))
            {
                return current;
            }

            Thread.Sleep(TimeSpan.FromSeconds(2));
        }

        return SessionBadge();
    }

    /// <summary>
    /// Opens the session picker and picks the first session that is not the one already playing.
    /// </summary>
    /// <returns>The session's name, without its date — the label the tower will carry.</returns>
    /// <remarks>
    /// The picker stays empty until the weekend timetable arrives, so the click waits for a selected value instead
    /// of opening an empty dialog.
    /// </remarks>
    private static string ChooseAnotherSession(string playing)
    {
        var deadline = DateTime.UtcNow + Patience;
        AppiumElement? picker = null;

        while (DateTime.UtcNow < deadline)
        {
            picker = Require().FindElements(MobileBy.ClassName("android.widget.EditText"))
                .FirstOrDefault(field => field.Text.Contains('·', StringComparison.Ordinal));

            if (picker is not null)
            {
                break;
            }

            Thread.Sleep(TimeSpan.FromSeconds(1));
        }

        Assert.That(picker, Is.Not.Null, "the results screen never listed a session to pick");
        picker!.Click();

        foreach (var row in Require().FindElements(MobileBy.XPath("//*[@resource-id='android:id/text1']")))
        {
            var name = row.Text.Split('·')[0].Trim();

            if (name.Length > 0 && name != playing)
            {
                row.Click();
                return name;
            }
        }

        Assert.Fail($"the session picker offered nothing but '{playing}'");
        throw new InvalidOperationException("Assert.Fail always throws");
    }

    /// <summary>Opens a screen listed in the More tab.</summary>
    private static void OpenSecondary(string route)
    {
        LeavePushedPages();

        var row = MobileBy.Id(Id + "more." + route);

        if (!Present(row))
        {
            Require().FindElement(MobileBy.AccessibilityId("More")).Click();
        }

        Find(row).Click();
    }

    /// <summary>Opens one of the five bottom tabs.</summary>
    private static void OpenTab(string tab)
    {
        LeavePushedPages();
        Require().FindElement(MobileBy.AccessibilityId(tab)).Click();
    }

    /// <summary>Pops every pushed page: on one, the tab bar is drawn but its taps do not switch tabs.</summary>
    private static void LeavePushedPages()
    {
        for (var attempt = 0; attempt < 3 && Present(NavigateUp); attempt++)
        {
            Require().FindElement(NavigateUp).Click();
            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }
    }

    private static AppiumElement? Await(By by)
    {
        var deadline = DateTime.UtcNow + Patience;

        while (DateTime.UtcNow < deadline)
        {
            var found = Require().FindElements(by).FirstOrDefault(element => element.Displayed);

            if (found is not null)
            {
                return found;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static bool AwaitAbsent(By by)
    {
        var deadline = DateTime.UtcNow + Patience;

        while (DateTime.UtcNow < deadline)
        {
            if (!Present(by))
            {
                return true;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return false;
    }

    /// <summary>Whether <paramref name="by"/> matches something visible, answered without the implicit wait.</summary>
    private static bool Present(By by)
    {
        var driver = Require();
        driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        try
        {
            return driver.FindElements(by).Any(element => element.Displayed);
        }
        finally
        {
            driver.Manage().Timeouts().ImplicitWait = AppiumSession.ImplicitWait;
        }
    }

    private static By Text(string text) => MobileBy.XPath($"//*[@text='{text}']");

    private static AppiumElement Find(By by) => Require().FindElement(by);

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
