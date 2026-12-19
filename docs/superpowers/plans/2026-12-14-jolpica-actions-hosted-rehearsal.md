# Jolpica hosted Actions rehearsal plan

**Approved scope:** one isolated GitHub Actions development/test run. No production changes, recurring schedule, private-alpha build, or enrollment.

- [x] Review the current GitHub Actions terms and record the recurring-production decision separately from the rehearsal.
- [x] In a scratch clone from `origin/master`, create `probe/jolpica-writer-rehearsal-2026-12-14` with only the collector, its existing validated reader/refresh implementation, and an exact-branch one-time workflow. Test with Node 24 and actionlint. No private alpha workflow or artifacts.
- [x] Create staging-only `f1app-jolpica-writer-rehearsal` in Cloudflare with a new KV namespace, independent Durable Object, no cron/preview, and separate random writer and reader keys. Give GitHub only the staging writer key in a new environment restricted to the exact rehearsal branch. Check that unauthenticated writes/read are 401 and the valid reader sees an empty cache before pushing.
- [x] Push only the rehearsal branch, verify one successful run, and verify via HTTPS fresh enrolled calendar and standings (plus wrong-key rejection). A 429 stops publication; no auto-retry or rerun. Use the read key only at the workstation. Record the Actions run, HTTP results and timestamps; confirm zero artifacts.
- [x] Close staging exposure by disabling staging `workers.dev` and the temporary Actions workflow, and removing the sole Actions environment writer secret, without deleting resources or files. Verify default branch, production deployment and existing triggers remain unchanged. Leave Steps 2–5 open unless independently verified in production.

## Result — 2026-12-14

[Hosted run 49361478765](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49361478765) succeeded on attempt 1 at commit `e7c67714dcee6864eda9dc3ec9973e8a2777254e`: 29 tests passed, one real batch published, zero artifacts. Actionlint 1.7.12 passed locally before the push. The staging Worker bound only its own KV and SQLite-backed Durable Object. Its deployment was version `336e46d4-3137-47de-8d56-0e5b04bc7804`.

The first enrolled read returned `404` at 18:33:33 UTC; Cloudflare listed the newly written staging keys. The read-only 18:34:10 UTC recheck returned anonymous `401`, enrolled calendar and standings `200` with `fetchedAt` `2026-12-14T18:33:00.098Z`, and wrong-key write `401` with both snapshots unchanged. [Cloudflare's documented negative KV cache](https://developers.cloudflare.com/kv/concepts/how-kv-works/#consistency) explains why a read immediately after a remote write is not conclusive. No second upstream run was needed. Staging HTTPS returned `404` after shutdown. The production version and trigger snapshots matched before/after; its enrolled calendar still returned `404` at 18:35:17 UTC.

[Terms decision](../../research/2026-12-14-jolpica-free-refresh-host.md#github-actions-proposal): the one-off run was an integration test. Confirm recurring production use with GitHub in writing before scheduling, or choose another scheduler. No change to production, build, enrollment, or the private-alpha PR.
