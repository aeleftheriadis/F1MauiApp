# GitHub Actions Jolpica cutover plan

> Execute in order. This plan tracks the production cutover prerequisite to private-alpha Steps 2–5; its local checks do not satisfy Step 2.

**Goal:** Replace the Cloudflare cron writer with GitHub Actions at `02:17`, `08:17`, `14:17`, and `20:17 UTC` while keeping the deployed read Worker, credentials and app contract unchanged.

**Spec:** [Separate writer design](../specs/2026-12-14-jolpica-actions-production-writer-design.md). The owner reaffirmed GitHub Actions on 2026-12-17. [The isolated Actions rehearsal](2026-12-14-jolpica-actions-hosted-rehearsal.md) already passed; no further staging run is needed for an unchanged collector. The [terms review](../../research/2026-12-14-jolpica-free-refresh-host.md#github-actions-proposal) did not establish written clearance for recurring runtime use. Separate approval to ship to `master` and activate is not assumed; record any GitHub clarification before activation.

> **Cutover complete.** The owner reported GitHub confirmation. Actions replaced Cloudflare cron; the reader served the batch from scheduled run `50185143173` on both enrolled routes (`200`, anonymous `401`).
> [Private-alpha Steps 2–5](2026-12-13-encrypted-private-alpha-ci.md#operational-acceptance-in-order) were accepted on 2026-12-18.
> The [freshness check](../../agent/findings.md#2026-12-19--preflight-freshness-window-aligned-with-schedule) changed to 72 hours and passed on 2026-12-19 ([ledger](../../agent/tasks.md)). The 90-minute gate below is historical.

## Prepare

- [x] Add `.github/workflows/jolpica-refresh.yml`: one scheduled `master` job, repository variable `JOLPICA_ACTIONS_REFRESH_ENABLED` must equal `true`, only first attempt, pinned actions, concurrency serializes runs, dedicated `jolpica-refresh` environment, no upload. The collector gets only its dedicated writer key; the canonical reader/enrollment secret and deployment API token are not needed.
- [x] Add `tools/jolpica-cache/wrangler.writer.live.toml`: separate production writer name, canonical KV only, separate unpublished Durable Object, no cron/preview, no routes other than workers.dev, no live reader deployment. Validate Node 24 tests, actionlint, and Wrangler dry-run with the locked tools. Check the existing production trigger config with read-only `--dry-run --show-diff`.

**Local evidence (2026-12-17):** actionlint 1.7.12 passed, 35 Node 24.22.3 tests passed, and Wrangler 4.173.1 dry-run bundled only the external writer with the expected KV binding. The production trigger dry run reported no changes. The GitHub enable variable and production environment do not exist. The owner approved a disabled PR only. [PR #25](https://github.com/aeleftheriadis/F1MauiApp/pull/25) is open to `master` at `110c1ac`. On its isolated `master`-based checkout, 29/29 cache tests, actionlint, and the writer dry-run passed. No deploy or activation.

## Activate and verify

**2026-12-17 activation checkpoint:** The owner requested activation. PR #25 is open and its checks passed.
GitHub confirmation for recurring live cache refresh is still missing, the enable flag is off, and the existing
cron is unchanged. Canonical preflight failed at 18:52 UTC with a 274-minute-old calendar (limit: 90 minutes).
The owner then reported receiving GitHub's confirmation and directed us to proceed. No private correspondence
is stored in the repository.

**Cutover in progress (19:02 UTC):** PR #25 merged at `7ce1c96`. The separate writer was deployed, its protected
secret names and `master` restriction were verified, and unauthorized POST returned `401`. Cloudflare Analytics
showed the final `14:17` invocation succeeded, with all five snapshots written. The old cron was removed at
`19:00:21.531 UTC`; the reader's deployment and anonymous `401` are unchanged. The one-shot activation guard passed
its read-only check and is queued for `19:16:21.531 UTC`. It rechecks triggers, reader version, workflow and secret
scope, then creates the enable flag only if still absent. The intended first Actions tick is `20:17 UTC`.

**Verified 2026-12-18:** `activation.txt` in `C:/Users/eleft/AppData/Local/Temp/f1-jolpica-prod-cutover.d1MLQasL`
records enablement at `2026-12-17T19:16:34.597Z`; GitHub confirms the flag is true. The [first observed scheduled run](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173)
published a batch at `23:39 UTC`, with zero artifacts. Both canonical enrolled routes returned `200` with that
run's timestamp, and anonymous reads stayed `401`. At verification the snapshot was 368 minutes old, so the
separate private-alpha freshness gate remains open. Do not infer the scheduler is punctual from this one run.
[PR #26](https://github.com/aeleftheriadis/F1MauiApp/pull/26) separately landed the reader configuration on
`master` at `4e2e689`: `wrangler.live.toml` now matches the empty live cron. No trigger sync was needed.

1. Review and merge a standalone workflow PR from `master` with only the collector, writer, prerequisites and cache-refresh workflow; keep private-alpha PR #24 separate. Before merging, verify repository variable `JOLPICA_ACTIONS_REFRESH_ENABLED` is unset or `false`. GitHub runs scheduled workflows only from the default branch. Grant the dedicated environment only the exact `master` branch; set the random 32-byte base64url `JOLPICA_WRITER_KEY` only in that environment. Keep the corresponding SHA-256 digest only as the new writer's `JOLPICA_WRITER_KEY_DIGEST` Cloudflare secret. Never use a reader key or an account-wide token in Actions.
2. Deploy only the separate writer under its own name with the validated KV binding. Check anonymous writer POST `401`, no preview or cron, and unchanged production reader version, hostname and enrollment. Keep the Actions enable variable off. Never use an authenticated claim as a smoke test: it would create a pending lock.
3. Confirm the old schedule's last run and any `Retry-After` have settled; stop if state cannot be established. Approve an isolated trigger-only update and preview it: only the old cron should be removed. Use the existing read Worker config with the `crons` array emptied in a cutover copy for that operation, not a code deployment; then record the disabled trigger in the checked-in live read config. Wait for [Cloudflare propagation (up to 15 minutes)](https://developers.cloudflare.com/workers/configuration/cron-triggers/). Confirm there is no in-flight old run. Only then enable the repository variable. Never have two active writers.
4. Observe the first scheduled Actions run. Require `published` and zero artifacts; confirm canonical anonymous `401`, enrolled calendar and standings `200`, matching timestamps from that run, and calendar age under 90 minutes. An initial KV miss may be a cached negative lookup; recheck reads without rerunning the collector. Only then move to the [private-alpha build and device plan](2026-12-13-encrypted-private-alpha-ci.md).
5. Rollback: disable the repository variable and workflow first; verify the collector and writer have settled and any throttle deadline has elapsed before restoring the old cron. For an ambiguous claim, disable writer ingress and investigate before restoring either scheduler. Do not clear the Durable Object or wipe KV to force a retry. GitHub may delay/drop scheduled runs or suspend a public-repo schedule after inactivity: monitor run outcomes and snapshot age separately.
