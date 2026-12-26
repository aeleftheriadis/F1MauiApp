# Jolpica refresh gate

**Status:** Local design approved 2026-12-06. No approval to provision, deploy, enable a schedule, or alter alpha routing. Extends the [pilot design](2026-12-06-jolpica-alpha-cache-design.md).

> **Production update:** The anonymous reader and Worker schedule below describe the original pilot. [Actions now refreshes the private cache through a separate writer](../plans/2026-12-17-jolpica-actions-cutover.md); the reader cron was removed.

## Decision

Keep anonymous snapshot reads in KV. Put only scheduled refresh coordination in one internal, SQLite-backed Cloudflare Durable Object per environment, with a stable name across restarts and deployments. Continue using the same fixed Jolpica endpoints and bounds: at most six sequential requests per hourly run, at least one second apart, with the same 72 h snapshot expiry. No public refresh, status or unlock route; no app or provider change.

## Alternatives

- **Internal Durable Object (chosen):** Strongly consistent storage can serialize the decision without putting a coordinator on the public read path. Adds one Cloudflare binding and migration; an ambiguous refresh can require operator recovery.
- **Retain fixture-only staging and no real refresh:** No new resource or migration, but the pilot cannot keep snapshots warm from Jolpica. Persisting a deadline in eventual-consistency KV alone is not a substitute: a lost write or stale read can permit an early request.

## Failure contract

Atomically check the prior state and persist an in-progress marker **before** the first upstream request, then release the storage gate before network I/O. Reject another run while pending or before a saved deadline. On an ordinary completion, replace the marker with the resulting deadline (or a ready state). On 429, stop the batch and persist the parsed deadline before another run may claim it. If the run disappears or cannot confirm that write, the marker stays pending. Do not auto-expire a pending marker: an unknown Retry-After can outlast any chosen lease. If the state store cannot be read or the initial marker cannot be committed, skip upstream access. Public reads continue using KV throughout.

Recover only with an operator: pause the affected environment's trigger; confirm that no refresh is running and establish the earliest safe retry from the available throttle record and provider guidance. If the safe time is unknown, leave it paused. Do not expose a public reset, rotate the stable name, or clear storage to resume automatically. Local tests must prove that a new instance sharing the persisted marker cannot make a second upstream call after a failed completion write. Verify hosted behavior only after separate approval.
