# UI tests (Windows, Appium WinCore)

`tests/F1App.UITests.Windows` holds four Appium smoke flows and three interaction flows. The smoke flows **run, and
have run**: 4/4 passing against a Debug unpackaged build on 2026-12-20 (3/3 on 2026-11-29). The interaction flows were
added on 2026-12-25; both UI test projects build with 0 warnings, but the interaction flows were not executed on that
host because the Appium WinCore server was not running and the isolated unlocked desktop prerequisite was not met.

The driver is Appium's **WinCore** driver (`appium-wincore-driver`), which automates Windows desktop apps through real UI
Automation from a server it spawns per session. It needs **no WinAppDriver** — no separate binary, no Developer Mode, no
`install-wad`, no `APPIUM_WAD_PATH`. Those were requirements of the deprecated `appium-windows-driver`, which proxied
Microsoft's archived WinAppDriver; an earlier version of this document presented them as unavoidable, which was wrong.

Why only these flows: what the screens *say* is covered by the unit and visual tests for free
(`docs/research/2026-11-28-testing.md`). Only a real build can prove that a tap reaches the right page and that the
accessibility tree exposes what the tests assume.

## Prerequisites

| Requirement | Version measured here |
| --- | --- |
| Windows host with a **live, unlocked desktop session** | required — UI Automation cannot drive a locked or headless session |
| Node.js | `v26.13.1` (WinCore wants `^22.22.2`, `^24.15.0` or `>=26`) |
| Appium | **4.0.2** — WinCore 4.x pairs with Appium 4; Appium 3 needs WinCore 3.x |
| WinCore driver | **4.1.5** |
| Published app | unpackaged: `dotnet build … -p:WindowsPackageType=None` |

```bash
npm install -g appium@4
appium driver install wincore
appium driver list --installed        # wincore@4.1.5
```

## Run

```bash
# terminal 1
appium                                # listens on 127.0.0.1:4723

# terminal 2
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
F1APP_EXE="C:/projects/F1MauiApp/src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe" \
  dotnet test tests/F1App.UITests.Windows
```

`F1APP_EXE` is optional; without it the fixture uses the default build path.

## The smoke flows

| Test | Asserts |
| --- | --- |
| `TheAppStartsAndShowsAWindow` | a window exists with a title (`F1 Telemetry`) |
| `TheNavigationPaneOpensAndListsItsGroups` | the flyout opens and exposes `Live`, `Championship`, `Circuit`, `People`, `Media` |
| `ATapInThePaneReachesAPageWhoseContentIsExposed` | tapping `Pit wall` lands on a page whose timing grid exposes its `DRIVER` column header |
| `WeekendSessionOpensContextualResultsAndReplayLinks` | `Championship` → Weekend → `View session results` opens contextual Results and accepting replay exposes `results.replay.timing` |

## What the automation tree actually looks like (measured, not assumed)

All of this came from dumping a live session's source, and each line cost a failed guess first:

* **`TogglePaneButton` is not exposed.** The pane toggle's accessible name is **`Open Navigation`**; that is what a test
  must click, and it disappears once the pane is open.
* **`AutomationId` set on a `ShellContent` does not reach the item.** Flyout destinations are WinUI
  `NavigationViewItem`s located by their `Name` (the title). Page controls are different: they *do* carry their
  `AutomationId` (that is how `report.title` is found).
* **A group lists only its first item until expanded**, and clicking the group's *name* navigates to that first item
  rather than expanding it. So `Media` → News, and `Settings` / `Report a problem` are not in the tree at that point.
* **The pane starts collapsed** and needs ~1 s to animate; the fixture sets a 5 s implicit wait, while the interaction probe helpers lower it to zero during a lookup and restore it in `finally`.

## The bug this lane found before a person did

**`Report a problem` was unreachable on desktop.** The phone reaches it through `MorePage`, which is built from
`AppShell.Secondary`; the desktop flyout is hand-built in `AddDesktopFlyout()` and had never included it. The page
existed, was routed and was in DI, and nothing on a desktop could open it. Fixed by adding it to the `Media` group.

## Known limit, stated rather than hidden

The report form itself is **not** covered by a flow. Its flyout entry sits behind an unexpanded group; the 2026-12-25 interaction flows expand groups through WinCore's `windows: expand` command, so that group-expansion path exists, but no flow yet drives the report form. Its URL building and path scrubbing remain covered by unit tests, and it compiles.

## Windows interaction coverage (2026-12-25)

