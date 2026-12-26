# Spec: Windows UI interaction coverage

Status: implemented; Android UI suite 7/7 passed 2026-12-25; Windows Appium/WinCore suite **7/7 passed** 2026-12-25 with isolated temp app data
Owner: human
Created: 2026-12-19

## Problem

Android's Appium lane covers Results replay selection, Archive search/segment interaction and
contextual navigation. The Windows Appium/WinCore lane has only smoke coverage and the contextual
Weekend flow; it does not exercise renderer/selection interactions comparably. Source:
[`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Add Windows interaction tests for the selection/search/replay surfaces already covered on
  Android, using the existing WinCore Appium lane.
- Keep tests deterministic and independent of live provider data where possible.
- Do not change app behaviour just to make a test easier.

## Non-Goals

- No new UI framework, driver or package.
- No live-provider requirement or network-dependent assertions.
- No duplicate of Android's exact test structure where Windows controls differ.

## Before implementation

`tests/F1App.UITests.Windows/SmokeTests.cs` has app start, navigation-pane listing, page-content
and contextual Weekend→Results→replay-link coverage. Android has additional interaction tests for
Results replay selection, Archive search clearing and Archive segment swapping. The Windows lane
does not cover those interactions.

## Desired Behavior

Extend `tests/F1App.UITests.Windows` with focused tests that drive the real desktop UI through the
existing `AppiumSession`/WinCore setup for the same high-value interactions, using stable
AutomationIds and published/cached or isolated fixture data. Reuse the existing setup/teardown
pattern. Record which checks require a live app/desktop and which are deterministic.

## Acceptance Criteria

- [x] Windows tests cover at least Results replay selection and Archive search/segment
  interactions, or record a concrete platform control limitation for any omitted interaction.
- [x] Tests use existing `AutomationId`s and do not rely on text that changes with localisation or
  provider payloads. (Six test-only AutomationIds added where none existed.)
- [x] No test depends on a real external provider when a cached/fixture path can prove the same UI
  interaction; blocked environment is reported, not counted as pass. (Archive uses the bundled F1DB seed;
  Results replay has no cached fixture path and is documented as provider-dependent.)
- [x] Full Windows UI suite passes on the available desktop session, and Android stays green.
  (Android `F1App.UITests.Android` ran 2026-12-25 on `emulator-5554` with Appium 4.0.2 and `F1APP_UDID=emulator-5554`:
  first run 6 passed / 1 failed — `WeekendSessionOpensContextualResultsAndReplayLinks` failed after the app log
  recorded `Session 11429 was rate limited.` — and reruns passed 7/7, including after the honest UA fix. Windows
  Appium WinCore ran 2026-12-25 against the Debug exe with `F1APP_DATA_DIR` temp isolation: **7/7 passed in 29 s**
  after fixing the test helper to use the flyout group + destination tab strip and the first replayable session, and
  adding the desktop tab `Title`. Owner app-data snapshots stayed byte-for-byte unchanged after debug Ailoha file
  logging was disabled under the override; the pre-guard first launch appended 482 bytes to the owner Ailoha log
  (documented in findings).)
- [x] `tests/F1App.UITests.Windows` and `tests/F1App.UITests.Android` build without warnings.

## Edge Cases

- Flyout groups whose chevrons are not exposed by WinCore; use visible controls or document the
  limitation.
- Window focus/unlocked desktop prerequisites; missing `F1APP_EXE` or Appium server is a blocked
  setup, not a failed product assertion.
- Different UI state after a previous test; reset app state or isolate the test.

## Suggested Approach

Start by sharing the existing Android interaction scenario names and selectors, then implement only
what WinCore can drive. Add a small helper only if it removes repeated navigation; no new test
infrastructure. Keep the existing contextual test and its `4/4` suite behavior intact.

## Testing Plan

```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
F1APP_EXE=<built F1App.App.exe> dotnet test tests/F1App.UITests.Windows/F1App.UITests.Windows.csproj --no-restore
dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --no-restore
dotnet format tests/F1App.UITests.Windows/F1App.UITests.Windows.csproj --verify-no-changes
```

Record exact test counts and any unavailable Appium/desktop prerequisite in `docs/agent/findings.md`.

Implementation note (2026-12-25): `tests/F1App.UITests.Windows/InteractionTests.cs` adds the three flows above.
Wide Archive intentionally omits the segment, so the segment flow resizes the window to the narrow layout and
restores it in `finally`; the search flow asserts the empty state appears for a no-match query and clears it.
The review's selector-safety fixes are included (null-session `Dispose`, safe `Value`/`Name` reads, RACES reset
in `finally`, and a visible `archive.races` CollectionView marker). Android execution 2026-12-25: built Debug
APK with `-p:EmbedAssembliesIntoApk=true -t:Install`, forwarded `tcp:9233`, and ran
`F1APP_UDID=emulator-5554 dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --logger "console;verbosity=normal"`:
first run 6 passed / 1 failed (OpenF1 429 on session 11429); rerun passed 7/7 in 97 s. Evidence logs:
`%TEMP%/f1-android-evidence/uitests-first.log` and `uitests-rerun.log`. The [isolated Windows rerun](../docs/agent/findings.md#2026-12-25--unblock-wave-2-isolated-windows-lane-android-loadingnavigation-both-ui-suites-green) passed 7/7 (`uitests-windows-run3.log`).

## Documentation Updates

Update `docs/deploy/ui-tests.md` and `docs/agent/tasks.md` with the new coverage and any platform
limitation.

## Risks / Open Questions

- The WinCore driver may not expose some controls; document that limitation rather than weakening
  an assertion into a false pass.
- UI tests are opt-in and require a desktop/Appium environment; Nightmanager must not claim them
  passed when the prerequisite is absent.
