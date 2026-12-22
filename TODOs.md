# TODOs

Nightmanager implementation queue.

## Status Tags

- `[bug]` — eligible urgent defect; may omit spec and then uses `specs/TEMPLATE.md ## Testing Plan`.
- `[ready]` — eligible only with a non-draft linked spec.
- `[draft]` — not eligible until human-promoted.
- `[blocked]` — not eligible until reason resolved.
- `[in-progress]` — currently being worked.
- `[done]` — complete; include commit hash, and PR URL only if PR creation succeeds.

## Queue

- [blocked] Archive worm chart

  - Spec: `specs/ready-archive-worm-chart.md`
  - Scope: OpenF1 position-series read, grouping and accessible Archive chart.
  - Acceptance: Real samples only; 2023+ coverage label; unavailable states; focused tests and both builds.
  - Blocked: The spec must choose Race Detail or a shared Archive/Facts surface and add explicit Windows and
    Android Ailoha verification steps and screenshot evidence requirements to its Testing Plan.
  - Notes: Converted from `docs/plan.md` §2 and `docs/agent/tasks.md`.

- [blocked] Decide Archive stint matrix

  - Spec: `specs/draft-archive-stint-matrix.md`
  - Scope: Decide whether Strategy's existing stint strips make an Archive matrix duplicate work.
  - Acceptance: Record the owner decision; only build the matrix if approved.
  - Notes: Blocked on product/design decision; see `docs/plan.md` §2.

- [blocked] Normalised points toggle

  - Spec: `specs/ready-normalised-points-toggle.md`
  - Scope: Re-score cached historical classifications under a documented current-points rule.
  - Acceptance: Pure tested scoring; coverage labels; no silent backfill; official data unchanged.
  - Blocked: The spec must name the approved scoring rule, including sprint and fastest-lap points, and list Windows
    and Android Ailoha verification steps and screenshot evidence in its Testing Plan.
  - Notes: Converted from `docs/plan.md` §2/§C; confirm points/fastest-lap rule before promotion.

- [blocked] Decide Paddock season radar axes

  - Spec: `specs/draft-paddock-season-radar.md`
  - Scope: Agree at least three honest axes from existing data, or defer the screen.
  - Acceptance: No invented axes; unavailable data is omitted; accessible representation.
  - Notes: Blocked on axis/product approval; see `docs/plan.md` §3.

- [blocked] Session notifications

  - Spec: `specs/ready-session-notifications.md`
  - Scope: Opt-in local reminders 15 minutes before published sessions, with platform permissions.
  - Acceptance: Real times only; denied/revoked permission safe; stale/cancelled reminders removed.
  - Blocked: Confirm the scope of Windows notifications (or explicitly document them as unsupported). Add Android
    device permission checks and Windows/Android Ailoha steps with screenshot evidence to the Testing Plan.
  - Notes: Converted from `docs/plan.md` §5.

- [blocked] What-if championship calculator

  - Spec: `specs/ready-what-if-championship-calculator.md`
  - Scope: Simulate remaining-round finishing positions over cached standings.
  - Acceptance: Clearly labelled simulated view; pure tested arithmetic; reset; no network or writes.
  - Blocked: The linked spec exists but still says `Status: draft`. Confirm position entry, scoring and sprint treatment,
    and add Windows/Android Ailoha steps with screenshot evidence to the Testing Plan before promotion.
  - Notes: Converted from `docs/plan.md` §5.

- [blocked] Live timing capture and parser decision

  - Spec: `specs/draft-live-timing-capture.md`
  - Scope: Capture a real live-session frame fixture; promote `TimingDataParser` or retire it.
  - Acceptance: Real capture or documented retirement; opt-in default off; no invented frames.
  - Notes: Blocked until a live session is available; see `docs/plan.md` §6 and `docs/agent/tasks.md`.

- [blocked] Windows UI interaction coverage

  - Spec: `specs/ready-windows-ui-interaction-coverage.md`
  - Scope: Add WinCore Windows tests for Results replay selection and Archive search/segment interactions.
  - Acceptance: Deterministic selectors; no live-provider dependency where avoidable; Android stays green.
  - Blocked: The earlier replay-link failure did not recur on the current Debug APK (Android 7/7; Windows baseline
    4/4). The new Windows interactions still need stable selectors and a published/cached or isolated data path;
    the existing pass does not validate those additions.
  - Notes: Converted from `docs/agent/tasks.md` UI-lane gap.