`tests/F1App.UITests.Windows/InteractionTests.cs` extends the same shared WinCore session with three interaction flows.
Each opens the flyout, expands its destination group with WinCore's `windows: expand` command (the first item of each
group is what the collapsed pane exposes), and then opens the destination by its visible name, preferring the pane's
list item when a page title shares that name; controls inside each screen are driven through stable `AutomationId`s
instead of labels or provider payloads. The Results picker uses WinCore's `windows: setFocus`, `windows: expand` and
`windows: keys` commands to move to the previous session, with the existing click and arrow-key input as fallback.

| Test | Before → after | Prerequisites / data |
| --- | --- | --- |
| `ReplayingASelectedSessionFromResultsMovesTheTimingBadgeToIt` | Results picker's default session replayed → `timing.session` names it → picker moves to the previous completed session → replay accepted (`results.replay.timing`) → `timing.session` names the new session, differs from before and is not `unavailable` | Live app/desktop + Appium + an OpenF1 weekend with **at least two completed sessions**. This flow is provider-dependent; no cached fixture path exists on the Results screen. |
| `SearchingTheArchiveEmptiesTheRaceListAndClearingItBringsItBack` | `archive.search` receives `zzqqxx` → `archive.empty.title` becomes non-empty → `Clear()` empties/hides it again | Live app/desktop + Appium. Reads the bundled F1DB seed, so assertions do not need network; the page's normal background sync may still attempt a fetch. |
| `TheArchiveSegmentSwapsTheListInNarrowLayout` | window resized to 700×760 → `archive.segment.races` selected shows `archive.races` and hides `archive.official-points` → `archive.segment.records` swaps them → `archive.segment.races` swaps back; window size restored in `finally` | Live app/desktop + Appium with W3C `setWindowRect`. On the default wide desktop layout the Archive intentionally shows races and the record book side by side and omits the RACES/RECORDS segment (`ArchivePage.BuildContent` wide branch), so this segment is only present in the narrow layout. `archive.official-points` belongs to the sibling normalised-points change in this working tree. |

Added test-only `AutomationId`s (no behaviour change): `results.session`, `results.replay`, `archive.segment.races`,
`archive.segment.records`, `archive.races`, `archive.empty.title`.

**Execution status 2026-12-25:** `dotnet build` for both UI test projects succeeded with 0 warnings / 0 errors, and
`dotnet format --verify-no-changes` passed for both. Windows interaction tests were **not run**: `127.0.0.1:4723/status`
was not reachable (Appium server not started), and the host's current owner desktop/app-data profile is not the
approved isolated desktop for native Windows UI evidence. Android UI tests were **not run**: `adb devices -l` listed no
device. These are blocked prerequisites, not passing results.

## Why it is not in CI

Not because of WinAppDriver any more. **A hosted runner is not a live, unlocked desktop session**, and UI Automation needs
one. If that changes, run these flows against the published Windows artifact with the same commands, and keep the job
non-blocking until it has been green repeatedly.

---

# Android (working, Appium uiautomator2)

`tests/F1App.UITests.Android` holds seven flows — three smoke, four interaction — and **passed 7/7** on an emulator
(~30 s; last recorded 2026-12-21). On a phone the destinations live in the `More` list, whose rows carry `AutomationId`s — so this lane reaches
the report form that the desktop flyout could not.

## Setup

| Requirement | Measured here |
| --- | --- |
| SDK | `C:\Program Files (x86)\Android\android-sdk` — **`ANDROID_HOME` on this machine points at a path that does not exist**, so `appium` and `adb` must both be started with it overridden |
| Emulator | AVD `pixel_7_-_api_36_0`, Android 16, `sdk_gphone64_x86_64`, booted headless (`-no-window -gpu swiftshader_indirect`); ≈2.5 min to `sys.boot_completed` |
| Driver | `appium driver install uiautomator2` → 10.4.1. **Restart the Appium server afterwards**, or it answers *"Could not find a driver for automationName 'UiAutomator2'"* |
| App | Standard `org.f1telemetry.companion` build; embed the managed assemblies when installing a Debug APK with `adb` |

```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
"$ANDROID_HOME/emulator/emulator" -avd pixel_7_-_api_36_0 -no-window -no-audio -gpu swiftshader_indirect &
# Wait for the target to boot and check its serial with adb devices.
export F1APP_UDID=emulator-5554
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -p:EmbedAssembliesIntoApk=true
adb -s "$F1APP_UDID" install -r src/F1App.App/bin/Debug/net11.0-android/org.f1telemetry.companion-Signed.apk
appium &                                   # started AFTER the driver install
dotnet test tests/F1App.UITests.Android
```

