# UI tests (Windows, opt-in)

`tests/F1App.UITests.Windows` holds three Appium smoke flows. It is **not in CI** and **has never run**: it compiles,
and no Appium session has been established against a real build. Everything below is the prerequisite list for making it
run, written from the documented setup rather than from a successful run here.

Why so narrow: what the screens *say* is already covered by ~270 unit tests and the offscreen golden images in
`tests/F1App.Visuals.Tests`. Only a real build can prove that a tap reaches the right page and that the accessibility tree
exposes what the tests assume. See `docs/research/2026-11-28-testing.md` for the full comparison.

## Prerequisites

Appium is Microsoft's documented route for MAUI UI testing
([learn.microsoft.com](https://learn.microsoft.com/dotnet/maui/deployment/ui-testing?view=net-maui-10.0)). On Windows it
needs all of:

1. **Node.js + Appium + the windows driver**

   ```bash
   npm install -g appium
   appium driver install windows
   appium driver list          # windows should be installed
   ```

2. **WinAppDriver 1.2.1** — specifically that version. This is the part to be wary of: Microsoft's WinUI testing page
   states WinAppDriver is "no longer under active development", while the MAUI page still lists it as a prerequisite for
   the successor driver. The lane depends on an archived component.
3. **A published app to automate** — unpackaged, because there is no MSIX/certificate here:

   ```bash
   dotnet publish src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
   ```

   Point `F1APP_EXE` at `F1App.App.exe`, or leave it unset and the test fixture uses the default build path.

## Run

```bash
appium                        # terminal 1, leave it running on 127.0.0.1:4723
dotnet test tests/F1App.UITests.Windows     # terminal 2
```

## What the flows assert

| Test | Element (`AutomationId`) | Assertion |
| --- | --- | --- |
| `TheAppStartsAndShowsAWindow` | — | a window exists with a title |
| `TheMoreListExposesTheReportRow` | `more.report` | the row is displayed — the same id in the More list and the desktop flyout |
| `TheReportFormTakesATitleAndOffersTheTwoActions` | `report.title`, `report.open`, `report.copy` | a title can be typed and both actions are present |

On Windows an `AutomationId` is reached through `MobileBy.AccessibilityId`, not `MobileBy.Id` — the selector lives in one
helper so that difference is stated once.

## Adding a flow

1. Give the element an `AutomationId` (a stable, dotted name: `report.open`, `more.report`). An element without one
   cannot be found reliably, and XPath is the slow fallback.
2. Add the test to `SmokeTests`. Keep it about navigation and presence; assert content in the unit or visual tests.
3. Prefer a new `AutomationId` over reusing a visible label: labels are translated and reworded, ids are not.

## If you later want this in CI

Do not start with it. An Android emulator or a Windows session on a hosted runner is slow and flaky for reasons unrelated
to the code, and the dependency in step 2 is archived. If it is still worth it: run the Android lane with
`reactivecircus/android-emulator-runner` against the released APK, keep the suite to these three flows, and mark the job
non-blocking until it has been green ten times in a row.
