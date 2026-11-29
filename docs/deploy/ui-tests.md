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

# Android (attempted, blocked by the environment)

The Android lane was attempted on 2026-11-29 and **could not be established**, for a reason that is not about this
repository's code. Recorded in full so the next person does not repeat the work.

## What was set up successfully

| Step | Result |
| --- | --- |
| SDK | `C:\Program Files (x86)\Android\android-sdk` — note the `ANDROID_HOME` env var on this machine points at a path that **does not exist** (`…\AppData\Local\Android\Sdk`), so both `appium` and `adb` must be started with `ANDROID_HOME` overridden |
| Emulator | AVD `pixel_7_-_api_36_0` boots headless (`-no-window -gpu swiftshader_indirect`), Android **16**, `sdk_gphone64_x86_64` |
| Driver | `appium driver install uiautomator2` → **10.4.1**; the Appium server must be **restarted** afterwards or it answers `Could not find a driver for automationName 'UiAutomator2'` |
| Session | `UiAutomator2` session created against `com.companyname.f1mauiapp` / `crc6423ba25389b48a36e.MainActivity` (≈54 s cold) |
| APK | `com.companyname.f1mauiapp-Signed.apk` installs and launches |

## What blocks it

**`F1App` crashes at startup on Android.** Logcat, verbatim:

```
E AndroidRuntime: android.runtime.JavaProxyThrowable: [System.InvalidOperationException]: shellitem_coordinator not found
E AndroidRuntime:   at Microsoft.Maui.Controls.Handlers.ShellItemWrapperFragment.OnCreateView(ShellItemWrapperFragment.Android.cs:52)
```

Investigated, with one variable changed per build:

| Change | Result |
| --- | --- |
| Five bottom tabs (as shipped) | crashes |
| **One** tab only | crashes — so not the number of tabs |
| Flyout instead of `TabBar` on phones | crashes — so not the shell *shape* |
| `Microsoft.Maui.Controls` pinned 11.0.10 → **11.0.0** (the installed workload set's version) | crashes — so not the pin-vs-workload split |

`App.CreateWindow` sets no `MainPage` and returns a single shell, so there is no double-attach.

**The decisive test:** a stock `dotnet new maui` template app, built for `net11.0-android` on this machine, **also fails to
start** on this emulator — before any MAUI code runs:

```
F monodroid: Abort at host.cc:452:4 … Runtime_initInternal
F DEBUG: Abort message: 'Failed to initialize CoreCLR. Error code: 80070002'
```

So this emulator/ABI/SDK combination cannot run a `net11.0-android` MAUI app at all. Neither observation is trustworthy
evidence about this repository: the Shell exception cannot be attributed to the app while the runtime under it is
failing for a template.

## What to try next

1. **A physical device**, or an **arm64** system image, or an emulator on **API 35** — the stock template must start first;
   until it does, nothing else is measurable.
2. Then re-run the Shell question. If `shellitem_coordinator not found` persists on a working runtime, it is a real
   framework defect in the .NET 11 handler-based Android Shell (`ShellHandler`/`ShellItemHandler` replaced the legacy
   renderers in MAUI 11; `dotnet/maui` had follow-ups landing through October 2026, and the newest published
   `Microsoft.Maui.Controls` is 11.0.10, so no fixed package exists to move to).
3. Only then add `tests/F1App.UITests.Android`. The flows can mirror the Windows ones, and on a phone the `More` list
   already carries `more.<route>` ids on its rows — so the report form, which the desktop flyout could not reach, *is*
   scriptable there.

## What this means for the shipped APK

`release-alpha.yml` has been publishing an Android APK whose behaviour on a device is **unverified**. It compiles, the
package installs, and the process starts — then crashes before drawing. Do not present the Android artifact as working
until step 1 above passes.