The fixture passes `F1APP_UDID` as `appium:udid`; `deviceName` is not a device selector. The separate
Debug `-p:FactsLoadingUiTest=true` build deliberately uses `org.f1telemetry.factsuitest` for isolated test data;
it is not the package expected by these Appium smoke and interaction flows.

## The trap that cost an hour: Fast Deployment

With Fast Deployment enabled, the Debug APK **does not contain the managed assemblies** — the build deploys them
separately. Installing that APK alone with `adb install` can abort before any MAUI code runs:

```
F monodroid: Abort at host.cc:452:4 … Runtime_initInternal
F DEBUG: Abort message: 'Failed to initialize CoreCLR. Error code: 80070002'
```

That looks exactly like a broken emulator, and it is not. Use an APK with embedded assemblies, as in the setup above.
The session uses `noReset: true` so the driver does not wipe the installed app's data.

**An earlier version of this document concluded from that abort that the environment could not run any `net11.0-android`
app.** That conclusion was wrong — the cause was Fast Deployment, not the platform. Corrected here because it sent a
whole investigation down the wrong path.

**And Fast Deployment has a second failure mode, which cost more than the first.** When the build pushes assemblies to
`/data/local/tmp/fastdeploy2/…` instead of the app's own directory, SELinux refuses to execute them:

```
avc: denied { execute } for path="/data/local/tmp/fastdeploy2/com.companyname.f1mauiapp/0/x86_64/System.Net.Requests.dll"
```

The app then starts, draws nothing (an empty `action_bar_root` with no text in the accessibility tree), and dies when the
startup watchdog fires: `ANR in com.companyname.f1mauiapp … Reason: failed to complete startup`. There is no managed
exception and no tombstone, so every usual signal says "the emulator is broken" — it is not. `EmbedAssembliesIntoApk`
did not take on an incremental build (the APK came out with no assembly store at all), so the reliable instruction is:

```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release    # embeds lib/x86_64/libassembly-store.so
adb -s "$F1APP_UDID" install -r src/F1App.App/bin/Release/net11.0-android/org.f1telemetry.companion-Signed.apk
```

Verify the APK actually carries `lib/<abi>/libassembly-store.so` before blaming anything else — 45 MB with a store, versus
a 153 MB APK with none is the signature of the broken case.

## Locator facts (measured, not documented anywhere)

| What | How to find it | Note |
| --- | --- | --- |
| A bottom tab | `MobileBy.AccessibilityId("More")` | the tab's accessible name |
| A page control | `MobileBy.Id("org.f1telemetry.companion:id/report.title")` | a MAUI `AutomationId` surfaces as the **resource-id**, fully qualified — *not* as an accessibility id |
| A `More` row | `MobileBy.Id("org.f1telemetry.companion:id/more.report")` | the row `Grid` reports `clickable="false"` yet still responds to `Click()` |
| A MAUI `Picker` | `MobileBy.ClassName("android.widget.EditText")` | its text is the selected item, its `hint` is the `Title`; the list it opens is `android:id/text1` rows |
| The timing tower's session | `MobileBy.Id("org.f1telemetry.companion:id/timing.session")` | the badge `AutomationId`; its `.Text` is the session label |
| A pushed page's back arrow | `MobileBy.AccessibilityId("Navigate up")` | **on a pushed page the tab bar is drawn but swallows taps** — pop first, then switch tabs |

**uiautomator waits for the window to be idle, and two screens never are.** The timing tower rewrites its status
line 30 times a second, and a focused `Entry` keeps a blinking cursor after the keyboard closes; on both, every query
stalled for its 10 s idle timeout and then failed *(`ERROR: could not get idle state`)*. The session therefore sets
`waitForIdleTimeout` to `0` — without it neither the tower nor a typed query can be read at all.

## The three interaction flows

These assert a **change**, not a presence: each reads a value, performs the tap or the typing, and requires a
different value afterwards, so a handler that is never wired fails the test. All three were checked by disabling the
interaction and watching them fail.

