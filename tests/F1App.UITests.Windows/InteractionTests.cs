using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Interactions;

namespace F1App.UITests.Windows;

/// <summary>
/// Windows interaction flows: replaying a selected session from Results changes the Timing badge, and the Archive
/// search and narrow-layout RACES/RECORDS segment change what the list shows.
/// </summary>
/// <remarks>
/// <para>
/// The desktop flyout lists only the five groups; a group opens its first destination and the group's remaining
/// destinations are the named tab strip items under the title (for example <c>Results</c> and <c>Archive</c> in
/// <c>Championship</c>). These flows open the flyout, click the group to open its first destination, and then click
/// the destination's tab by name. The Results replay flow
/// still needs the selected weekend's recorded OpenF1 sessions; the Archive flows read the bundled F1DB seed the
/// app already ships, so they do not depend on a provider response.
/// </para>
/// <para>
/// On a wide desktop the Archive shows races and the record book side by side and intentionally omits the
/// RACES/RECORDS segment. The segment flow resizes the app window below <c>Responsive.Breakpoint</c> (900 pt) for the
/// duration of that check and restores the original size afterwards.
/// </para>
/// </remarks>
[Collection(AppiumCollection.Name)]
public sealed class InteractionTests : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);

    public void Dispose()
    {
        if (AppiumSession.Driver is null)
        {
            return;
        }

        // The session is shared: leave the next flow on the same root page the smoke flows expect.
        try
        {
            OpenNavigation();
            FindByNameOrNull("Pit wall")?.Click();
        }
        catch (WebDriverException)
        {
            // Best-effort reset only; the next flow reports the page it actually lands on.
        }
    }

    [Fact]
    public void ReplayingASelectedSessionFromResultsMovesTheTimingBadgeToIt()
    {
        OpenDestination("Championship", "Results");
        var picker = AwaitById("results.session");
        Assert.True(picker is not null, "the Results screen did not expose its session picker");
        var defaultLabel = AwaitText("results.session", static text => text.Length > 0);
        Assert.True(defaultLabel is not null, "the Results session picker listed no selected session");
        var defaultName = SessionName(defaultLabel!);
        Assert.False(string.IsNullOrEmpty(defaultName), "the Results session picker did not name its session");

        PressReplay();

        var before = ReadTimingBadgeContaining(defaultName);

        OpenDestination("Championship", "Results");
        var currentLabel = AwaitText("results.session", static text => text.Length > 0);
        Assert.True(currentLabel is not null, "the Results session picker lost its selected session");
        var selectedLabel = ChooseEarlierReplayableSession("results.session", currentLabel!);
        var selectedName = SessionName(selectedLabel);
        Assert.NotEqual(defaultName, selectedName);

        PressReplay();

        var after = ReadTimingBadgeContaining(selectedName);

        Assert.NotEqual(before, after);
        Assert.Contains(selectedName, after, StringComparison.Ordinal);
        Assert.False(after.Contains("unavailable", StringComparison.OrdinalIgnoreCase),
            $"the replay of '{selectedName}' did not load: the Timing badge reports '{after}'");
    }

    [Fact]
    public void SwitchingTrackModeAndReturningLeavesThePageUsable()
    {
        OpenDestination("Circuit", "Track");
        var atlas = AwaitById("TrackAtlasMode");
        Assert.True(atlas is not null, "the Track screen did not offer the Circuit atlas mode");
        atlas!.Click();
        var follow = AwaitById("TrackFollowMode");
        Assert.True(follow is not null, "the Circuit atlas mode did not offer following the selected race");
        follow!.Click();
        Assert.True(AwaitById("TrackAtlasMode") is not null, "Track did not return to following the selected race");

        // Leaving disposes or hides the page while a load may still be running; returning must find it usable.
        OpenDestination("Championship", "Results");
        OpenDestination("Circuit", "Track");
        Assert.True(AwaitById("TrackAtlasMode") is not null, "Track was not usable after leaving and returning");
    }

    [Fact]
    public void OpeningATimingReplayAndGoingBackReturnsToResults()
    {
        OpenDestination("Championship", "Results");
        PressReplay();
        var timing = FindOrNullById("results.replay.timing");
        Assert.True(timing is not null, "the accepted replay did not expose a timing link");
        timing!.Click();
        Thread.Sleep(TimeSpan.FromSeconds(2));
        Assert.False(PresentById("results.replay.timing"), "the timing link was still on screen after opening Timing");

        var back = FindByNameOrNull("Back");
        Assert.True(back is not null, "the Timing page did not expose a Back button");
        back!.Click();
        var returned = AwaitById("results.replay.timing");
        Assert.True(returned is not null, "going back from Timing did not return to Results");

        // The link that opened Timing must hold keyboard focus again after the Back.
        var focus = returned!.GetAttribute("HasKeyboardFocus");
        Assert.True(string.Equals(focus, "True", StringComparison.OrdinalIgnoreCase),
            $"the timing link that opened Timing did not regain keyboard focus (HasKeyboardFocus='{focus}')");
    }

    [Fact]
    public void SearchingTheArchiveEmptiesTheRaceListAndClearingItBringsItBack()
    {
        OpenDestination("Championship", "Archive");
        var search = AwaitById("archive.search");
        Assert.True(search is not null, "the Archive screen did not expose its search field");
        Assert.True(AwaitEmptyStateTitle(static title => title.Length == 0),
            "the Archive search empty state was already showing before a query");

        search!.SendKeys("zzqqxx");
        Assert.True(AwaitEmptyStateTitle(static title => title.Length > 0),
            "a query that matches no race did not show the empty state");

        search.Clear();
        Assert.True(AwaitEmptyStateTitle(static title => title.Length == 0),
            "clearing the query did not bring the races back");
    }

    [Theory]
    [InlineData(0x0D)] // Enter
    [InlineData(0x20)] // Space
    public void AKeyboardKeyOpensTheFocusedArchiveRace(int virtualKeyCode)
    {
        const string RaceRow = "2024 British Grand Prix at Silverstone Circuit: won by Lewis Hamilton for Mercedes";
        const string RaceDetail = "2024 · round 12 · Silverstone Circuit · 07 Jul 2024";
        FindByNameOrNull("Close Navigation")?.Click();
        if (!PresentById("archive.search"))
        {
            if (FindTabByNameOrNull("Archive") is { } tab)
            {
                tab.Click();
            }
            else
            {
                OpenDestination("Live", "Archive");
            }
        }

        var search = AwaitById("archive.search");
        Assert.NotNull(search);
        search.Clear();
        search.SendKeys("silverstone");

        try
        {
            var row = AwaitByName(RaceRow);
            Assert.NotNull(row);
            ExecuteWincore("windows: setFocus", ElementArgs(row));
            Assert.Equal("True", row.GetAttribute("HasKeyboardFocus"), ignoreCase: true);

            ExecuteWincore("windows: keys", new Dictionary<string, object>
            {
                ["actions"] = new object[] { new Dictionary<string, object> { ["virtualKeyCode"] = virtualKeyCode } },
            });

            Assert.True(SpinWait.SpinUntil(() => FindByNameOrNull(RaceDetail) is not null, TimeSpan.FromSeconds(10)),
                $"Key 0x{virtualKeyCode:X} did not open the focused 2024 British Grand Prix");
        }
        finally
        {
            if (FindOrNullById("NavigationViewBackButton") is { } back)
            {
                back.Click();
            }

            FindOrNullById("archive.search")?.Clear();
        }
    }

    [Fact]
    public void TheArchiveSegmentSwapsTheListInNarrowLayout()
    {
        var driver = Require();
        var originalSize = driver.Manage().Window.Size;
        try
        {
            OpenDestination("Championship", "Archive");
            Assert.True(AwaitById("archive.search") is not null, "the Archive screen did not open");

            driver.Manage().Window.Size = new System.Drawing.Size(700, 760);

            Assert.True(AwaitById("archive.segment.records") is not null,
                "the narrow Archive layout did not expose the RACES/RECORDS segment");
            Assert.True(FindOrNullById("archive.segment.races") is not null, "the RACES segment is missing");
            FindById("archive.segment.races").Click();
            Assert.True(AwaitById("archive.races") is not null,
                "the RACES segment did not show the race list");
            Assert.False(PresentById("archive.official-points"),
                "the record book was on screen under the RACES segment");

            FindById("archive.segment.records").Click();
            Assert.True(AwaitById("archive.official-points") is not null,
                "the RECORDS segment did not show the record book");
            Assert.False(PresentById("archive.races"),
                "the race list stayed on screen under the RECORDS segment");

            FindById("archive.segment.races").Click();
            Assert.True(AwaitById("archive.races") is not null,
                "going back to RACES did not show the race list");
            Assert.False(PresentById("archive.official-points"),
                "the record book stayed on screen under the RACES segment");
        }
        finally
        {
            if (AppiumSession.Driver is not null)
            {
                try
                {
                    FindOrNullById("archive.segment.races")?.Click();
                }
                catch (WebDriverException)
                {
                    // Best-effort restore; the next flow reports what it actually lands on.
                }

                try
                {
                    driver.Manage().Window.Size = originalSize;
                }
                catch (WebDriverException)
                {
                    // Best-effort restore; the next flow reports the size it actually finds.
                }
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }
    }

    /// <summary>Opens a flyout group, then its destination in the group's tab strip.</summary>
    private static void OpenDestination(string group, string destination)
    {
        OpenNavigation();

        var header = AwaitByName(group);
        Assert.True(header is not null, $"the navigation pane did not list the '{group}' group");
        header!.Click();
        Thread.Sleep(TimeSpan.FromMilliseconds(500));

        var tab = AwaitTabByName(destination);
        Assert.True(tab is not null, $"the '{group}' tab strip did not expose '{destination}'");
        tab!.Click();
        Thread.Sleep(TimeSpan.FromMilliseconds(500));
    }

    private static void PressReplay()
    {
        var replay = AwaitById("results.replay");
        Assert.True(replay is not null, "the Results screen did not expose its replay action");
        replay!.Click();
        Assert.True(AwaitById("results.replay.timing") is not null,
            "the accepted replay did not expose a timing link");
    }

    private static string ChooseEarlierReplayableSession(string id, string currentLabel)
    {
        var picker = AwaitById(id);
        Assert.True(picker is not null, "the Results screen did not expose its session picker");

        // The default is the latest completed session (Race). The first session (Practice 1) is the other completed
        // session whose GPS outline is drawable in this weekend; Qualifying and later practices fail the lap check.
        if (!TryChooseFirstSessionWithWincore(picker!, out var opened))
        {
            if (!opened)
            {
                picker!.Click();
                Thread.Sleep(TimeSpan.FromMilliseconds(400));
            }

            new Actions(Require()).SendKeys(Keys.Home).SendKeys(Keys.Enter).Perform();
        }

        var selected = AwaitText(id, text =>
            text.Length > 0 && !string.Equals(text, currentLabel, StringComparison.Ordinal));
        Assert.True(selected is not null,
            "the Results session picker did not move to an earlier replayable session");
        return selected!;
    }

    private static bool TryChooseFirstSessionWithWincore(AppiumElement picker, out bool opened)
    {
        opened = false;
        try
        {
            ExecuteWincore("windows: setFocus", ElementArgs(picker));
            ExecuteWincore("windows: expand", ElementArgs(picker));
            opened = true;
            ExecuteWincore("windows: keys", new Dictionary<string, object>
            {
                ["actions"] = new object[]
                {
                    new Dictionary<string, object> { ["virtualKeyCode"] = 0x24 },
                    new Dictionary<string, object> { ["pause"] = 150 },
                    new Dictionary<string, object> { ["virtualKeyCode"] = 0x0D },
                },
            });
            return true;
        }
        catch (WebDriverException)
        {
            // WinCore commands unavailable or unsupported here; the caller falls back to click + Home + Enter.
            return false;
        }
    }

    private static string ReadTimingBadgeContaining(string session)
    {
        OpenDestination("Circuit", "Timing");
        Assert.True(AwaitById("timing.session") is not null, "the Timing screen did not expose its session badge");
        var badge = AwaitText("timing.session", text => text.Contains(session, StringComparison.Ordinal));
        Assert.True(badge is not null,
            $"the Timing session badge never named '{session}' (last read: '{TextOfId("timing.session")}')");
        return badge!;
    }

    private static string SessionName(string label) => label.Split('·')[0].Trim();

    private static void OpenNavigation()
    {
        if (FindByNameOrNull("Open Navigation") is { } toggle)
        {
            toggle.Click();
            Thread.Sleep(TimeSpan.FromMilliseconds(300));
        }
    }

    private static bool AwaitEmptyStateTitle(Func<string, bool> predicate)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline && AppiumSession.Driver is not null)
        {
            var title = FindOrNullById("archive.empty.title");
            if (predicate(title is null ? string.Empty : TextOf(title)))
            {
                return true;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return false;
    }

    private static AppiumElement? AwaitByName(string name)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline && AppiumSession.Driver is not null)
        {
            if (FindByNameOrNull(name) is { } found)
            {
                return found;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static AppiumElement? AwaitTabByName(string name)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline && AppiumSession.Driver is not null)
        {
            if (FindTabByNameOrNull(name) is { } found)
            {
                return found;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static AppiumElement? AwaitById(string id)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline && AppiumSession.Driver is not null)
        {
            if (FindOrNullById(id) is { } found)
            {
                return found;
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static string? AwaitText(string id, Func<string, bool> matches)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline && AppiumSession.Driver is not null)
        {
            if (FindOrNullById(id) is { } element)
            {
                var text = TextOf(element);
                if (matches(text))
                {
                    return text;
                }
            }

            Thread.Sleep(TimeSpan.FromMilliseconds(500));
        }

        return null;
    }

    private static string TextOfId(string id) =>
        FindOrNullById(id) is { } element ? TextOf(element) : string.Empty;

    private static string TextOf(AppiumElement element)
    {
        var wincore = TryReadWincoreValue(element);
        if (wincore.Length > 0)
        {
            return wincore;
        }

        if (string.Equals(element.TagName, "ComboBox", StringComparison.Ordinal))
        {
            var selected = TryReadSelectedItemText(element);
            if (selected.Length > 0)
            {
                return selected;
            }
        }

        try
        {
            var value = element.GetAttribute("Value");
            if (!string.IsNullOrEmpty(value))
            {
                return value;
            }
        }
        catch (WebDriverException)
        {
            // Some WinUI controls do not expose a Value property; fall back to Name.
        }

        return element.GetAttribute("Name") ?? string.Empty;
    }

    private static string TryReadSelectedItemText(AppiumElement element)
    {
        try
        {
            var selected = ExecuteWincore("windows: selectedItem", ElementArgs(element));
            var id = selected switch
            {
                IDictionary<string, object> map when map.TryGetValue(
                    "element-6066-11e4-a52e-4f735466cecf", out var value) => value?.ToString(),
                string text when text.Length > 0 => text,
                null => null,
                _ => selected.GetType().GetProperty("Id")?.GetValue(selected)?.ToString(),
            };

            return string.IsNullOrEmpty(id) ? string.Empty : new AppiumElement(Require(), id).Text;
        }
        catch (WebDriverException)
        {
            return string.Empty;
        }
    }

    private static string TryReadWincoreValue(AppiumElement element)
    {
        try
        {
            return ExecuteWincore("windows: getValue", ElementArgs(element))?.ToString() ?? string.Empty;
        }
        catch (WebDriverException)
        {
            return string.Empty;
        }
    }

    private static bool PresentById(string id) => FindOrNullById(id) is not null;

    private static AppiumElement? FindOrNullById(string id) =>
        Probe(driver => driver.FindElements(MobileBy.AccessibilityId(id))
            .FirstOrDefault(static element => element.Displayed));

    private static AppiumElement? FindByNameOrNull(string name) =>
        Probe(driver => driver.FindElements(MobileBy.Name(name))
            .Concat(driver.FindElements(MobileBy.AccessibilityId(name)))
            .FirstOrDefault(static element => element.Displayed));

    private static AppiumElement? FindTabByNameOrNull(string name) =>
        Probe(driver => driver.FindElements(MobileBy.Name(name))
            .FirstOrDefault(static element => element.Displayed && element.TagName == "TabItem"));

    private static T? Probe<T>(Func<WindowsDriver, T?> probe)
        where T : class
    {
        if (AppiumSession.Driver is not { } driver)
        {
            return null;
        }

        var timeouts = driver.Manage().Timeouts();
        timeouts.ImplicitWait = TimeSpan.Zero;
        try
        {
            return probe(driver);
        }
        finally
        {
            try
            {
                if (AppiumSession.Driver is not null)
                {
                    timeouts.ImplicitWait = AppiumSession.ImplicitWait;
                }
            }
            catch (WebDriverException)
            {
                // The session ended mid-probe; there is nothing left to restore.
            }
        }
    }

    private static object? ExecuteWincore(string script, Dictionary<string, object> args) =>
        ((IJavaScriptExecutor)Require()).ExecuteScript(script, args);

    private static Dictionary<string, object> ElementArgs(AppiumElement element) =>
        new() { ["elementId"] = element.Id };

    private static AppiumElement FindById(string id) => Require().FindElement(MobileBy.AccessibilityId(id));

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
