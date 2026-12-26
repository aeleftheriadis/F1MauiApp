# T.8 remaining navigation acceptance plan

> **For agentic workers:** Use `superpowers:subagent-driven-development` or `superpowers:executing-plans` after approval. Check off observed outcomes only. This draft authorizes no implementation, deployment, or GitHub changes.

**Goal:** Close the remaining navigation evidence on Windows and Android without repeating the checks already closed by PR #47 or #49.

**Architecture:** Reuse the existing contextual pages, Ailoha captures, and Appium/xUnit fixtures. Start evidence-only. If a repeatable product defect is found, record the red reproduction and propose a fix at the owning page or test seam; do not broaden the navigation contract.

**Spec:** [Navigation residual evidence](../../../specs/ready-navigation-residual-evidence.md). **Baseline:** merged `master` at `93b9e15` (PR #49); use the current `master` at execution and record its actual SHA.

> **Partial (2026-12-25):** see [A–E outcomes](#closeout) before repeating any steps.

## Global constraints

- Use real published sessions and rounds, including valid data already in the app cache. No fake calendar, new provider, credentials, or change to the application's calendar access policy.
- Keep results separate by platform and by navigation, viewport, keyboard focus, and screen-reader focus/speech. Reachability, a successful build, and a passing run elsewhere are not substitutes.
- Use the existing [walkthrough](../../deploy/ui-review-walkthrough.md#contextual-replay-and-back) and [UI test setup](../../deploy/ui-tests.md). Don't clear app data or interrupt a device/session you don't own. Respect provider request limits; one settled refusal per attempt is enough.
- Out of scope: broader Track stale-response handling, replay benchmarking, iOS, and new automation infrastructure. Keep the existing forced-replacement and two-race evidence closed unless a new run actually contradicts it.

## Review focus

- A visible origin row is not proof that the original action regained focus.
- A tree can retain an inactive page during transition; prove the active page and wait for one Back to settle before the next.
- Android HTTP 403 and a System UI ANR are separate blockers. Neither is evidence of a navigation bug.
- A silent request recorder cannot prove zero detail requests. Require a positive control on the same relevant HTTP client path and check that no detail page opens.
- Android `IsFocused` is not TalkBack focus; Windows `IsFocused` is not Narrator speech. Verify both readers with native input.

## Dependencies and owners

| Ticket | Owner | Starts when |
| --- | --- | --- |
| A. Android environment and Appium rerun | Device operator | Immediately; independent of calendar reachability |
| B. Contextual Back focus and viewport | Verification engineer | Windows immediately; Android after the device-health check in A, not after the Season calendar unlocks |
| C. Android Season Detail Back | Verification engineer | Healthy Android session and populated, unmodified published Season calendar |
| D. Future round reason and zero requests | Verification engineer | A published future round is visible and the request trace passes its positive control; Windows can start without C |
| E. Native speech and focus | Human verifier | Healthy devices and the corresponding route from B or C; the Android Weekend check does not wait for C |

Use a device session serially on each platform so parallel lanes cannot move each other's viewport or steal focus. Close out each ticket separately; a blocked lane must not hold independent evidence.

### Ticket A: Establish Android device health and rerun Appium

- [ ] Start an owned emulator or use an authorized physical device. Record the OS, serial, boot state, app build, driver and Appium versions. Inspect a screenshot after bringing the app to the foreground; if an ANR or keyguard covers it, record the obstruction and use a healthy session before running smoke.
- [ ] Run the existing Android Appium suite once against that device using the **Android (working, Appium uiautomator2)** section of the UI test setup. Save the exact command, counts and automation server log. If it fails, classify the failures by whether the app was reachable and whether the app state was correct; don't substitute an earlier 7/7 or a Windows run.
- [ ] Release a healthy Android session to B and E even if Season remains provider-blocked. If a clean device still shows a reproducible product failure, retain the first failure and its screenshot before proposing a test or code change.

### Ticket B: Capture contextual Back focus and viewport

- [ ] On both platforms, use a real completed Weekend session with a playable recording (Abu Dhabi Practice 1 was observed previously; verify availability before using it). Scroll so the originating Results action is identifiable; record race, session, action ID, visible rows or window bounds, and starting keyboard focus where meaningful.
- [ ] Open Results and capture the Timing and Map links (`results.replay.timing`, `results.replay.map`). Open each child separately, verify its active page and recording, then Back once to Results. Capture whether the exact link remains visible and focused where native input allows. Use native Android Back (`adb -s <serial> shell input keyevent 4`) one press at a time; use the normal Windows Back action. Finally Back to Weekend and compare the original row and viewport. Save Ailoha screenshots and active-page trees before and after each return.
- [ ] Repeat one interrupted replay return (loading, paused, ended, failure or replacement, whichever is naturally available). Confirm the parent identifies the same visit and no previous recording reappears. If the tap target remains visible but focus does not return, record the actual target and a manual fallback; do not check off full restoration unless the spec's fallback is accepted. Leave native speech to E.

### Ticket C: Android Season Detail Back on a real calendar

- [ ] Open Season from the healthy Android Debug app. Record the source, selected year and observed round. If the settled result is HTTP 403 with no usable calendar, save a screenshot and mark only this route blocked. Retry on a later authorized run with a usable normal-path calendar, not by injecting rows or changing provider access.
- [ ] When available, choose a published completed round whose details can load. Capture the `season.details.<round>` action (e.g. `season.details.R02`), visible rows and its focus before opening; verify the child is for that round, then press native Back once. Capture the same row, selected year, viewport and actual return target. Repeat for toolbar Up only if the platform exposes it; report separately. Use E for TalkBack-specific acceptance.

### Ticket D: Prove a future round makes zero detail requests

- [ ] Find a real future round in the settled Season calendar. The picker exposes the current and next years; confirm the selected row has a published `RaceStart` later than device UTC, not just a label. If neither year has usable future rows, mark the data condition blocked. Do not change the device clock or seed the UI.
- [ ] Inspect `SeasonHubPage.OpenRaceDetailsAsync` and the selected Race Detail request path to identify the relevant endpoints. Use Ailoha `network list` or the existing app HTTP diagnostics. Require a positive control: a known uncached, eligible real detail request on the same client is visible in the trace. An offline F1DB/cache hit is not a trace control. If no eligible request can be observed, record the UI behavior independently and leave the network assertion unverified; don't add permanent instrumentation just to force completion.
- [ ] After the settled Season screen, capture the trace cursor/timestamp, tap the future `season.details.<round>` action once, and save the post-action trace and screenshot. Require **Race details publish after the race starts.**, Season still active, and no detail request for that round since the cursor. Unrelated image, calendar or feed traffic does not fail the test. Run on both platforms where the prerequisites hold and report each result separately.

### Ticket E: Human Narrator and TalkBack pass

- [ ] On Windows with Narrator and Android with TalkBack, run B via native keyboard or gestures. For each action and return, record accessible name, role, activation, first focus target, and what was announced. Include the replay-unavailable or replaced reason if that state is available. If the route is reachable but the expected announcement is absent, record what was heard rather than inferring it from a tree.
- [ ] Exercise the Windows Season Detail return and Android Season Detail only if C is reachable. Keep separate results for Weekend and Season, and for each reader. If an operator or reader isn't available, leave that gate open and record which exact route still needs a human pass.

## Closeout

**Recorded outcomes (2026-12-25)** — the steps above are the protocol, not a count of outstanding tickets.
See [Android navigation](../../agent/findings.md#android-navigationtalkback) and
[the cross-platform rerun](../../agent/findings.md#2026-12-25--unblock-wave-2-isolated-windows-lane-android-loadingnavigation-both-ui-suites-green).

- **A — rerun passed:** Android Appium 7/7 twice on healthy `emulator-5554`. A [later System UI ANR](../../agent/findings.md#2026-12-25--unblock-wave-3-jolpica-backed-results-fallback) blocked a separate run.
- **B — partial:** both platforms preserved Results link and Weekend viewport bounds. Android touch mode had no focused node. Windows UIA stayed on `Open Navigation`; Tab/click is a fallback, not restored replay-link focus.
- **C — Back verified:** Android returned from China `season.details.R02` to the same R01/R02 bounds on the published 2026 calendar. No TalkBack focus claim.
- **D — open on both:** the [managed guard](../../agent/findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation) skipped the opener. Android showed the reason and stayed on Season with the clock moved to 2026-03-01. Neither proves zero detail requests with an unchanged clock and a positive-control HTTP trace. No Windows future-row capture.
- **E — human pending:** no app-specific Narrator or TalkBack speech for these routes. System-dialog speech and keyboard focus do not qualify.

- [ ] For each result, record commit/build, device, route, evidence paths, and status (`pass`, `fail`, `data blocked`, `environment blocked`, or `human pending`) in [findings](../../agent/findings.md). Update only the supported acceptance boxes in the spec and mirror status in [tasks](../../agent/tasks.md) and §T.8 of [the project plan](../../plan.md). Keep repeatable steps in the walkthrough instead of duplicating them in findings.
- [ ] If an approved product fix is needed, reproduce red before editing, make the smallest fix on the owning page, and rerun the affected native route. Build Windows and Android and inspect Ailoha screenshots on both; mark any unavailable platform explicitly. Use existing regression seams. No commit, PR, issue closure, or worktree cleanup without the applicable operator instruction.