| Test | Before → after |
| --- | --- |
| `ReplayingASessionFromResultsMovesTheTimingTowerToIt` | the tower's badge names the session playing → names the session picked on Results and replayed (and is not the `no data ·` failure label) |
| `SearchingTheArchiveEmptiesTheRaceListAndClearingItBringsItBack` | no `No races match` → it appears for a query that matches nothing → clearing brings the list back |
| `TheArchiveSegmentSwapsTheListUnderneathIt` | the record book is absent under `RACES` → present under `RECORDS` → gone again |

**Compare is deliberately not covered, and cannot be.** Picking a car changes only its two Skia traces; the one text
the screen owns (`n cars · k samples · hh:mm:ss`) is refreshed from the replay, not from the pick, and the picker's
own selected text updates even when its `SelectedIndexChanged` handler is dead — an assertion there would pass on a
broken build. The traces stay covered by the offscreen visual tests.

The replay flow needs OpenF1 (the weekend timetable, then the 30 s window). The **Results classification is not
covered by a flow** because no session of the Qatar weekend publishes `positions` or `intervals` — measured
2026-11-29: `laps`, `stints`, `pit`, `drivers` answer 200, those two answer 404 — so the screen honestly says
*"timing unavailable: 404"* and its table stays empty on every session.

## The two bugs this lane found

Both were invisible to every other test and to a desktop build:

1. **`HapticFeedback.Perform` threw before navigation** — `PermissionException: You need to declare using the permission:
   android.permission.VIBRATE`. In `MorePage` it ran *before* `GoToAsync`, so **every row in the More list was dead on
   Android**; in `SeasonHubPage` it ran before the replay, so selecting a weekend failed and reported it as
   *"replay unavailable: PermissionException"*, pointing at the wrong cause. Fixed by routing both call sites through
   `Services.Feedback.Click()`, which swallows `PermissionException` and `FeatureNotSupportedException`: feedback is a
   courtesy, never a precondition. **`VIBRATE` is deliberately not requested** — a buzz is not worth a permission, so
   Android simply has no haptics.
2. The manifest declared `android.permission.INTERNET` **twice**. Removed.

## Not in CI

An emulator inside CI is slow and flaky for reasons unrelated to this code. Run it locally before a release; the flows take
about 30 s once the emulator is warm — a minute of that is the replay the first flow loads.

**Windows flows, run for the first time 2026-11-29:** all three passed once the harness was fixed — it hardcoded the
`win10-x64` runtime folder while an unpackaged build lands in `win-x64`, so the suite had always reported three failures
that were one wrong path. It probes both now and names what it looked for. 9 s for the three.

**One measured flake, 2026-11-29:** the first run straight after `adb install` failed one flow; the next three runs passed
6/6. The flow carrying the risk is `ReplayingASessionFromResultsMovesTheTimingTowerToIt`, which needs the app to have loaded
a replay from OpenF1 — a timetable read plus a 30-second session window — and right after an install it is still doing
that. So: **let the app finish its first load before running the suite**, and treat a failure in that flow on a cold
install as setup, not as a regression. It is deliberately not wrapped in a retry, because a retry would hide exactly the
thing this paragraph exists to say.

## Phone visual pass, 2026-11-29 (partial)

AVD `pixel_7_-_api_36_0`, **1080×2400 @ 420 dpi**, Android 16, Release build (`lib/x86_64/libassembly-store.so`
embedded — see the Fast Deployment note above; a debug install cannot run here). Screenshots in
`docs/deploy/phone-pass/`. System theme toggled with `cmd uimode night yes|no`.

| Screen | Captured | Verdict |
| --- | --- | --- |
| Season (light) | `10-season-light.jpg` | clean. App bar clear of the status bar; 5 tabs legible above the gesture pill; hero, NEXT RACE card and round rows all readable at this width. The year picker renders as a bare underlined field, which reads as a text input rather than a picker |
| Season (dark) | checked in the same pass, not retained as evidence | clean; the same picker note |
| Pit wall (dark) | `21-pitwall-dark.jpg` | layout holds at 1080 px — four stat cards across, FOCUS row, tower headers and the Timing/Focus/News/Media row. Captured while the replay was still loading, so the tower body is empty: **during that first load the tower shows headers and no rows and says nothing**, which a new reader can mistake for a bug |
| Archive, downloading | `31-archive-syncing.jpg` | rebuilt 2026-11-29 on request: the download used to announce itself as one monospace line at the very bottom of the screen, under the list, while the empty state said "no races match". It is now a bordered panel between the filters and the list — title, red progress bar, "5 of 70 seasons · 42 races so far" — and rows appear underneath as seasons arrive |
| Archive, fields | `40-archive-fields.jpg` | the search box and the decade filter were the platform's underlined Material fields sitting beside rounded panels — two designs in one row. They are now the app's own surfaces (`Surfaces.Field`), with the underline removed once, platform-side, in `Platforms/Android/FlatFields` |
| Archive, nothing matches | `33-archive-no-match.jpg` | a centred heading, a sentence saying what to try, and — when nothing has ever been downloaded — a "Download the archive" button, because that empty state is the only screen that can explain where the data comes from. Verified live with a filter that matches nothing during a download |
| Report (light) | `41-report-fields.jpg` | the attach switch shares a line with its heading instead of floating unlabelled under it, and both inputs sit in bordered surfaces with the footnote below them |
| More (light) | `14-more-light.jpg` | ten rows, every one reachable; no clipping |

