# Spec: Navigation residual evidence

Status: partial — Windows Results replay-link focus verified; Weekend-row focus, real-clock future-row traces and native speech open
Owner: human
Created: 2026-12-19

## Problem

The Weekend/Season navigation core (T.8 Tasks 3/4) is implemented, but acceptance evidence is still
needed for exact contextual focus, future-row network traffic and native screen-reader speech.
Source: [`docs/plan.md` §T.8](../docs/plan.md),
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
forced replacement and two-race replay evidence. Android Season was initially blocked by Jolpica 403 from a
spoofed browser User-Agent; the honest app User-Agent fixed it and Android Season Detail Back/future-row
evidence was captured on 2026-12-25.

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
- [x] Windows native keyboard focus returns to the exact Results replay link: Timing passed the
  [WinCore check](../docs/agent/findings.md#follow-up-on-the-two-unverified-items--2026-12-26-evening), and Map passed
  [UIA and Ailoha verification](../docs/agent/findings.md#2026-12-31--windows-results-replay-map-back-focus).
- [ ] Weekend-row focus remains separate. On 2026-12-31 Windows Back from Results kept `weekend.results.11429`
  visible at the original bounds but focused Open Navigation. Earlier origin evidence: Android
  2026-12-25: Weekend Practice 1 (`weekend.results.11429`, bounds `[88,969][456,1095]`) -> Results -> Timing -> Back
  and Map -> Back preserved link bounds `[42,701][1038,827]` / `[42,848][1038,974]` and Weekend row bounds; no focused node
  in touch mode (`t8b-*`). Windows isolated lane 2026-12-25: Timing/Map Back returned to Results with both replay links
  at the same bounds and Weekend row/CollectionView bounds unchanged; native UIA focus remained `Open Navigation` rather
  than the exact link (documented fallback: keyboard tab/click), ended replay kept its last real frame
  (`f1-win-verify/ticketB-*`).
- [x] Android Season Detail Back returns to the origin with scroll evidence: from cached 2026 Season, opening
  Chinese GP details (`season.details.R02`) then Back returned to Season with R01/R02 at the same bounds and no
  focused node in touch mode (`unblock-21-season-detail.xml`, `unblock-22-season-back.xml`).
- [ ] Future race rows show a visible reason and make zero detail requests on device. `SeasonHubViewModel.TryOpenRaceDetailsAsync`
  reports `Race details publish after the race starts.` and skips the detail-open callback in the managed check
  `SeasonFutureRaceDetailsShowReasonAndDoNotOpen` (`tests/ResultsSelectionChecks/Program.cs`; future, started
  and missing rows). Android device capture 2026-12-25 (cached 2026 calendar, emulator clock temporarily
  2026-03-01): Season showed `NEXT RACE`/`IN 13d` rows;
  tapping Australian GP details stayed on Season and showed `Race details publish after the race starts.`
  (`unblock-23-future-season.xml`, `unblock-24-future-row-tap.xml/.png`). Neither result proves zero HTTP requests.
  [Ticket D](../docs/superpowers/plans/2026-12-22-t8-navigation-acceptance.md#ticket-d-prove-a-future-round-makes-zero-detail-requests)
  requires an unmodified clock and a positive-control request trace on each platform.
- [ ] Verify native Narrator and TalkBack focus/order/announcements; Windows keyboard focus is not speech evidence.
  Android TalkBack bound (`FEEDBACK_SPOKEN`, touch exploration) and its TTS/SpeechController pipeline logged native
  utterances, but app-specific TalkBack control speech was blocked by TalkBack's own notification-permission dialog
  and was not captured (`accessibility-talkback-enabled.txt`, `logcat-talkback-dialog.txt`).
- [x] Android clean-state Season is verified with cached/seed data or the provider limitation is
  recorded explicitly; no fake calendar.
- [x] A two-race replay walkthrough is captured on Windows and Android with screenshot/evidence
  paths and exact outcomes.
- [x] Regression tests are added where the existing test seams allow; Windows/Android builds pass.

See the [2026-12-21 follow-up](../docs/agent/findings.md#2026-12-21--contextual-navigation-residual-evidence)
for screenshots and remaining limits. The Android two-race walkthrough used Weekend, not Season. The
[2026-12-25 reconciliation](../docs/agent/findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation)
adds the future-row guard check; the 2026-12-25 unblock waves add Android Season Detail Back/scroll return
(`unblock-21`/`unblock-22`), future-row device capture (`unblock-23`/`unblock-24`), Android contextual Back
bounds/scroll (`t8b-*`), and Windows isolated contextual Back bounds/scroll with the focus fallback
(`f1-win-verify/ticketB-*`). The later Windows Results focus runs supersede the replay-link fallback; focus on the
Weekend row and native Narrator/app-specific TalkBack speech remain open.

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
  those gates separate from code fixes. Android Season Detail Back, clock-shifted future-row reason and Android contextual Back
  bounds/scroll are verified. Windows exact Timing/Map replay-link focus is verified; the separate return to Weekend
  still focuses Open Navigation. Native Narrator/app-specific TalkBack speech remains open.
- The earlier Android Season 403 was a client User-Agent defect, not a provider block: the app now sends
  `f1telemetry/0.1 (...)` and Jolpica returns 200. Do not reintroduce a spoofed browser User-Agent.
