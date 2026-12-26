# Weekend and Season navigation — proposed design

**Status: design and [implementation plan](../plans/2026-12-06-weekend-season-navigation.md) approved 2026-12-06; §T.1 must finish before navigation implementation.** Evidence: [static audit](../../research/2026-12-06-navigation-ux-review.md), [Android/Windows baseline and Spec Kit pilot](../../research/2026-12-06-replay-navigation-baseline.md). This is one navigation slice, not the four other journeys or §T.1.

> **2026-12-25:** Core navigation is implemented. See the [T.8 outcomes](../plans/2026-12-22-t8-navigation-acceptance.md#closeout) for the remaining device and speech checks.

## Intent and approaches

A fan should be able to open the result they just chose, intentionally start a recorded replay, and get back without finding the same session twice. A race row in Season must not silently replace what they were watching.

| Approach | Decision |
| --- | --- |
| Contextual pushes between existing screens | Selected, including both Weekend and Season. Preserves native phone tabs and Windows flyout, exposes next actions where the user needs them, and keeps highlights and Back behavior local to the origin. |
| New race/session hub | Defer. It would still need typed identities, correct replay state and native return, while moving more destinations and introducing a new screen without evidence it is needed. |
| A label or intro-only fix | Insufficient: the baseline had no Weekend-to-Results handoff, misleading replay success, and stale map visuals. Clear labels are part of the contextual approach, not the whole fix. |

## What the fan sees

```text
Weekend / Qualifying → View session results → Results / same session
                                               Replay this session → Loading / Recorded / Unavailable
                                               View replay timing | View replay map (when applicable)
                               native Back ← same Results ← Timing or Map
                               native Back ← same Weekend row ← Results

Season / 2024 British GP → Open race details → existing Race detail / 2024 British GP
                          Replay race       → request recorded replay, stay on Season
                          native Back from detail → same Season year and row
```

- **Weekend:** Name a visible Results action for an identifiable session. Pass the selected `WeekendSchedule` and `SessionSlot` as typed context to a pushed Results page; no second selection, duplicate initial fetch, or replay on entry. If the slot has no provider key, show its timetable and explain why Results and Replay aren't available; don't guess a key or fetch telemetry. The standalone Results route and its independent picker remain. A contextual Results instance opens on the origin slot and stays scoped to it until Back; switching sessions is still available through the standalone entry. That keeps the return contract unambiguous.
- **Season:** Provide separate visible, accessible **Open race details** and **Replay race** actions. The race row itself no longer triggers replay. Open the existing Race detail page through its transient instance, using the original Jolpica `RaceWeekend.Season` and `Round` from the cached [Jolpica-backed calendar](../../../src/F1App.Telemetry/SqliteRaceCalendarStore.cs#L23), not the decorated round label or an OpenF1 round. The existing date match to OpenF1 supplies replay identity only. **Correction from the review discussion:** no new provider join is needed for Season → Race detail in today's app because both sides use Jolpica. If an alternate calendar is introduced later, require a verified mapping before passing its round; don't add that source or seam now. Future rounds explain that details aren't published yet and do not request race detail before the published start. After the start, an explicit details request may still report unpublished results; elapsed time alone is not proof of completion. Replay availability is independent of race-detail availability. No new season prefetch or archive backfill.
- **Recorded replay:** Weekend and Season actions never start or replace a replay implicitly. Preserve the existing startup resolution of a default recorded session, outside these actions. Use one shared runner and separate requested from loaded identity. Say **Loading replay · [session]**, **Recorded replay · [session]** only after usable matching data, or **Replay unavailable · [reason]**. Classification is independent; unpublished classification does not block a usable replay. Keep the existing provider gates and anonymous data rules; no mocks, paid fallback or invented samples.
- **Timing and map:** Contextual links belong to one replay generation. If the short replay ends before a user follows a link, the same generation's final recorded snapshot and outline remain viewable as **Replay ended**, with no implication of ongoing motion. If another replay replaces it, show **This replay was replaced** and a native return path; Back to Results allows an explicit replay request. Do not retain or relabel data from a superseded generation, auto-restart it, or fall through to the current session on a retained tab stack. Timing is recorded telemetry, not live classification; don't imply driver-number order is race order. Map uses the loaded replay's own outline, not an independently selected atlas outline. The atlas remains independently browsable. When no verified markers are available, explain outline-only or unavailable; failed selections clear mismatched art/credit and settle loading. Valid artwork keeps its credit.
- **Return and accessibility:** Use actual pushes, not tab/flyout changes, for contextual visits. Provide fresh page/selection state where root pages are singletons; do not overwrite existing root route selection. On Android and Windows use native Up/Back and verify screen, selected session/year, originating row, scroll and usable focus. Actions have visible labels, native activation and meaningful accessible names; status is visible and available to assistive technology independently of icons and color. The Windows icon-only root tabs go in a separate follow-up unless they block the contextual path.

## Order and non-goals

1. Truthful replay lifecycle, session invalidation and graphics failure behavior before presenting any destination as ready.
2. Weekend typed session handoff and native return using existing page designs. This verifies the core journey independently of the Season entry.
3. Season two-action split and native Race detail return using the existing Jolpica identity. Don't reorganize Archive, Find Standings, Pit stops/FIA, Settings, or the top-level Shell. Keep route IDs and surviving automation IDs stable; don't reuse an old replay gesture ID for a different action. Spec Kit is not added to the repo; its acceptance structure is used below.

## Acceptance gates

| Scenario | Pass evidence |
| --- | --- |
| Weekend context | Given an identifiable published qualifying slot, when **View session results** is activated, then the correct slot opens with zero reselections, one initial classification read, zero replay requests on entry, and no mutation of the standalone Results picker. A keyless slot explains the missing action without a request. |
| Season open vs replay | Given the 2024 British GP in the Jolpica-backed Season, **Open race details** opens the same race (2024/R12 and July 7/Silverstone); Back restores the year and row. It does not change the active replay. **Replay race** changes replay only, explicitly; a missing OpenF1 session key doesn't hide available race details. Cover a future slot without a premature detail request and mismatched OpenF1/Jolpica round numbers without misrouting. |
| Results and replay outcomes | With a prior loaded session, request a different one. Cover success, absence, throttling/failure, and late/superseded completion. Verify that a late arrival in Timing/Map can see the same generation's final frame labeled ended; returning to a retained view after replacing it shows replaced, not either generation's frames. No stale identity, art/credit or stuck loading. Classification absence and replay readiness are checked independently. |
| Recorded movement and provenance | Preflight one anonymously accessible completed session: meeting/session key, UTC range, usable outline and paired samples with observed movement. Verify classification separately. Show the map without selecting a circuit again; demonstrate movement at two recorded times. If Weekend's current/next chooser cannot reach that real meeting, an isolated native acceptance build may pin the timetable clock to the historical weekend, using real provider data and the same routes. Record the clock/ref; no shipping override, synthetic telemetry, rate-gate bypass or replay slowdown in production. Also smoke the ordinary current/next behavior in an unmodified build. A dataset without matching usable data blocks the positive gate. |
| Native navigation and access | On Android and Windows, independently exercise contextual Timing and Map → native Back → same Results → native Back → same Weekend row, plus Race detail → same Season. Cover compact/large text, keyboard, TalkBack and Narrator where supported; record real focus/scroll return, not a route jump or tab switch. If an iPhone build includes the slice, require separate native verification. |

Neither the pilot nor the failed-data baseline passes these release gates. After design approval, the plan will identify the smallest state and page-instance changes, deterministic regression tests, provider-request impact, and the native walkthrough evidence. Existing §T.1 work stays isolated; coordinate any status mapping that would otherwise collide with its in-progress changes.