**Measured, not eyeballed: colour contrast.** `LiveText #B3122A` on white = **4.97:1**, `TextSecondary #475569` on
`#F4F6F9` = **5.53:1**, dark `LiveText #FF5C5C` on `#15151E` = **5.99:1**, dark `TextSecondary` = **6.00:1**. All pass
AA for small text, so the light palette needed no change — the orange in the round rows looked marginal in a screenshot
and is not.

| Track | `52-track.jpg`, `60-track-headline.jpg` | **fixed here:** the headline "2026 season · 25 circuits · 2 not in the Jolpica calendar" was cut off at the screen edge mid-word, because a `Label` inside a `HorizontalStackLayout` gets its full desired width and never wraps. It sits in a `Grid` star column now and takes two lines. The Commons photograph, its attribution and the GPS outline render |
| Archive, records | `61-records-coverage.jpg` | **added here:** the podium and fastest-lap tables now say how much of the sport they cover — "classifications cover 1 of 77 seasons" — with a "Fill in the rest" action, because those tables are computed only from seasons someone has opened |
| Results, Strategy, Compare, Timing, Facts, News, Settings, Paddock | `50-`, `51-`, `53-` … `58-` in the same folder | **captured, not yet reviewed.** They are on disk for the next pass; no verdict is claimed for them |

**Defects found in the unreviewed set, already fixed:** `Facts` was captured mid-load and printed "**not loaded**" in its
monospace status strip — an internal sentinel reaching the reader, which it shared with six other view models, all now
silent until they have something to say. The `Facts` and `News` pull spinners were bound to `IsBusy`, so a load that ran by
itself span the pull animation; both are now driven by the pull alone, as the Archive already was.

**Still unverified:** keyboard insets beyond the report form, and a real finger flick on the 1 158-row archive (only
`input swipe` was used, which is not a finger).

**Timing note for whoever repeats this:** this emulator takes 20–30 s to show its first frame with a Release build, and
Android's startup watchdog fires at about that point — `ANR in com.companyname.f1mauiapp … Reason: failed to complete
startup`. Do not `am force-stop` a start that is still loading; wait, or the watchdog verdict is confused with the app's.

## The eight screens reviewed, and the P1s they held, 2026-11-29

A read-only review of `50-`, `51-`, `53-` … `58-` produced 17 findings. The six P1s are fixed and re-captured as
`70-results-fixed.jpg`, `71-strategy-fixed.jpg`, `72-compare-fixed.jpg`, `73-settings-fixed.jpg`.

| Finding | What was wrong | Fix | Verified |
| --- | --- | --- | --- |
| **The reviewer's #4 — my own regression** | Five pickers rendered as loose body text: `FlatFields` nulls the platform view's background drawable, which is the same drawable MAUI paints `BackgroundColor` with. Results, Strategy, Compare (×2) and Settings lost their field entirely | each wrapped in `Surfaces.Field`, the helper already used by Archive and Report, with `BackgroundColor = Transparent` inside | screenshots 70-73 |
| Results showed `404: Not Found` | the provider's status code and reason phrase, verbatim, in the sentence slot where an explanation belongs | a 404 now reads "no classification published for this session yet"; anything else "results unavailable right now: …" | 70 |
| Results had no empty state | a column header over zero rows, which reads as a broken table | an `EmptyView` that says what is missing and what to do | 70 |
| Strategy: HARD stints at **1.15:1** | `#E5E7EB` on the near-white page: three consecutive HARD stints looked like an empty row, and a raw hex contradicted the token rule | `Palette.TyreHard` / `TyreUnknown` per theme, the darkest shades that still read as white and grey | 71 — BEA's four HARD stints are countable |
| Strategy: a fixed **5 dp per lap** | 42 % of the column used on a 31-lap session, and any race over ~67 laps pushed its last stints past the clip | one lap = strip column ÷ the longest row's lap count, fed from `OnSizeAllocated` | 71 — 31 laps fill the width |
| Compare: axis type at **10 device pixels** | ~3.8 dp, a third of the 12 pt floor, the smallest text on any screen | `CompareRenderer` takes the size from its caller, which multiplies the caption size by the display density (the library renders without a device, ADR-029) | 72 |
| Compare: the axis had its ends in opposite corners | origin top-left, end below the bottom-right | both on one baseline under the plot | 72 |

