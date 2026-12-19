using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

namespace F1App.UITests.Windows;

/// <summary>
/// Three smoke flows: the app starts, the navigation pane opens and lists its destinations, and a tap in the pane
/// reaches a page whose content is exposed to UI Automation.
/// </summary>
/// <remarks>
/// <para>
/// Deliberately narrow. What the screens *say* is covered by the unit and visual tests for free; the only thing a real
/// build proves that they cannot is that a tap reaches the right page and that the accessibility tree exposes the
/// elements the data tests assume.
/// </para>
/// <para>
/// <b>What the tree actually looks like, all of it measured on a live session:</b> MAUI renders the Shell flyout as a
/// WinUI <c>NavigationView</c>. It starts collapsed behind a toggle whose accessible name is <c>Open Navigation</c>
/// (<c>TogglePaneButton</c> is not exposed at all). The pane then lists the group headers and the <em>first</em> item of
/// each group; an <c>AutomationId</c> set on a <c>ShellContent</c> does not reach the item, and the remaining items of a
/// group are absent from the tree until that group is expanded by its chevron — clicking the group's name navigates to
/// its first destination instead. So this suite opens the pane, asserts the destinations it exposes, and proves a tap
/// lands on a page. Deeper flyout items stay manual; see <c>docs/deploy/ui-tests.md</c>.
/// </para>
/// </remarks>
[Collection(AppiumCollection.Name)]
public sealed class SmokeTests
{
    private static readonly string[] Groups = ["Live", "Championship", "Circuit", "People", "Media"];

    [Fact]
    public void TheAppStartsAndShowsAWindow()
    {
        Assert.False(string.IsNullOrEmpty(Require().Title), "the app window has no title");
    }

    [Fact]
    public void TheNavigationPaneOpensAndListsItsGroups()
    {
        OpenNavigation();

        foreach (var group in Groups)
        {
            Assert.True(FindByName(group).Displayed, $"'{group}' missing from the pane");
        }
    }

    [Fact]
    public void ATapInThePaneReachesAPageWhoseContentIsExposed()
    {
        OpenNavigation();
        FindByName("Pit wall").Click();

        // "DRIVER" is a column header in the pit-wall timing grid: page content, not shell chrome.
        Assert.True(FindByName("DRIVER").Displayed, "the pit-wall timing grid did not expose its DRIVER header");
    }

    [Fact]
    public void WeekendSessionOpensContextualResultsAndReplayLinks()
    {
        OpenNavigation();
        FindByName("Championship").Click();

        var action = AwaitByName("View session results");
        Assert.True(action is not null, "the weekend timetable did not expose a session results action");
        action!.Click();

        Assert.True(AwaitByName("Replay this session") is not null, "the contextual results page did not open");
        Assert.True(FindOrNull("results.replay.timing") is null, "the replay timing link appeared before a replay was accepted");

        // Let the pushed page settle before invoking its button; WinCore can swallow a click during transition.
        Thread.Sleep(TimeSpan.FromSeconds(2));
        FindByName("Replay this session").Click();
        Assert.True(AwaitAny(30, "results.replay.timing", "View replay timing") is not null,
            "the accepted replay did not expose a timing link");
    }

    private static AppiumElement? AwaitByName(string name)
    {
        var deadline = DateTime.UtcNow.AddMinutes(2);

        while (DateTime.UtcNow < deadline)
        {
            if (FindOrNull(name) is { } found)
            {
                return found;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static AppiumElement? AwaitAny(int seconds, params string[] names)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);

        while (DateTime.UtcNow < deadline)
        {
            foreach (var name in names)
            {
                if (FindOrNull(name) is { } found)
                {
                    return found;
                }
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static AppiumElement? FindOrNull(string name) =>
        Require().FindElements(MobileBy.Name(name))
            .Concat(Require().FindElements(MobileBy.AccessibilityId(name)))
            .FirstOrDefault(static element => element.Displayed);

    /// <summary>Opens the collapsed flyout; tolerant of a layout that keeps it open.</summary>
    private static void OpenNavigation()
    {
        try
        {
            FindByName("Open Navigation").Click();
        }
        catch (NoSuchElementException)
        {
            // Already expanded, which is fine on a wide window.
        }
    }

    private static AppiumElement FindByName(string name) => Require().FindElement(MobileBy.Name(name));

    private static WindowsDriver Require()
    {
        if (AppiumSession.Driver is { } driver)
        {
            return driver;
        }

        Assert.Fail("no Appium session — see docs/deploy/ui-tests.md for the setup");
        throw new InvalidOperationException("Assert.Fail always throws");
    }
}
