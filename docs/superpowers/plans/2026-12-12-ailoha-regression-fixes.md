# Ailoha regression fixes implementation plan

**Goal:** Fix the crashes, misleading replay state, palette mismatches and clipped controls observed in the [Windows/Android walkthrough](../../research/2026-12-12-windows-android-ailoha-review.md).

**Approach:** Fix registration lifetimes and shared UI helpers at source; keep Shell routes, provider policies, atlas browsing and real-only telemetry. This is corrective work, not the contextual navigation redesign in §T.8. No commit, push or deployment.

- [x] **Shell:** Use the existing font-scale crash as red. Register global routes once in `App` rather than per `AppShell`; use a lifecycle-bounded Shell theme handler. Recreate the Android activity at 1.3× and check that More and relative routes still work.
- [x] **Replay:** Extend the managed Timing probe with populated→failed and repeated failure assertions. In `SessionRunner`, correlate switch completion with the first accepted sample or the failure of that attempt; in Timing, clear cached rows on replacement or empty snapshots. Results and Season report the actual outcome. Label recorded data as replay; only render Track markers on that replay's own GPS geometry. Verify a real Race→Qualifying failure and a populated track independently on both targets.
- [x] **Color/layout:** The review's captures are red. In `Themes`, update the page background along with content and catch up a cached page on return; apply current colors to retained controls. Fix the shared picker frame measurement, wrap long status lines and official cells, and use native overflow for Facts secondary actions. Recheck Light→Dark→Light and old/new pages, desktop width and narrow Android at 1.3×.
- [x] **Verification:** Probe LSP for changed code, then run telemetry/visuals suites and build Windows/Android. Save Ailoha captures and observed failures, then update the agent task list. Distinguish provider-denied cases and screen-reader/iOS checks not performed.

**2026-12-12 outcome:** [Two-platform evidence and remaining limits](../../agent/findings.md#2026-12-12--ailoha-regression-recheck). The fixes were checked on the sampled Windows and Android Debug scenarios. Remaining layout details, native speech, iOS and the broader navigation handoff are tracked separately in [tasks](../../agent/tasks.md).