### The finding that is now closed: Compare's blank plot

The chart drew its grid and no traces. The renderer is covered by a golden test and draws, and the page invalidates the
surface on every trace rebuild, so the suspicion fell on the data. The screen now **states** the condition instead of
drawing an empty grid — "this replay window carries no speed samples" — which is the renderer's own contract ("an axis
with no data reads as a failed load"). That message is what the emulator shows, so the traces really are flat.

**Settled 2026-11-29** (`docs/research/2026-11-29-compare-speed.md`, measurement and verdict): the provider does carry
speed for that window — 2 288 `car_data` rows, 0 null speeds, 0–312 kph, every location row paired. The plot is flat
because the two cars the screen picks by default, car 1 (Norris) and car 3 (Verstappen), are `speed 0 / gear 0 / rpm 0`
for all 104 samples of it: they were in the garage. Nineteen of the twenty-two cars move in the same window. So the
loader is right and the sentence is wrong — the fix (default the pickers to cars that move, and name the two cars when a
trace is flat rather than blaming the window) is in `CompareViewModel`/`ComparePage` and is **not applied yet**.

## Second review round: the P2s, and the Compare question settled, 2026-11-29

| Finding | Resolution | Evidence |
| --- | --- | --- |
| **Compare drew an empty plot** | **Settled, and it was not the renderer, the page or the loader.** The provider returns 360 206 `car_data` rows for that session with **zero null speeds**; inside the 30 s window 2 288 car rows and 2 420 location rows pair 2 420/2 420. Cars **1 (NOR)** and **3 (VER)** are `speed 0 / gear 0` for all 104 samples — parked — and the pickers defaulted to the first two entries of a list sorted by car number, i.e. exactly those two. 19 of the other 20 cars move, up to 312 kph | the defaults now follow the **speed span**, so the opening view is the most interesting comparison rather than a coincidence of numbering; the empty message names which case it is ("both picked cars are stationary in this window") instead of blaming the window. `75-compare-traces.jpg` shows ALB vs LEC with two real traces |
| News and Paddock list rows were cards | flat `Surfaces.Row`s, as the app's own rule says; Paddock's dossier stays a card, its photo frame now uses `Tokens.RadiusCard` | `81-news-rows.jpg`, `83-paddock-rows.jpg` |
| Paddock's F1 media credit at 9 pt, roster at 10 pt | `Tokens.FontCaption`. The remaining **59 sub-floor sites** across PitWall (24), `F1Components` (8), SeasonHub (7), RaceDetail (6), Facts (9) and Paddock (5) are mapped in the review and left for a pass of their own | `83-paddock-rows.jpg` |
| Timing's brake indicator: colour-only, in an unlabelled column | a `BRK` **text** marker in a `BRK` column, coloured with the palette's text-legible red — presence of text is the signal, colour only styles it | `84-timing-brk.jpg` |
| Timing: two-digit positions collided with the 3 dp team rule | position moved to its own cell beside the rule, and header/rows now build from one width-and-caption pair so they cannot drift | `84-timing-brk.jpg` |
| Timing's closing line was ingest counters | removed from the screen; the store still counts for diagnostics | `84-timing-brk.jpg` |
| Two contradictory race-control flags shown as current | the tower asks for one message, and the service ranks flags first then newest | `84-timing-brk.jpg` shows one flag |
| Settings printed `not tested`, and its live-feed switch had no label | the sentinel is silent until there is something to say; the switch has a visible label in a star/auto row | `82-settings-switch.jpg` |

**Note for whoever touches a timing table next: there are two of them.** `Features/TimingTower/*` is the *Timing*
destination (`# DRIVER SPEED GEAR DRS THR BRK`); `PitWallPage` builds its own tower (`POS DRIVER GAP INT TIRE SECT KM/H G`)
with its own row template. They are deliberately different tables, not duplicates of one, but a fix to "the tower" means
deciding which one is meant — the brake and position findings were both about the Timing destination.

