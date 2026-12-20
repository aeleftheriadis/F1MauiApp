# Encrypted private alpha CI implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: use superpowers:executing-plans. Check off work only against the evidence below.

**Goal:** Build Android and Windows on GitHub Actions and distribute ciphertext plus a separately encrypted device enrollment key.

**Architecture:** A protected Worker preflight must pass before GitHub starts the two MAUI publish jobs. Each runner encrypts its own output before upload. The public release and installed application are unchanged.

**Tech stack:** GitHub Actions, .NET MAUI, Node 24, pinned age release binaries.

**Spec:** [Encrypted private alpha design](../specs/2026-12-13-encrypted-private-alpha-ci-design.md).

## Implementation

- [x] Add `tools/private-alpha/check-worker.test.mjs` first. Exercise anonymous and enrolled status, missing and stale snapshots, and failure without credential disclosure. Implement `tools/private-alpha/check-worker.mjs` against it and rerun.
- [x] Add `.github/workflows/private-alpha.yml` and the checksum-verified `age` installer. Run the syntax check and a real `age` round trip with disposable inputs. Assert that only exact `.age` paths are uploaded and `dotnet publish` jobs do not receive the enrollment secret.
- [x] Document configuration, decryption, enrollment, and rollback in `docs/deploy/jolpica-cache.md`. Ignore repo-local scratch and decoded private-alpha credential names; leave unrelated tracked edits alone.

Open or reopen the PR to `master` only after Steps 2–5 pass. [PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24) was opened too early and closed without deleting the implementation branch.

The final manual workflow must remain restricted to `master`. GitHub requires a `workflow_dispatch` workflow to exist on the default branch. For pre-PR acceptance, use a separate, one-off branch with an exact branch-scoped `push` trigger and environment restriction. Keep the build and encryption steps identical and do not merge the temporary branch or put the enrollment key in a repository-wide secret. Set up that run only after Step 2.

## Operational acceptance (in order)

- [x] Step 2 (owner accepted 2026-12-18): confirmed anonymous `401` and enrolled `200` with a scheduled Actions `fetchedAt` on the canonical Worker. The protected preflight repeats the check with the device key without logging it. **Historical evidence:** the first six-hour schedule run at 08:17 UTC on 2026-12-14 also reported upstream `429`. Anonymous `401` passed; the enrolled calendar still returned `404` at 09:16 UTC. Jolpica #412 recommends fetching from an external IP of one's own; changing the scheduled writer needs approval. Keep the cooldown and freshness gate unchanged. See the [production evidence](../../agent/findings.md#2026-12-13--jolpica-production-refresh-and-observability). The owner reported ineligibility for the [free cloud offers](../../research/2026-12-14-jolpica-free-refresh-host.md#current-decision-free-cloud-offers-unavailable). The 17:39 UTC live preflight still returned anonymous `401`, enrolled `404`; the workstation's anonymous Jolpica calendar returned `200` and passed validation. Paused at the owner's request on 2026-12-14, then reopened for evaluation only when the owner [proposed GitHub Actions](../../research/2026-12-14-jolpica-free-refresh-host.md#github-actions-proposal). The approved [one-off hosted-runner probe](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49351805657) passed at 17:46 UTC (`200`, calendar validated, zero artifacts); the live canonical preflight at 17:45 UTC was still anonymous `401`, enrolled `404`. Owner selected Actions to replace the writer without changing the deployed read Worker. The [external writer](2026-12-14-jolpica-actions-writer.md) passed local checks and the [one-off hosted rehearsal](2026-12-14-jolpica-actions-hosted-rehearsal.md) published to isolated staging. The canonical preflight at 18:35 UTC still returned `401`/`404`. Next: obtain written confirmation from GitHub before using Actions for recurring production refresh, or choose another scheduler and review the [cutover](../specs/2026-12-14-jolpica-actions-production-writer-design.md). No production provisioning, scheduling, or publishing approval implied.

  **2026-12-17 update:** the live Worker now returns anonymous `401` and enrolled `200` for both calendar and standings, with timestamps from `14:17 UTC`. At `16:34 UTC` the calendar was 137 minutes old, so preflight still failed. The owner reaffirmed GitHub Actions as the writer and reported GitHub confirmation. [PR #25](https://github.com/aeleftheriadis/F1MauiApp/pull/25) merged; the old Cloudflare cron was removed at 19:00 UTC and guarded Actions activation is queued after propagation. See the [cutover plan](2026-12-17-jolpica-actions-cutover.md). Verify the first scheduled Actions fill on the canonical reader before Step 3.

  **2026-12-18 update:** [Actions run 50185143173](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173) published overnight. The canonical reader served its calendar and standings with anonymous `401`, enrolled `200`, and matching `fetchedAt` `2026-12-17T23:39:46.099Z`. At 05:48 UTC both were 368 minutes old. The unchanged preflight rejected the calendar at that time. The owner accepted this publication as Step 2 and asked to skip further manual probes. The hosted preflight's 90-minute gate remains unchanged for Step 3. At that checkpoint, the age recipient variable and protected environment were absent.

- [x] Step 3: built Android and Windows on the restricted acceptance branch with the owner's one-off freshness exception. [Run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386) passed all jobs; exactly three downloads contained one expected `.age` file each with a valid age header. No local MAUI builds.

  **2026-12-18 acceptance setup:** exact branch `acceptance/private-alpha-2026-12-18`, local commit `e12c878`;
  actionlint and six preflight tests passed. The `private-alpha-acceptance` environment matches only this branch,
  with `JOLPICA_ALPHA_KEY` visible only to preflight. The public age recipient is configured; the private age
  identity remains under the operator's `%LOCALAPPDATA%/F1MauiApp/private-alpha-acceptance-2026-12-18`.
  The owner then asked to skip the queue. Stopped the local guard before it pushed. Commit `556a122` on the
  same acceptance branch allows at most 12 hours of snapshot age for this run only; auth, timestamp sanity,
  host, encryption, and final manual CI are unchanged. The boundary test failed at 90 minutes and passed at
  12 hours (seven tests total). Pushed the acceptance branch and started [run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386).

- [x] Step 4 (2026-12-18): both Release packages enrolled with separate keys and showed 25 drivers and 11 teams from the Jolpica snapshot. Android ran on the isolated API 36 emulator without touching the owner's install. After the approved digest-only allowlist update, anonymous reads returned `401`, and both keys returned `200` with the same snapshot timestamp. Ailoha is unavailable in Release; [native UI observations and screenshots](../../agent/findings.md#2026-12-18--private-alpha-release-acceptance) record both platforms.
- [x] Step 5 (2026-12-18): recorded the hosted run, encrypted downloads, device enrollment paths, snapshot evidence and Ailoha limitation in the [operator runbook](../../deploy/jolpica-cache.md#acceptance-record). No credentials recorded. After acceptance, the [implementation PR](https://github.com/aeleftheriadis/F1MauiApp/pull/24) reopened against `master` at `246af48`, with no acceptance-only trigger or freshness exception.