- [done] Controlled Track late-photo evidence

  - Spec: [Late-photo evidence and guard review](specs/ready-track-late-photo-cancellation.md).
  - Closeout commit: `a9e407d`.
  - Evidence: At `49f8f90`, the gated Montréal → Monte Carlo switch passed on Windows and the Android emulator:
    no stale photo, credit or canvas-triggering notification; busy/status stayed with Monte Carlo. The picker
    guards are unchanged at `8ef3617`; no product change was needed for this case.
  - Still open: [Consistent guards for stale outline, photo and auxiliary completions and errors](specs/ready-track-late-photo-cancellation.md#acceptance-criteria).
    Source review found unguarded catalogue/agreement writes and a page-level follow-race exception status write;
    the controlled probe did not exercise these paths.

- [done] Replay tick benchmark

  - Spec: [Replay tick evidence](specs/ready-replay-tick-benchmark.md).
  - Closeout commit: `1aa0559`.
  - Evidence: The Windows Release Timing dispatcher measurement at `49f8f90` used real Yas Marina frames;
    both saved CSV summaries match the baseline. The probe applied to a disposable copy, and the current benchmark
    project built. The saved 2026-12-20 BenchmarkDotNet log shows 15/15 passed. See the
    [T.8 closeout](docs/agent/findings.md#2026-12-22--replay-tick-evidence-closeout).
  - Limits: The current BenchmarkDotNet suite run is unverified. No fresh app measurement, frame paint, Android timing,
    optimisation, or wall-clock CI gate.

- [blocked] Navigation residual evidence

  - Spec: `specs/ready-navigation-residual-evidence.md`
  - Scope: Close T.8 remaining evidence: forced replaced state, Back/focus/scroll, Android clean Season, future-row guard, two-race walkthrough.
  - Acceptance: Separate Windows/Android evidence; fix defects found; add tests where seams allow.
  - Evidence: [Windows and Android follow-up](docs/agent/findings.md#2026-12-21--contextual-navigation-residual-evidence)
    verified forced replacement, contextual Back and two recorded races. The Windows pre-fix state preserved the
    viewport but lost row focus. The [2026-12-22 Windows retest](docs/agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus)
    confirmed that Chinese GP Detail Back restored keyboard focus to `season.details.R02` without moving the viewport.
  - Still open: Contextual Back focus/scroll and native screen-reader speech. The future-row reason and zero-request
    check require a real Season calendar with future rows. Android Season Detail Back is blocked by HTTP 403;
    the Android two-race evidence used Weekend.

- [done] Self-explanatory Gate A audit

  - Spec: `specs/ready-self-explanatory-gate-a.md`
  - Scope: Run the mechanical 15-destination Gate A comprehension audit and fix failing intro/source copy.
  - Acceptance: Per-destination pass/fail with platform and screenshot/evidence; both platforms where available.
  - Verified: [Gate A readout](docs/agent/findings.md#2026-12-20--gate-a-first-screen-comprehension) covers all 15
    Android and 14 Windows destinations and documents offline/blocked states and narrow Android chrome issues.
  - Notes: Gate B remains human-only; native speech was not tested.

- [done] Document OpenF1/Jolpica round-number seam

  - Spec: `specs/ready-round-number-seam.md`
  - Scope: Add a seam note/guard so provider round numbers are never passed across without date verification.
  - Acceptance: Comment plus regression guard; no behavior change to verified calendar matching.
  - Verified: 435 Telemetry tests passed, including `Reconcile_MatchesOnDateNotOnNameOrMeetingKey`.
    Windows and Android Release builds and both format checks passed. See `docs/plan.md` §T.7.

## Blocked decisions and external acceptance

- [blocked] Decide replay-only screen navigation when replay cannot load

  - Spec: —
  - Scope: Product decision: remove replay-only screens from navigation or keep them with explicit empty states.
  - Acceptance: Record the owner decision; apply only after approval.
  - Notes: Source `docs/plan.md` §D. Blocked on owner decision.

- [blocked] Decide Jolpica-backed Results fallback

  - Spec: —
  - Scope: Decide whether Results should fall back to Jolpica classification when OpenF1 is restricted.
  - Acceptance: Record the product decision; do not duplicate Archive race detail unless approved.
  - Notes: Source `docs/plan.md` §F and `docs/agent/tasks.md`. Blocked on owner decision.

- [blocked] Decide Worker aggregate adoption

  - Spec: —
  - Scope: Decide whether Weekend/Results/Calendar/Standings should consume the Worker `/v1/*` aggregates.
  - Acceptance: Record architecture decision including stale handling and duplicated meeting-selection rules.
  - Notes: Source `docs/plan.md` §H/§I and `docs/agent/tasks.md`. Blocked on architecture decision.

- [blocked] Decide public Worker access and 403 policy

  - Spec: —
  - Scope: Owner decision on public Worker access and direct Jolpica `403` behavior.
  - Acceptance: Record the decision; preserve anonymous/private boundaries and no credential leakage.
  - Notes: Source `docs/research/2026-12-19-jolpica-403-handling.md` and `docs/agent/tasks.md`. Blocked on owner decision.

- [blocked] Worker app attestation (Play Integrity)

  - Spec: —
  - Scope: Plan server-verified app identity after a real Play-signed candidate exists.
  - Acceptance: Real Play candidate and verifier evidence; no Windows/other-store exception invented.
  - Notes: Source `docs/superpowers/specs/2026-12-13-worker-access-design.md` and `docs/agent/tasks.md`. Blocked on Play distribution candidate.

- [blocked] Approve Jolpica refresh operator recovery procedure

  - Spec: —
  - Scope: Review and approve the Durable Object pending-claim recovery procedure in the runbook.
  - Acceptance: Owner-approved runbook; no automatic expiry or public reset.
  - Notes: Source `docs/deploy/jolpica-cache.md#pending-refresh-recovery` and `docs/agent/tasks.md`. Blocked on owner approval.

- [blocked] Verify owner-provided GitHub Actions secrets and variables

  - Spec: —
  - Scope: Verify `JOLPICA_ALPHA_KEY`, `PRIVATE_ALPHA_AGE_RECIPIENT`, `JOLPICA_WRITER_KEY`/`JOLPICA_ACTIONS_REFRESH_ENABLED` and deployment environment secrets.
  - Acceptance: Values stay in the approved stores; no values printed or written to the repo.
  - Notes: Source `docs/agent/tasks.md`; several are recorded as already set. Blocked on owner/hosted access.

- [blocked] Broader hosted Worker verification follow-ups

  - Spec: —
  - Scope: Owner/external checks for staged outage cases, stale-age/TalkBack behavior, private Release candidates and hosted upstream reachability/quota.
  - Acceptance: Record actual hosted evidence or explicit unavailable reason; do not claim local checks as hosted.
  - Notes: Source `docs/agent/tasks.md` and `docs/deploy/jolpica-cache.md`. Blocked on hosted/environment access.

- [blocked] Physical Android private-alpha acceptance

  - Spec: —
  - Scope: Owner physical-phone install of the private-alpha APK and Archive retest.
  - Acceptance: Owner-confirmed device evidence; emulator/Ailoha evidence remains separate.
  - Notes: Source `docs/agent/tasks.md`. Blocked on external physical device.

- [blocked] Human accessibility, comprehension and feel checks

  - Spec: —
  - Scope: TalkBack/Narrator order and announcements, Gate B five-person comprehension, Plan A spinner/pull/haptic feel.
  - Acceptance: Human-observed evidence; no automated screenshot claimed as speech/comprehension proof.
  - Notes: Source `docs/plan.md` §T.6/T.8 and `docs/agent/tasks.md`. Blocked on human/device sessions.

- [blocked] Journeys 2–5 and Journey 3 native device run

  - Spec: —
  - Scope: Serial device verification of the remaining navigation journeys, including published Standings/career rows.
  - Acceptance: Windows/Android evidence per journey; prior evidence kept separate from current behavior.
  - Notes: Source `docs/agent/tasks.md` and `docs/research/2026-12-06-navigation-device-checklist.md`. Blocked on device/human run.

- [blocked] Native Android crash-frame observation

  - Spec: —
  - Scope: Observe a native crash/tombstone on a device and verify Sentry field scrubbing against the real payload.
  - Acceptance: Device evidence or explicit unavailable reason; follow `docs/plan.md` §S.2 commands.
  - Notes: Blocked on device crash capture.

- [blocked] iOS compile and UI automation

  - Spec: —
  - Scope: Compile the iOS app and exercise the iOS UI lane when macOS/Xcode tooling is available.
  - Acceptance: Real iOS build/UI evidence; report as blocked on this host, never as passed.
  - Notes: Source `docs/agent/tasks.md`; requires macOS/Xcode.

- [blocked] Pin production app identity

  - Spec: —
  - Scope: Decide and apply the real application ID/name (currently `com.companyname.f1mauiapp`, data folder `User Name`).
  - Acceptance: Owner-approved identity and migration/install plan; no silent data loss.
  - Notes: Source `docs/plan.md` §7. Blocked on owner decision/migration approval.

- [blocked] Remove unused OpenSans fonts

  - Spec: —
  - Scope: Potentially remove unused `Resources/Fonts/OpenSans-*.ttf` and related references.
  - Acceptance: Explicit deletion approval first; build and format checks after removal.
  - Notes: Source `docs/plan.md` §7; repository rules require explicit approval for deletions.

- [blocked] Optional full classification backfill

  - Spec: —
  - Scope: Run the optional 1950→ classification pass (~48 minutes upstream) to fill records coverage.
  - Acceptance: Resumable evidence and no fabricated seasons; owner may choose not to spend upstream quota.
  - Notes: Source `docs/plan.md` §J and `docs/agent/tasks.md`. Blocked/optional data operation.

- [blocked] Data-gap closures with no citable source

  - Spec: —
  - Scope: Paddock PU/penalty tracker (no open source) and circuit corner/DRS metadata (requires hand curation).
  - Acceptance: Only add a screen if a citable open source or approved curated dataset exists; otherwise record the drop.
  - Notes: Source `docs/plan.md` §3/§4 and `docs/research/2026-11-29-dossier-fields.md`. Blocked on source/curation decision.

- [blocked] Ailoha CLI `ui tree`/`ui query` defect

  - Spec: —
  - Scope: Recheck the external Ailoha CLI defect (`[]` results) after an update; use the documented HTTP tree workaround meanwhile.
  - Acceptance: Current CLI evidence; no app workaround that hides the limitation.
  - Notes: Source `docs/agent/tasks.md`; external tool defect, not an app blocker.
