# Spec: Track late-photo cancellation

Status: controlled late-photo evidence complete; page and view-model guards implemented; Follow → Atlas runtime verified
Owner: human
Created: 2026-12-19

## Controlled result

Track must not restore a previous venue’s photo or credit, clear the current venue’s busy state,
replace its status, or invalidate the canvas on behalf of the old photo. No product change was
needed for the controlled case from [`docs/plan.md` §T.8 Task 2](../docs/plan.md).

The [2026-12-20 probe](../docs/agent/findings.md#2026-12-20--track-late-photo-acceptance) ran a
disposable Debug build at `49f8f90` on Windows and the Android emulator. It used real Commons
Montréal aerial bytes and attribution, not live Commons search or download. The picker switched
to Monte Carlo (generation 3), whose outline load was held while the Montréal photo (generation 2)
resumed. Both gated logs show `2->3`, `busy=True`, `outline=False`, `photoSet=False`, empty photo
caption and image credit, `status=tracing Monte Carlo from its recorded lap`, and `notifications=[]`.
No `Outline`, `IsBusy` or `SelectedIndex` notification from the old completion reached the canvas
invalidation handler. Monte Carlo then settled to its own HTTP 404. The first Windows `2->2` attempt
was invalid and is not part of this result.

The initial `f1-latephoto.EvASZy` temp directory is no longer available. The retained evidence
transcript contains the direct output of reading both gated logs; the findings entry names the
original Ailoha screenshots and records the then-passing Release builds, Telemetry (435/435),
Visuals (16/16), and format checks. Both Release builds also passed at `8ef3617`; this closeout
did not rerun the device probe.

## Source review at the controlled probe (`49f8f90` → `8ef3617`)

- `SelectAsync` increments the generation and clears the previous outline, photo, credits, and
  winners. `LoadSelectionAsync` checks generation and cancellation after the outline await and
  before applying the outline, provider artwork/credit, or status. Its caller gates error and
  cancellation status and `finally` busy cleanup on the current generation.
- `LoadWinnersAsync` checks generation after its await and `LoadSelectionAsync` rechecks before
  starting photo work. `LoadPhotoAsync` checks after the cache read and before applying a found
  photo after the cache write. Both cached and found photos pass through `ApplyPhotoAsync`, whose
  check after `RemoteAsync` protects the two writes to `PhotoCaption` and `PhotoSource`. The
  only view-model changes since the probe move **follow-race** `IsBusy` cleanup into a
  generation-checked `finally`; none alter the atlas picker path.
- `TrackMapPage.OnViewModelPropertyChanged` still listens for the same three invalidation
  properties. Replay timer invalidation and loading feedback changed independently; the probe
  does not assert that the canvas never repaints. Markers still require drawable, matching replay
  context and use that replay’s outline; the atlas can display its own outline without replay.
  The [earlier delayed Melbourne outline](../docs/agent/findings.md#2026-12-19--t8-track-atlas-selection)
  was a separate Windows check, not an Android late-outline measurement.

## Acceptance criteria

- [x] The controlled late-photo completion did not restore stale art or credit, change loading or status,
  or trigger canvas invalidation after selection changed.
- [x] Stale outline, photo and auxiliary completions are guarded consistently; errors follow the
  same rule. Implemented 2026-12-25: page/view-model generation guards and a stale-outline managed check passed
  ([PR #52 sweep](../docs/agent/findings.md#2026-12-25--remaining-work-sweep)). The controlled photo probe did not exercise these paths.

## Not covered by the gated photo probe

- A second overlapping picker switch, an independently held winners response, live Commons/cache
  completions or errors (including no image after an illustrated venue), and replay replacement
  while browsing the atlas were not injected. Stale Commons cache writes may still complete
  under their circuit key; they are not current selection mutations.
- Season catalogue/agreement and follow-race errors are not covered by the picker proof.
  `LoadSeasonAsync`, `NoteCalendarAgreementAsync`, `NoteNextSeasonAsync`, and the page-level
  follow/atlas load paths now guard success and exception writes with their selection/load
  generations; the managed regression checks cover the view-model stale-error path. At `ea8b561`,
  `TrackMapPage.LoadSelectedRaceAsync` checks `_loadGeneration` after initialization, before redraw
  and before writing an error. Atlas loads and `SetReplayContext` advance that generation. The `93b9e15`
  unguarded-Follow probe was built, not run; it does not establish a current failure. A later
  [Spec Kit 006 run](006-track-stale-guard-runtime/spec.md) verified the Follow → Atlas overlap on the guarded
  page on Windows and Android, including both a late fault and a late success.
- 2026-12-25 Android entry-only observation (`emulator-5554`): Track opened the selected Abu Dhabi 2026
  replay-ended Yas Marina outline (335 GPS points, 5 sessions) and switching to Circuit atlas showed
  `2026 season · 25 circuits` with the Yas Marina circuit picker (`%TEMP%/f1-android-evidence/track-atlas-entry.png`,
  `track-atlas-mode.png`). No delayed/stale completion was injected and no race was changed mid-load; this is
  not stale-guard proof. The separate 2026-12-30 Follow → Atlas run does not cover the other cases above.

## Build and regression commands

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```
