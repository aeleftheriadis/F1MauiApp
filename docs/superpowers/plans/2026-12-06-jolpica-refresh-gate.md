# Jolpica Refresh Gate Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Prevent scheduled refreshes from contacting Jolpica early after a 429, even when completion persistence fails.

**Architecture:** A single internal SQLite-backed Durable Object per environment coordinates the scheduled path. It records an in-progress marker before the first upstream request, then records completion or a cooldown; anonymous reads still go directly to snapshot KV.

**Tech Stack:** JavaScript, Node test runner, Wrangler 4.171.0, Cloudflare Durable Objects and KV.

**Spec:** [Jolpica refresh gate](../specs/2026-12-06-jolpica-refresh-gate-design.md)

## Global Constraints

- Local-only change: no cloud resources, real Jolpica traffic, deployment, repository variables, app changes, staging, commits, or pushes.
- Keep the 72 h snapshot expiry, existing public `/v1` contract and upstream scope, max six requests per hourly run, and at least one second between requests. No public admin surface or auto-expiring lock.

## Review Focus

- Initial storage error: zero upstream calls, even if the coordinator sees no prior cooldown.
- Same-time schedules: only one claims the refresh; never hold a storage gate during network I/O.
- Failed completion after 429: a new coordinator instance still sees pending and declines the next run.
- Persisted cooldown after 429: skip at +1 h, allow at exactly +2 h for `Retry-After: 7200`.
- Missing coordinator binding: scheduled handler fails closed; public reads do not need the binding.

### Task 1: Internal refresh gate

**Files:** `tools/jolpica-cache/src/index.js`, new `tools/jolpica-cache/src/{worker.js,refresh-gate.js}`, `tools/jolpica-cache/{wrangler.toml,README.md}`, `tools/jolpica-cache/test/{worker.test.js,outage-rehearsal.test.mjs}`, `docs/deploy/jolpica-cache.md`. Update the existing loopback fixture if used. Do not edit other Worker configurations.

**Interfaces:** Wrangler's `src/worker.js` re-exports `index.js`'s default Worker and exports `RefreshGate extends DurableObject`; its sole RPC, `run()`, calls `runGatedRefresh(ctx, refresh, clock)` from the runtime-independent `src/refresh-gate.js`. This keeps `cloudflare:workers` out of the Node test graph. Bind `JOLPICA_REFRESH` to the class and use `getByName('jolpica-refresh')` from `scheduled`. The public `fetch` does not use this binding. `refreshSnapshots(kv, fetchUpstream, now, wait, clock)` returns the `notBefore` timestamp in milliseconds on 429 or `0` on ordinary completion; it no longer reads or writes cooldown in snapshot KV.

- [x] Add failing behavior tests to the normal Worker suite. Drive coordinator logic with shared storage and fake upstream. For failed settlement, allow the claim write, return `429` with `Retry-After: 7200`, throw during settlement, simulate restart with a new instance and the same store, and assert `upstreamCalls === 1` after the next tick. For concurrent claims, defer the first fetch and assert `upstreamCalls === 1` before releasing it. For initial read/write failure and a missing binding, assert `upstreamCalls === 0`. Keep the healthy boundary test at `+1 h` and `+2 h` and the real-handler outage/read test.
- [x] Run `npm --prefix tools/jolpica-cache test`; verify the new checks fail for the missing coordination, not unrelated fixture errors.
- [x] Implement the claim using a short `blockConcurrencyWhile` storage section over a single record (`'pending'` or a finite nonnegative millisecond deadline, with absent meaning ready). Persist and await pending before calling `refreshSnapshots`; reject invalid stored state. Await the completion write; let an exception surface to scheduled logs without reopening an ambiguous claim. Build out the Wrangler binding with a `new_sqlite_classes` migration. Keep the checked-in trigger disabled (`crons = []`) and use local fixture invocations only.
- [x] Run `npm --prefix tools/jolpica-cache test`, `git diff --check`, and a local Wrangler binding smoke with a fixture-only config (isolated storage, no network to providers). Confirm the scheduled path resolves the named coordinator and that the public route remains KV-only. This is not evidence about hosted outages, quotas, or rollback.
- [x] Update the runbook with the blocked-state signal and conservative recovery procedure, plus any owner decision needed for a safe hosted unblock. Mark this task locally verified only with concrete evidence; no commit or deployment.

**Local result (2026-12-06):** 17 Worker tests, the fixture-only Wrangler binding smoke, and an independent initial
review plus scoped re-review. No hosted resources, provider traffic, cron, or release activation.