## Type floor sweep, 2026-11-29

The review mapped **59 sub-floor sites**; the three Paddock ones were fixed first, and this pass cleared the rest:

| File set | Sites | Note |
| --- | --- | --- |
| `Features/PitWall/PitWallPage.cs` | 24 | tower captions, tyre glyph and age, conditions, focus row, news and media headers, section buttons |
| `Theme/F1Components.cs` | 8 | including all three `F1MediaCredit` lines at 9 pt — the **shared** component, so the credit is now 12 pt everywhere it is drawn |
| `Features/Season/SeasonHubPage.cs` | 7 | subhead, NEXT RACE, hero detail, round code/circuit/when/state |
| `Features/Races/RaceDetailPage.cs` | 6 | including the 9 pt "conditions: OpenF1" attribution |
| `Features/Facts/*` | 9 | CircuitRecord 3, DriverCareer 3, TeamCareer 2, Standings 1 |
| `Features/Paddock/PaddockPage.cs` | 3 | the dossier lines the first pass left |

Nothing shrank to compensate. The one real risk was the Pit wall's fixed columns, so they were measured at 12 pt in the
platform mono face (7.2 dp per character) before the change: `DRIVER` 43 in 54, `KM/H` 29 in 40, a seven-character gap 50
in 58, tyre age 22 in the 25 dp left beside the badge. `91-pitwall-12pt.jpg` and `90-season-12pt.jpg` confirm it on the
device.

**Also cleared:** `THR` on the Timing tower was the last colour-only signal — a coloured bar with no text, so a
colour-blind reader got nothing and nobody could tell it from the DRS bar. It is now a text cell (`85%`, `—` before the
first sample) under its existing caption, styled but not carried by colour. The only colour-only mark left is the team
rule, which is identity rather than information.

**And the last picker outside a surface:** the Season hub's year picker still rendered as loose text, because `FlatFields`
removes the platform's underline and the fill with it. `92-season-picker.jpg`. Every picker in the app now sits in
`Surfaces.Field`.

## §G's blocker, removed 2026-11-29

`BlacktopSession` now carries the provider's `endTime`, and `TimetableComposer` **refuses a round it cannot place in time**
rather than inventing `Start == End` — `HttpFailure(502, "Blacktop published no session window for …")`, with the reason
(that `WeekendPhaseCalculator` reads `now >= End` as finished) stated at the enforcement point. The old
`DateTimeOffset.MinValue` start fallback was the same defect in one line and is gone. Four new assertions, 279 telemetry
tests. The page-side wiring that remains is a checklist in `docs/research/2026-11-29-gateway-wiring.md`: four loader call
sites, the replay-disabled line, rendering the 502 reason, token storage, and the same `endTime ?? startTime` habit in
`tools/blacktop-proxy/src/index.js:248`.

## Closing §S.1 — the last two items an image cannot answer, 2026-11-29

**Keyboard insets** (`93-keyboard-open.jpg`): the Archive search focused with "silverstone" typed. The field and its
query stay visible, the list filters live above the keyboard, no row is pushed under it, and the tab bar gives way
entirely rather than being half-covered. Nothing to fix.

**A real fling on the long list** (`94-fling.jpg`, `95-after-fling.jpg`): a fast 80 ms swipe through 61 filtered races
landed on the last row ("61 of 1159 races") with every row rendered — no blank placeholders, no half-drawn cells. The
earlier passes only ever used `input swipe`, which is not a finger; this is the nearest an emulator gets, and it holds.

**What is still not answered, and needs a person:** TalkBack order and announcements — including whether the Settings
switch is reachable at all (see `docs/agent/findings.md`: it exposes no `checkable` node), and whether the Strategy
strip's per-block descriptions double-announce against its row description.

## §E pit-stop board on the device, 2026-11-29

