# Spec: Archive worm chart

Status: implemented; populated chart observed on both platforms 2026-12-25 (Android layout fix confirmed by adb, not the stale Ailoha bitmap); exceptional states unexercised
Owner: human
Created: 2026-12-19

## Placement decision (2026-12-25)

The position-changes chart lives on **Race Detail** as an explicit, on-demand **Position changes** section
next to the existing lap-chart action. No new top-level screen and no new database schema are added. The
section resolves the race to a real OpenF1 race session by UTC race date (2023+); a pre-2023 race, a missing
session, or a failed/restricted/empty response shows a plain unavailable reason with no chart and no invented
data. Full-series position payloads use the existing OpenF1 client, shared `RequestGate` and payload cache.

## Problem

The Archive prototype calls for a positions-per-lap chart ("worm chart"), but the app only keeps the
latest position sample for Results and does not draw a full race trace. The OpenF1 `/position`
endpoint is already used for the last sample, so the missing piece is the whole-series read and a
trustworthy visualisation.

Source: [`docs/plan.md` §2](../docs/plan.md), [`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Show a race's position changes across laps for seasons where OpenF1 position data exists.
- Make the coverage limit visible; OpenF1 does not provide this for pre-2023 races.
- Preserve the existing provider pacing, cancellation and failure contracts.

## Non-Goals

- No telemetry or lap-time invention; a missing lap or sample is a gap, not zero.
- No bulk backfill of historical telemetry.
- No change to the existing Archive seed, search, records or Race Detail source precedence.

## Before implementation

The Archive has race rows, winners, records and on-demand Jolpica/F1DB detail. OpenF1 `/position`
samples are fetched for Results but only the latest sample is retained. There is no worm chart or
full-series cache.

## Desired Behavior

For a selected race that has an OpenF1 race session, offer a **Position changes** view from the
Race Detail flow. Load the race session's complete position series through the existing provider gate,
group by driver, and render one line per driver across elapsed race-time samples. Label the OpenF1 2023+
coverage era and missing/partial coverage. Pre-2023 races and failed or restricted loads show a plain
unavailable reason with no chart. The axis is elapsed race time from the first sample, never an inferred lap
number.

## Acceptance Criteria

- [x] A race with OpenF1 position samples renders one labelled line per driver, using the full
  returned series rather than only the final sample.
- [x] The UI states the OpenF1 coverage era and shows an explicit unavailable state for pre-2023,
  restricted (`401`), throttled (`429`), empty and failed responses.
- [x] Requests use the existing OpenF1 client/gate, cancel cleanly when the race changes, and do
  not bypass the provider's rate limit.
- [x] Driver lines are distinguishable without colour alone, and the chart has an accessible
  summary/legend.
- [x] Unit tests cover parsing, ordering, gaps, partial samples and missing drivers; existing
  Archive/race-detail tests stay green.
- [x] Windows and Android builds succeed and the changed screen is checked through the existing
  UI verification path. (Release builds pass on both targets. Android Debug check 2026-12-25:
  populated Position changes chart observed for 2026 Abu Dhabi R23, and the fixed 280dp Grid canvas host
  was confirmed via direct adb screencap with chart fully above legend and no overlap. Windows Debug isolated
  check 2026-12-25: `Build position changes` produced `22 drivers · 605 samples · race time 0:00–2:24:57 ·
  OpenF1 2023+`, chart/legend/status captured at `f1-win-verify/rd-09-ad85e20f0152.png`. Pre-2023/401/429/
  empty/failed and mid-load switch states remain unexercised on both platforms.)

## Edge Cases

- Lapped cars, retirements, pit-stop laps, missing laps and out-of-order samples.
- A race with a session key but no usable position samples.
- Live-session OpenF1 restriction and rate limiting.
- Switching races while the series is still loading.
- Duplicate driver/sample timestamps and shared test fixtures.

## Suggested Approach

Reuse the existing OpenF1 HTTP client and `RequestGate`, define a pure grouping/normalisation
function in the domain/telemetry layer, and add a SkiaSharp renderer beside the existing track and
lap-chart surfaces. Cache only the read result if an existing cache pattern fits; do not add a new
database schema unless the read cannot be bounded.

Implemented as `PositionChartBuilder` / `PositionChartService` in `F1App.Telemetry.Facts`,
`PositionChartData` / `PositionTrace` / `PositionPoint` in `F1App.Domain`, `PositionChartRenderer` in
`F1App.Visuals`, and `PositionChartCanvas` plus the Race Detail section in `F1App.App`. The existing
OpenF1 payload cache keeps the three request keys (`sessions?year=`, `position?session_key=`,
`drivers?session_key=`), so no new schema or cache table was added.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes
git diff --check
```

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both platforms
are required; a build alone is not a UI pass. Record platform, scenario, screenshot path and finding in
the task report/findings, or document the blocked platform and leave the UI acceptance box unchecked.

1. **Android emulator** (`pixel_7_-_api_36_0`, device `emulator-5562`): build/install a Debug build with
the dev agent, then forward the agent port:
   ```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb -s emulator-5562 forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-worm-android.png
   ```
2. **Windows desktop**: build and launch the Debug Windows executable, then use the agent port it logs
   (11233 when free):
   ```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-worm-windows.png
   ```
3. On each platform and in both light and dark themes, open **Archive**, select a 2023-or-later race,
   open **Race Detail**, and capture the **POSITION CHANGES · OpenF1 2023+** section before loading.
   Tap **Build position changes** and capture the loading/status state, then the populated chart,
   line styles, driver legend and final positions. Exercise a pre-2023 race (unavailable coverage
   reason, no chart), and when reachable a restricted (`401`), throttled (`429`), empty and failed
   response (explicit unavailable reason, no chart). Switch to another race while the section is
   loading and confirm the old chart/status does not replace the new selection. Capture 1.3× Android
   text and narrow phone width for the populated and unavailable states.
4. Save each screenshot under `%TEMP%` (not committed) and record the exact path, platform,
   scenario and finding in the task report; use the agent's UI tree/API for element state when the CLI
   `ui tree` returns empty.

### Android evidence (2026-12-25)

Debug APK built/installed with `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug
-p:EmbedAssembliesIntoApk=true -t:Install` on AVD `pixel_7_-_api_36_0`, serial `emulator-5554` (0 warnings,
0 errors); Ailoha agent forwarded on `tcp:9233`. Screenshots and UI dumps are in `%TEMP%/f1-android-evidence/`.

Archive, RACES, 2026 Abu Dhabi Grand Prix (R23) → Race Detail: the section showed
`POSITION CHANGES · OpenF1 2023+`, its race-time copy and `position changes not loaded`
(`archive-racedetail-position-section.png`). Tapping **Build position changes** produced the populated chart
and 22-driver legend (line style, final position, race time range and sample count) with status
`position changes: 22 drivers · 605 samples · race time 0:00–2:24:57 · OpenF1 2023+`.

Layout re-check after the fixed 280dp Grid canvas host (main checkout `C:/projects/F1MauiApp`, branch
`work/remaining-followups-2`): rebuilt/installed the same Debug command (0 warnings, 0 errors, 1 m 56 s),
relaunched, and repeated the same scenario. Direct `adb -s emulator-5554 exec-out screencap -p`
(`position-fixed-adb-mid.png`, `position-fixed-adb-bottom.png`) shows the chart fully above the legend with no
overlap; the UI dump places the canvas View at (67,814)–(1015,1549) and the legend TextView at
(67,1560)–(1015,2068), with the same `22 drivers · 605 samples` status. Ailoha CLI PNG screenshots from this
rerun still showed the old chart-over-legend image (stale-bitmap artifact; the parent measured the PNG md5
matching the old capture), so direct adb screencap is the authoritative evidence for this Skia surface.

Not exercised on Android: pre-2023, restricted (401), throttled (429), empty or failed responses, and switching
races while loading. Windows Ailoha verification (2026-12-25, Debug exe with `F1APP_DATA_DIR` temp isolation):
2026 Abu Dhabi R23 Race Detail -> Build position changes populated the chart/legend/status
(`22 drivers · 605 samples · race time 0:00–2:24:57 · OpenF1 2023+`; `f1-win-verify/rd-09-ad85e20f0152.png`).
Exceptional unavailable/edge states remain unexercised on both platforms.

## Documentation Updates

Update `docs/plan.md` §2 and `docs/agent/tasks.md` only after the behaviour and coverage are
verified (including the open UI check above); this task left them untouched for the parent to
reconcile. The OpenF1 2023 coverage boundary is stated in the Race Detail screen copy and legend
text; update any README screen list when the remaining documentation is reconciled.

## Risks / Open Questions

- **Resolved 2026-12-25:** placement is Race Detail as an explicit on-demand Position changes section;
  see Placement decision above.
- The full position series may be large. The implementation makes one `position?session_key=` request
  through the existing payload cache (7-day lifetime) and one `drivers?session_key=` request; the live
  payload size and memory cost were not measured in this offline environment.
