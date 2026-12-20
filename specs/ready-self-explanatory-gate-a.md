# Spec: Self-explanatory Gate A audit

Status: ready
Owner: human
Created: 2026-12-19

## Problem

The self-explanatory-screens research defines two acceptance gates; neither has been run. Gate A
is mechanical (~15 minutes on one phone): for each of the fifteen destinations, a first-time reader
must answer **what is this, where does the data come from, where do I go next** without scrolling,
passing only if the intro line answers at least two. Source:
[`docs/plan.md` §T.6](../docs/plan.md),
[`docs/research/2026-11-30-self-explanatory-screens.md`](../docs/research/2026-11-30-self-explanatory-screens.md).

## Goals

- Run Gate A on the current app and record per-destination pass/fail with evidence.
- Fix intro/copy gaps that fail, without changing unrelated layout or routes.
- Leave Gate B (five-person cold read) clearly separate and human-only.

## Non-Goals

- No Gate B claim; it needs five people.
- No redesign of screens or new data sources.
- No invented source attribution to make a screen pass.

## Current Behavior

Gate A and Gate B are recorded as not run in `docs/plan.md` §T.6. The app has 15 destinations and
existing Ailoha captures/walkthrough infrastructure. Intro copy has changed in later passes, so
Gate A must be rerun against current behavior.

## Desired Behavior

Use the existing walkthrough/Ailoha process on a phone (and Windows where available) to inspect
each of the 15 destinations, answer the three questions from the visible intro/status/source text,
and capture the result in `docs/agent/findings.md`. Fix failing intro lines in the smallest copy or
status-area change and rerun the affected destinations. Do not mark a destination as passing from a
build or a source-only inspection.

## Acceptance Criteria

- [ ] All 15 destinations are listed with platform, scenario, pass/fail for the three questions
  and screenshot/evidence path, or an explicit blocked reason.
- [ ] Any failing destination has a minimal fix and a rerun capture; no new screen or provider is
  added just to answer a question.
- [ ] Source/data-origin copy is truthful for seeded/offline, cached/stale, timetable-only and
  unavailable states.
- [ ] Windows and Android requirements are respected: both platforms are checked where available;
  unavailable platform is reported blocked.
- [ ] `docs/plan.md` §T.6 and `docs/agent/tasks.md` reflect what was actually observed; Gate B
  remains open.

## Edge Cases

- A screen whose data is provider-blocked: pass only if the visible state explains what it is and
  why data is absent.
- Loading/empty/error states versus populated screens.
- Large text/narrow phone and desktop widths.
- A screen without a visible intro line; do not count hidden content the user would have to scroll
  to find.

## Suggested Approach

Follow `docs/deploy/ui-review-walkthrough.md` and use Ailoha Debug builds. Keep a compact table in
`docs/agent/findings.md`; fix copy in the existing page/view model. Do not turn this into a general
UI redesign.

## Testing Plan

```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug
```

Then exercise every destination through the existing Ailoha/UI walkthrough and record the scenario,
platform, screenshot path and finding. A build alone does not satisfy this plan. If the walkthrough
tooling or a target is unavailable, record the block.

## Documentation Updates

Update `docs/agent/findings.md`, `docs/plan.md` §T.6 and `docs/agent/tasks.md`.

## Risks / Open Questions

- Gate A is a UX audit, not a unit-testable code gate; the deliverable is evidence plus minimal
  copy fixes.
- Gate B remains external/human and must not be silently marked complete.
