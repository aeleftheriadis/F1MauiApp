# Jolpica External Writer Implementation Plan

> **For agentic workers:** Use executing-plans and test-driven-development. Checkboxes track local implementation, not operational acceptance.

**Goal:** Prove a GitHub Actions-compatible collector can refresh the private cache without changing the existing read Worker.

**Architecture:** Reuse `refreshSnapshots` with an in-memory sink; send one validated settlement to a separate authenticated Worker. A Durable Object owns one persistent claim and validates the whole settlement before writing to KV with the existing schema and TTL.

**Tech stack:** Node 24, Cloudflare Workers/KV/Durable Objects, existing Wrangler lockfile.

**Spec:** [Production writer cutover](../specs/2026-12-14-jolpica-actions-production-writer-design.md).

## Global constraints

Do not deploy, configure real secrets, write production KV, change the reader or its trigger, or enable an Actions schedule in this local implementation. GitHub's terms say Actions access and use are for development and testing; do not treat a successful hosted probe as permission to operate a recurring live collector. No additional dependencies.

## Tasks

- [x] Write `test/external-writer.test.js` before implementing. Prove wrong-key requests never reach storage, an authorized round trip works with the reader, a mismatched batch writes nothing, 429 honors the persisted deadline, and interrupted or failed settlements block new claims. Run the focused suite and capture red.
- [x] Implement the claim, validation and settlement in `src/external-writer.js`, HTTP/DO wiring in `src/writer-worker.js`, and `wrangler.writer.local.toml` with a placeholder-only KV binding. Allow only known snapshot categories; derive season, keys, rounds, expiry and timestamp in the writer. Any uncertain write leaves the claim locked.
- [x] Implement `src/external-collector.js`. Reuse upstream pacing, limits and validation; no upstream request before a claim and no partial publication after 429. Provide a Node entry point for a future protected rehearsal. Do not add a production workflow or secret until permitted. Validate the Node contract and perform a local Workerd round trip.
- [x] Run the complete Jolpica and private alpha Node suites, Wrangler writer dry run, and `git diff --check`. Record negative and positive results and keep operational Step 2 open until canonical HTTPS meets the freshness gate.

**2026-12-14 outcome:** 35 tests passed on Node 24.22.3. Workerd returned enrolled `200` for both calendar and standings from the local cache. The production preflight still returned enrolled `404`, so this checklist does not mark any operational step complete. [Evidence](../../agent/findings.md#2026-12-13--jolpica-production-refresh-and-observability).

**Workspace ruling:** Use the existing dedicated feature checkout for additive files and the ledger; the uncommitted `redirect: 'manual'` fix there is part of the baseline. Do not stage, commit, reset, or alter unrelated changes. There is no production deployment approval in this local plan.
