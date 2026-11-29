# UI tests (Windows, Appium WinCore)

`tests/F1App.UITests.Windows` holds three Appium smoke flows. **They run, and they have run**: 3/3 passing against a
Debug unpackaged build on 2026-11-29, in 592 ms.

The driver is Appium's **WinCore** driver (`appium-wincore-driver`), which automates Windows desktop apps through real UI
Automation from a server it spawns per session. It needs **no WinAppDriver** — no separate binary, no Developer Mode, no
`install-wad`, no `APPIUM_WAD_PATH`. Those were requirements of the deprecated `appium-windows-driver`, which proxied
Microsoft's archived WinAppDriver; an earlier version of this document presented them as unavoidable, which was wrong.

Why only three flows: what the screens *say* is covered by the unit and visual tests for free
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

## The three flows

| Test | Asserts |
| --- | --- |
| `TheAppStartsAndShowsAWindow` | a window exists with a title (`F1 Telemetry`) |
| `TheNavigationPaneOpensAndListsItsGroups` | the flyout opens and exposes `Live`, `Championship`, `Circuit`, `People`, `Media` |
| `ATapInThePaneReachesAPageWhoseContentIsExposed` | tapping `Pit wall` lands on a page whose timing grid exposes its `CARS` column header |

## What the automation tree actually looks like (measured, not assumed)

All of this came from dumping a live session's source, and each line cost a failed guess first:

* **`TogglePaneButton` is not exposed.** The pane toggle's accessible name is **`Open Navigation`**; that is what a test
  must click, and it disappears once the pane is open.
* **`AutomationId` set on a `ShellContent` does not reach the item.** Flyout destinations are WinUI
  `NavigationViewItem`s located by their `Name` (the title). Page controls are different: they *do* carry their
  `AutomationId` (that is how `report.title` is found).
* **A group lists only its first item until expanded**, and clicking the group's *name* navigates to that first item
  rather than expanding it. So `Media` → News, and `Settings` / `Report a problem` are not in the tree at that point.
* **The pane starts collapsed** and needs ~1 s to animate; the fixture sets a 5 s implicit wait.

## The bug this lane found before a person did

**`Report a problem` was unreachable on desktop.** The phone reaches it through `MorePage`, which is built from
`AppShell.Secondary`; the desktop flyout is hand-built in `AddDesktopFlyout()` and had never included it. The page
existed, was routed and was in DI, and nothing on a desktop could open it. Fixed by adding it to the `Media` group.

## Known limit, stated rather than hidden

The report form itself is **not** covered by a flow: its flyout entry sits behind an unexpanded group, and the group's
chevron is not surfaced as a separate element (see above). Options if it becomes worth automating: flatten the desktop
flyout, propagate per-item `AutomationId`s, or drive `windows: expand` against the group header. Until then the flow
stops at the pane — and the form is covered by the unit tests (URL building, path scrubbing) and by compiling.

## Why it is not in CI

Not because of WinAppDriver any more. **A hosted runner is not a live, unlocked desktop session**, and UI Automation needs
one. If that changes, run these flows against the published Windows artifact with the same commands, and keep the job
non-blocking until it has been green repeatedly.

---

# Android (working, Appium uiautomator2)

`tests/F1App.UITests.Android` holds three smoke flows and **passes 3/3** on an emulator. On a phone the destinations live
in the `More` list, whose rows carry `AutomationId`s — so this lane reaches the report form that the desktop flyout could
not.

## Setup

| Requirement | Measured here |
| --- | --- |
| SDK | `C:\Program Files (x86)\Android\android-sdk` — **`ANDROID_HOME` on this machine points at a path that does not exist**, so `appium` and `adb` must both be started with it overridden |
| Emulator | AVD `pixel_7_-_api_36_0`, Android 16, `sdk_gphone64_x86_64`, booted headless (`-no-window -gpu swiftshader_indirect`); ≈2.5 min to `sys.boot_completed` |
| Driver | `appium driver install uiautomator2` → 10.4.1. **Restart the Appium server afterwards**, or it answers *"Could not find a driver for automationName 'UiAutomator2'"* |
| App | `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install` |

```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
"$ANDROID_HOME/emulator/emulator" -avd pixel_7_-_api_36_0 -no-window -no-audio -gpu swiftshader_indirect &
appium &                                   # started AFTER the driver install
F1APP_UDID=emulator-5554 dotnet test tests/F1App.UITests.Android
```

## The trap that cost an hour: Fast Deployment

A Debug APK installed with a bare `adb install` **does not contain the managed assemblies** — the build pushes them into
the app's data directory. Installed that way, the app aborts before any MAUI code runs:

```
F monodroid: Abort at host.cc:452:4 … Runtime_initInternal
F DEBUG: Abort message: 'Failed to initialize CoreCLR. Error code: 80070002'
```

That looks exactly like a broken emulator, and it is not: `-t:Install` (or `apk` from a Release build) fixes it. The
session therefore uses `noReset: true` so the driver does not wipe what was deployed.

**An earlier version of this document concluded from that abort that the environment could not run any `net11.0-android`
app.** That conclusion was wrong — the cause was Fast Deployment, not the platform. Corrected here because it sent a
whole investigation down the wrong path.

## Locator facts (measured, not documented anywhere)

| What | How to find it | Note |
| --- | --- | --- |
| A bottom tab | `MobileBy.AccessibilityId("More")` | the tab's accessible name |
| A page control | `MobileBy.Id("com.companyname.f1mauiapp:id/report.title")` | a MAUI `AutomationId` surfaces as the **resource-id**, fully qualified — *not* as an accessibility id |
| A `More` row | `MobileBy.Id("…:id/more.report")` | the row `Grid` reports `clickable="false"` yet still responds to `Click()` |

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
about 9 s once the emulator is warm.
