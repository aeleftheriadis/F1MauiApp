# Device baseline: four follow-on navigation journeys

**Status: Journey 2 exercised on both platforms; Journey 3 started; Journeys 4–5 pending.** Prepared by four read-only reviewers against `faa6c81`. Run in order after the [replay handoff](2026-12-06-navigation-ux-review.md#five-baseline-journeys-and-acceptance-checks), one shared device session at a time. Historical examples help select records; they do not prove availability now. This is the protocol, not an implementation spec.

## Record for every run

- Record app ref/build, device/OS, viewport and text size, navigation mode, input/screen reader, and starting page. For a first-use check give the task but not the route. Record first choice and wrong turns before coaching.
- On Android test ~360 dp with normal and large text and use toolbar **Navigate up** and system Back separately. Record whether tabs shown beneath a pushed page respond. On Windows check narrow/wide and Tab/Shift+Tab, arrows and Enter/Space without a pointer. A pointer can diagnose a route but doesn't pass keyboard acceptance. Record TalkBack/Narrator name, role, activation and the first focus target after return; an automation tree alone is not screen-reader verification.
- Record actual child content plus parent, selected values, list anchor and focus after return. Do not substitute direct route jumps or tab/flyout changes for native Back. An Appium locator from source is a candidate until observed. See the UI harness setup and known limits for [Windows](../deploy/ui-tests.md#ui-tests-windows-appium-wincore) and [Android](../deploy/ui-tests.md#android-working-appium-uiautomator2).
- Classify each checkpoint separately: navigation, data coverage, loading, throttling/transport, input/accessibility, or blocked environment. Do not retry past provider limits or infer a usable result from retained rows after a failed reload.

## 2. Archive → a race → circuit history

1. Prompt: **“Find the 2024 British Grand Prix and see who won at that circuit.”** Android: **Archive → RACES**. Windows: **Open Navigation → Live → Archive**; select the Archive tab within the group.
2. In Search GP/circuit, enter `silverstone`, choose **2020s**, locate **2024 · R12 · British Grand Prix** and note the first visible row. If results all fit, use **ALL** and scroll the target to establish a distinct anchor. Dismiss the phone keyboard before opening. Archive uses decade, not year or persistent row selection.
3. Open it: expect **British Grand Prix**, **round 12**, **Silverstone Circuit**, **07 Jul 2024**. Activate **Circuit**: expect **Silverstone Circuit** and **WINNERS HERE**, with Lewis Hamilton present when history loads. These are historical data targets, not an assertion about current totals. If a settled race has no usable date, record whether **Circuit** silently does nothing; do not manufacture a race to force it.
4. Native Back twice: first to the same race and preferably the **Circuit** action; second to the prior Archive query, decade and visible origin row. Record actual focus and keyboard state. Smallest automated check: query unchanged and origin row already in view after asserting both pushes; record focus manually.

**Acceptance:** Given the filtered list with the target in view, when the fan opens the race and Circuit and backs out twice, then Back returns to the same race and then to the filtered list at its originating row.

**2026-12-31 result:** Both platforms retained the filters and row bounds. Windows needed a pointer to open the
focused race; Android's 1.3× rows clipped metadata. Both showed the wrong `first raced` label.
[Evidence and limits](../agent/findings.md#2026-12-31--navigation-journey-2-archive-to-silverstone).

Sources: [Archive row and push](../../src/F1App.App/Features/Archive/ArchivePage.cs#L485), [Circuit action and date guard](../../src/F1App.App/Features/Races/RaceDetailPage.cs#L198), [round/date fixture](../../tests/F1App.Telemetry.Tests/CircuitRecordTests.cs#L69).

## 3. Standings → driver and team careers

1. Prompt: **“Find the 2024 championship points, then look up a driver and a team.”** Android: **More → Records → Facts → Standings** (`more.facts`); check toolbar overflow. Windows: **Open Navigation → Records → Facts overflow → Standings**.
2. Set the Standings season picker to **2024** and verify that the settled state actually names 2024. Historically verified entries: **Max Verstappen, 437 points** and **McLaren, 666 points**. Try the driver row, then the team row; the destination should visibly name the subject. Do not load optional career results or non-finishes just to verify the push.
3. On both platforms check activate-by-touch/keyboard/screen reader and native Back for each openable row. Record 2024, origin row in view and return focus. A page that opens and then reports a provider error is a navigation pass but data failure.

**Code-confirmed baseline defect:** The [driver parser](../../src/F1App.Telemetry/Facts/JolpicaStandingsClient.cs#L81) drops `DriverId` from `StandingRow.SubjectId` although it reads the ID. [`SubjectId` defaults to empty](../../src/F1App.Domain/Standings.cs#L12) and the [tap and action hint require a nonempty ID](../../src/F1App.App/Features/Facts/StandingsPage.cs#L203). Constructor mapping supplies its ID. Expect the driver row to be inert at baseline even with published data. Smallest regression: assert real IDs (`max_verstappen`, `mclaren`) in the [existing adapter fixture](../../tests/F1App.Telemetry.Tests/StandingsTests.cs#L24) before adding the missing mapping. This restores route reachability, not necessarily keyboard or focus behavior.

**Correction, 2027-01-01:** The driver-ID defect above is historical. The adapter now supplies the ID and the
regression asserts it. Pointer/touch opened both named children and Back retained 2024 and both row anchors.
Windows focus returned to toolbar Back, McLaren showed `records since 0`, and keyboard/native speech remain
unverified. [Baseline device evidence](../agent/findings.md#2027-01-01--journey-3-2024-standings-to-careers).
The unverified year was removed and [rechecked on current Windows and Android](../agent/findings.md#2027-01-01--mclaren-team-year-and-backlog-audit).

**Acceptance:** Given published standings and available careers, when the fan opens each subject from 2024 standings, then each career matches the subject and Back restores 2024 and the originating row. Confirm both rows expose an actual action to assistive technology.

## 4. Season pit-stop leaders and FIA regulations

1. Prompt: **“Find the fastest pit stops across a season, then open an FIA Sporting Regulation.”** Follow the Facts entrances above. At each width/text setting classify **Standings, Pit stops, Regulations, Refresh** as directly visible, in overflow, clipped, or absent. The old 360 dp evidence covers only three actions. Push **Pit stops → Back → Regulations → Back** and assert destination-specific content and the actual parent.
2. Check the board's year, coverage and that rankings say **whole pit-lane time across races**, not stationary wheel-change time. Let an initial cold build finish or reach a bounded stop before changing years. 2026 has [historical device evidence](../deploy/ui-tests.md#L349); do not assert old counts. Distinguish the board from individual-race stops (Archive detail; 2024 Bahrain is a historical example) and Strategy's tyre stints. The season picker starts at 2011; missing pre-2011 coverage is not a defect.
3. On Regulations, note a published Sporting row's title, issue/date and position. Verify a visible and spoken external PDF cue. If authorized for the external handoff, activate the row, identify the handler and the matching FIA PDF URL, and distinguish handler launch from readable content. Record metadata, not copies of rule text. Return via Android Recents or Windows Alt+Tab, check the list position/focus, then use native Back to Facts. Browser Back does not count.

**Acceptance:** Given a fan at the tested width and text size, when they choose pit stops or an FIA rule, then each action is discoverable and operable, the board states its measurement and coverage (or explains why unavailable), and the FIA row signals the external handoff. Returning restores the rule list and Back restores Facts.

**2027-01-01, partial:** On Windows and Android at default text size, overflow opened both child pages and native
Back restored Facts. The Pit stops default showed no published 2027 races; Regulations displayed a published
Sporting issue and date. A populated board, the external handoff, narrow/large text and native speech remain open.
See [Ailoha captures](../agent/findings.md#2027-01-01--mclaren-team-year-and-backlog-audit).

Sources: [Facts toolbar](../../src/F1App.App/Features/Facts/FactsPage.cs#L17), [season status](../../src/F1App.App/Features/Facts/PitStopLeadersViewModel.cs#L44), [FIA launcher](../../src/F1App.App/Features/Facts/RegulationsPage.cs#L116).

## 5. Settings → Report a problem, without submission

1. Prompt: **“Change the theme, then report a problem.”** Android: **More → Elsewhere → Settings** (`more.settings`). Windows: **Open Navigation → Elsewhere → Settings**; use the Settings tab if the group opens News. Under **Appearance**, note the starting theme. Choose explicit Light/Dark opposite the actual palette and confirm a palette change, not just picker text. Note focus after the page is rebuilt. Leave Live feed, credentials/gateway and diagnostics untouched.
2. Return via Up to **More → Report a problem** (`more.report`) on Android; on Windows use **Elsewhere → Report a problem**, a sibling root. No Back at a native root is a valid observation, not a bug by itself. Do not use a flyout selection as Back proof.
3. Copy-test only on an already-provisioned disposable profile and clipboard with no crash history, with crash sending unconfigured or off. Require **“No crash recorded in the app log.”** and disabled/off attachment. If an excerpt or enabled attachment appears, do not inspect, capture, or copy it; stop that check. Use synthetic text only. **Do not activate Open on GitHub**, since it transfers report text in the URL even without submission. No induced crash or deletion of app data/logs.
4. Enter a synthetic draft in `report.title` and `report.details`. With the IME dismissed, activate `report.copy`: expect **“Report copied — paste it into a new issue.”** and the same page. Confirm the disposable clipboard holds details and environment, no crash section; Copy writes the body, not the title. Restore initial theme after recording return focus. Smallest automated addition: positive copy confirmation on the known clean profile; clipboard and actual Back remain separate checks.

**Acceptance:** Given no usable timing and no attachable crash, when the fan changes theme and copies a synthetic report, then the palette changes, the local draft contains no crash trace, no browser opens, and the platform's navigation affords a clear return.

Sources: [Settings picker](../../src/F1App.App/Features/Settings/SettingsPage.cs#L42), [report attachment and actions](../../src/F1App.App/Features/Report/ReportIssuePage.cs#L31), [Android smoke](../../tests/F1App.UITests.Android/SmokeTests.cs#L37), [Windows smoke](../../tests/F1App.UITests.Windows/SmokeTests.cs#L40).
