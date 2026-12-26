# Loading feedback across data screens

Status: approved 2026-12-20. The owner selected **Replace with error** for a failed load.

Tasks 1–3 implemented; [Task 4 app-wide acceptance](../plans/2026-12-20-loading-feedback.md#task-4-verification-and-handoff) remains partial (2026-12-25).

## Goal and scope

Every user-visible data load should show what is happening in the affected area without looking frozen or presenting placeholder content as F1 data. Audit all shell destinations and child pages, including the race picker/details, Facts subpages, independent sections such as Pit Wall and Track, and user-triggered refreshes and downloads. Record the current and intended state per surface; distinguish static views, optional media fallbacks, and actions that do not load data from data loads.

## Approaches

- **Chosen: skeleton on a cold load, explicit outcome afterward.** Reuse the app's busy flags and progress affordances; add a shared, themed skeleton for empty content regions that are actually waiting for data. Remove it as soon as the operation settles.
- **Retain a static skeleton on failure.** This preserves layout, but risks looking unfinished after the app knows the outcome. The owner selected replacement instead.
- **Use a page-wide spinner everywhere.** Easy to standardize, but hides which section is waiting and needlessly blocks navigation or obscures useful cached content. Keep feedback local to the operation instead.

## Visible behavior

| State | What users see |
| --- | --- |
| First load, no usable content for this selection | A static skeleton in the affected data region and meaningful loading text; keep the intro, navigation, and unaffected sections available. Reuse an existing spinner where it already gives clear feedback; avoid duplicate indicators and adding artificial delays. |
| Refresh or download with usable content | Keep current content for the same selection visible and show a small progress indicator, or the existing download progress when available. Preserve existing source and age labels; keep legitimate offline content usable. Never show rows from another race or session as the new selection's data. |
| Failure | Stop loading feedback. Show the real available reason and the existing Retry/Refresh action where it can help. If a valid cached result remains visible, say so separately from the fresh-load failure. Respect existing rate limits and do not silently retry. |
| No data published or no selection | No loader after the outcome is known. Explain the difference between not published, not selected, and failed. Offer the relevant next action, not a retry that cannot help. |
| Success, cancellation, or navigation away | Remove the busy presentation when the owning operation stops. A superseded response must not clear the new selection's visible loading state or overwrite its results. |

Use existing theme tokens and native accessibility conventions. Skeleton shapes are decorative, non-interactive, and not screen-reader stops. No shimmer, invented map tracks, chart traces, rows, values, or telemetry. Keep a single meaningful accessible status for each active region instead of announcing decorative progress. Do not change provider contracts, replay behavior, or navigation to implement presentation.

## Acceptance

- The inventory covers every data-loading surface; each has one clear busy presentation, an outcome, and a recovery action when applicable. Static screens do not gain spinners.
- Add focused regression coverage for failures, valid cached refresh, cancellation, and overlapping selections where behavior changes. Use controlled fixtures for repeatability without changing what the shipping app displays.
- On Windows and Android, exercise affected pages with Ailoha and inspect screenshots. Capture cold loading, success, provider refusal, and cached refresh where applicable; check light/dark and narrow or enlarged Android text on representative layouts. Record blocked scenarios explicitly. Builds and automated tests supplement, but do not replace, those checks.
