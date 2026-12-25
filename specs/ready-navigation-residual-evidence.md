# Spec: Navigation residual evidence

Status: partially verified; device focus/Season-Back/native-speech evidence open (future-round guard deterministically checked)
Owner: human
Created: 2026-12-19

## Problem

The Weekend/Season navigation core (T.8 Tasks 3/4) is implemented, but acceptance evidence is still
needed for contextual Back focus/scroll, Android Season Detail Back, future rows and native
screen-reader speech. Source: [`docs/plan.md` §T.8](../docs/plan.md),
[`docs/superpowers/plans/2026-12-06-weekend-season-navigation.md`](../docs/superpowers/plans/2026-12-06-weekend-season-navigation.md).

## Goals

- Close the remaining navigation evidence gaps without redoing the implemented core flows.
- Fix any truthful state/Back/focus defect found while gathering evidence.
- Keep Android and Windows evidence separate and explicit about unavailable data.

## Non-Goals

- No new navigation architecture or generic navigation service.
- No cross-provider round mapping or synthetic telemetry.
- No iOS claim when the platform is unavailable.

## Current Behavior

Weekend rows push contextual Results; Results pushes Timing/Map; Season has separate race-detail
and replay actions; transient pages and generation-bound replay state exist. Both platforms have
forced replacement and two-race replay evidence. Android reached Season, but the provider returned
HTTP 403 and no calendar, so Android Season Detail Back could not be exercised.

## Desired Behavior

Gather and record the remaining evidence on both platforms where available, adding deterministic
tests/guards for any defect. A replaced replay must show the replaced state rather than old rows or
markers; Back must return to the originating row/action with focus/scroll restoration where native
behaviour allows, or a documented explicit fallback; future races must issue zero detail requests
and show a reason; a two-race replay walkthrough must prove the selected race/session remains
consistent.

## Acceptance Criteria

- [x] Forced replacement from outside the page (another replay/race change) shows replaced state and
  clears old rows, artwork and markers.
- [x] [Windows Season Detail Back](../docs/agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus):
  returning from the Chinese GP details restored keyboard focus to `season.details.R02` without moving the
  viewport. Ordinary tab navigation and Archive Back did not refocus that action.
- [ ] Complete the remaining origin focus/scroll evidence for Back from contextual Results/Timing/Map.
- [ ] Android Season Detail Back returns to the origin with focus/scroll evidence (provider-blocked, HTTP 403).
- [x] Future race rows show a visible reason and make zero detail requests. `SeasonHubViewModel.TryOpenRaceDetailsAsync`
  reports `Race details publish after the race starts.` and skips the detail-open callback, so no Race Detail page
  or detail request runs; `SeasonFutureRaceDetailsShowReasonAndDoNotOpen` in
  `tests/ResultsSelectionChecks/Program.cs` covers future, started and missing rows. Local deterministic check only; no
  device/Ailoha capture.
- [ ] Verify native Narrator and TalkBack focus/order/announcements; Windows keyboard focus is not speech evidence.
- [x] Android clean-state Season is verified with cached/seed data or the provider limitation is
  recorded explicitly; no fake calendar.
- [x] A two-race replay walkthrough is captured on Windows and Android with screenshot/evidence
  paths and exact outcomes.
- [x] Regression tests are added where the existing test seams allow; Windows/Android builds pass.

See the [2026-12-21 follow-up](../docs/agent/findings.md#2026-12-21--contextual-navigation-residual-evidence)
for screenshots and remaining limits. The Android two-race walkthrough used Weekend, not Season. The
[2026-12-25 reconciliation](../docs/agent/findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation)
adds the future-row guard check only; origin focus/scroll, Android Season Detail Back and native speech
remain device/human gates and are not claimed.

## Edge Cases

- Android clean install with direct Jolpica blocked (`403`) and no cached calendar.
- Returning after a page was replaced by a different replay or race selection.
- Back while loading, after failure, after natural end and after a paused replay.
- TalkBack/Narrator ordering and focus announcements; provider-blocked child screens.

## Suggested Approach

Extend the existing `F1App.UITests.Windows`/`Android` flows and `docs/deploy/ui-review-walkthrough.md`
rather than creating a new harness. Keep the generation/replaced-state contracts already in
`SessionRunner` and the view models. Record evidence in `docs/agent/findings.md` and only close items
that were actually observed.

## Testing Plan

```bash
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug
F1APP_EXE=<built F1App.App.exe> dotnet test tests/F1App.UITests.Windows/F1App.UITests.Windows.csproj --no-restore
dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --no-restore
```

Record exact UI commands, platform, scenario and screenshot/finding paths. If a device/emulator is
unavailable, record that platform as blocked rather than substituting a build.

## Documentation Updates

Update `docs/agent/findings.md`, `docs/agent/tasks.md`, `docs/plan.md` §T.8 and the reusable
walkthrough with the evidence and any remaining limits.

## Risks / Open Questions

- Some TalkBack/focus restoration behaviour requires a human/device and cannot be automated; keep
  those gates separate from code fixes.
- Android clean-state Season may remain provider-blocked; the acceptance must distinguish a data
  restriction from a navigation failure.