`96-facts-toolbar.jpg` — Facts moved Standings / Pit stops / Regulations into the toolbar overflow and kept Refresh as the primary action (updated 2026-12-19).
`97-pit-loading.jpg` — a cold board reading "race 19 of 23", with no empty card beside it (a card saying "nothing to
rank" while the season is still being read is a claim about data that has not arrived).
`98-pit-leaders.jpg` — 2026: "quickest 20 of 901 timed stops over 23 races", Dutch Grand Prix 12.1 s first, Azerbaijan's
five 15.1 s stops on lap 36. The status line states the two things a reader would otherwise assume wrongly: the time is
the **whole pit-lane stop** and the series begins in **2011**.

Two defects the device found that the unit tests could not: the page built its layout once and never rebuilt after the
load, so the board stayed empty beside a status line saying the season had been read; and the first status sentence ran
past the right edge and was truncated mid-word, so it was shortened rather than wrapped.

## UX pass: the shells agree, and the five tabs explain themselves, 2026-11-29

`101-more-grouped.jpg` — `More` is grouped THIS RACE / THE LAP / RECORDS / ELSEWHERE, from the same list the desktop
sidebar draws, under one sentence saying what the screen is.

The five tabs, each captured with its new intro line: `102-tab-season.jpg` (the calendar, and where a round's weekend
and the field live), `103-tab-pitwall.jpg` (the replayed session at a glance, and where Timing and Results fit),
`104-tab-archive.jpg` (races plus the record book, and what opening a race gives), `105-tab-paddock.jpg` (the grid, and
where careers and teams open), and `More` above.

**One placement defect the device caught:** Paddock's intro went *inside* the dossier card, below the media credit, so
it read as a caption of the artwork. It is above the card now, directly under the page title — the same mistake shape as
the Season picker: a line added to the right control and the wrong parent.

## Theme switch, reproduced and fixed, 2026-11-29

Reproduction: force the app to Dark, set the emulator's system theme to Light, then pick "Follow system" — a switch
that must resolve to a different theme. Light↔Dark never failed, which is why the crash looked device-specific.

**The cause was not the theme code.** The process died with `IllegalStateException: The specified child already has a
parent` from `BorderHandler.UpdateContent`: the Season hub kept its hero `Image` in a field and put it inside a fresh
`Border` on every rebuild without detaching it. A theme change rebuilds every loaded page, so if Season had been visited
the rebuild threw, the throw surfaced through the binding, and Android killed the process. Fixed with the same
`Surfaces.Detach` rule every other page follows.

`107-theme-light.jpg`, `108-season-after-theme.jpg` — three consecutive switches with the OS theme opposite, no crash,
same pid, app returns in the new theme and Season renders.

## Regulations reading list on the device, 2026-11-29

`109-regulations.jpg` — the FIA library as a reading list: **221 documents, 2018–2027**, grouped by season, each row the
FIA's own title, section, issue and date, and a tap opens the PDF at fia.com. The screen says in its own intro that the
app shows no regulation text, which is the licence position, not a missing feature.

## The reported "404s and no race image", measured and fixed, 2026-11-30

The full pass is `docs/research/2026-11-29-images-and-404s.md`: 28 screens and provider URLs measured one by one, and
**no URL the app can build returns 404** — all 25 driver cutouts, 11 cars, 22 circuit cards, the OpenF1 images and the
headshots answer 200. Four real defects came out of it instead:

| Report | Actual cause | Fix |
| --- | --- | --- |
| No race image | `F1MediaCatalog` had no `Abu Dhabi Grand Prix` and no `abu-dhabi` slug — the very next race — because a comment said its card 404s. Measured: **200, 57 424 B** (Barcelona too, 90 874 B) | catalogue entries added; the test that asserted its absence corrected with the measurement |
| `strategy unavailable: 404: Not Found` | the app asked OpenF1 for stints of **Abu Dhabi Practice 1**, a session four days away. The provider says `404 {"detail":"No results found."}`; Results translated that, Strategy printed it | same sentence Results uses: "no stint data published for this session yet" |
| Standings looked broken (empty tables, footer said "25 drivers") | the rows loaded and the page never rebuilt after the async load — the same bug that was fixed on Pit stops the day before | rebuild after load |
| Pit wall hero missing | it asks the catalogue with a **circuit short name** ("Lusail") against a dictionary keyed by **Grand Prix names** | **not fixed** — recorded below |

Evidence: `110-season-hero-fixed.jpg` (a real Yas Marina photo on the next-race card), `111-strategy-nodata.jpg`,
`112-standings-rows.jpg` (Antonelli 427, Verstappen 316, 25 drivers · 11 teams).

**Still open, deliberately:** the Pit wall passes `mostRecent.Circuit.Name` as a meeting name, so its hero can never
match. Fixing it changes the header text a reader sees ("Lusail 2026 · Race"), which is a product decision rather than a
bug fix, so it is recorded instead of guessed — the Season hero, which is the one the report named, is fixed.

