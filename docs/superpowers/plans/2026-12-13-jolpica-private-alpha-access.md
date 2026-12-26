# Jolpica private-alpha access implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reduce anonymous access to the private-alpha Jolpica Worker without shipping a credential or claiming app identity.

**Architecture:** Authorize HTTP before KV; keep scheduled execution, Blacktop and direct-provider fallback separate. Store operator-provisioned credentials only on enrolled devices and enforce TLS and exact-origin routing. Play attestation is a future workstream in the design, not an alpha shortcut.

**Tech Stack:** Cloudflare Workers, Node's test runner, .NET MAUI SecureStorage and xUnit.

**Spec:** [Worker access: private alpha and Play attestation](../specs/2026-12-13-worker-access-design.md).

**Original handoff:** Local implementation, Windows/Android rehearsal and protected production deploy are recorded in the
[task ledger](../../agent/tasks.md). Hosted scheduled fill and authorized HTTP 200 were then open; the production KV was
replaced with owner approval after Cloudflare rejected the old binding.

> **Status (2026-12-19): implemented and deployed.** Hosted scheduled fill and authorized HTTP 200 were verified; Play attestation remains deferred. Checkboxes below are historical.

## Global constraints

Do not change live endpoints, secrets, CI, provider quotas or release settings while implementing. No keys in builds, logs, screenshots or commits. No commit/push without explicit instruction. Verify Settings and data/fallback on Windows and Android with Ailoha using non-production credentials and inspect screenshots from both targets.

## Task 1 — Worker read authorization

**Files:** `tools/jolpica-cache/src/index.js`, `test/worker.test.js`, `test/outage-rehearsal.test.mjs` and `test/wrangler-smoke-fixture.js` under `tools/jolpica-cache/`.

- [ ] Add failing tests: `HTTP rejects a missing, malformed, unknown or revoked key without touching KV` (401, zero reads); `invalid key digest configuration denies HTTP access` (503, zero reads); `enrolled key reads the existing snapshot` (200, same envelope and provenance). Reject oversized values and malformed allowlist entries. Cover two independent keys and removing one without breaking the other. Keep the scheduled-fill and outage acceptance tests using dummy credentials for public reads only.
- [ ] Run `npm --prefix tools/jolpica-cache test` and verify the new rejection tests fail against the current anonymous handler.
- [ ] Read `JOLPICA_ALPHA_KEY_DIGESTS` as a JSON array of 64-digit lowercase hex SHA-256 digests, deny empty/invalid config, and admit only `Authorization: Bearer <43-character base64url key>` matching a configured digest. Use platform crypto, do not log submitted values, and reject before passing the request to `readSnapshot`. Keep `scheduled` unchanged.
- [ ] Rerun the Worker suite and local Wrangler scheduled smoke: authorized GET switches from cold 404 to 200 after the scheduled event, and unauthorized GET returns 401 on either side. Use isolated local KV and fake upstream data.

## Task 2 — Enroll the alpha app and preserve fallback

**Files:** `src/F1App.Telemetry/Providers/JolpicaSnapshotClient.cs`, `tests/F1App.Telemetry.Tests/JolpicaSnapshotTests.cs`, `src/F1App.App/MauiProgram.cs`, and the existing Settings page/view model under `src/F1App.App/Features/Settings/`. Put secure read/write/clear in the app layer, not Telemetry.

- [ ] Add failing transport tests: `MissingEnrollment_DoesNotCallWorker`, `WorkerCredential_OnlySentToExpectedHttpsOrigin`, and `UnauthorizedWorker_FallsBackOnceWithoutCredential`. Assert request URI, exact bearer header on the dedicated Worker client, no auth header on upstream and no Worker attempt on absent key, storage failure, wrong origin or out-of-scope year. Preserve caller-cancellation and no-redirect behavior.
- [ ] Build the transport around a required async key lookup for the configured origin. Carry a validated key only on the dedicated Worker request, reject any computed URI outside that origin, and keep lookup plus transport inside the existing two-second budget. Leave direct provider clients and mappings unchanged. Test stubs always use dummy keys.
- [ ] When a valid cache origin is set, add a masked entry with explicit Save and Clear actions and a key-free status. Store asynchronously in `SecureStorage` as a record tied to that origin. Never read a saved secret back into the entry; denial, cleared state, storage error and wrong origin cannot enable Worker access. Bind the dedicated HTTP handler with redirects and cookies disabled.
- [ ] Run `dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release`; check changed-code diagnostics. Build and verify on Windows and Android. Ailoha scenarios: no key/direct, save/authorized snapshot, wrong or revoked key/direct, and clear/direct. Use non-production keys and capture only masked/no-key UI. Record checks and any blocked platform in `docs/agent/findings.md`.

## Task 3 — Rollout rehearsal and handoff

**Files:** `docs/deploy/jolpica-cache.md`, `docs/agent/tasks.md`, `docs/agent/findings.md`.

- [ ] Document out-of-band random key issuance, digest-only configuration, one-key revocation, strict cutover and authenticated rollback. Keep the existing cron when only Worker code/credentials are updated, and verify scheduled refresh independently of HTTP access.
- [ ] Record local and private-device evidence. Request approval for hosted changes; the deployment must start with a verified configuration and preserve the same Worker name, KV and Durable Object. Post-cutover acceptance is an authorized 200, anonymous and revoked 401, a new scheduled `fetchedAt`, and no alternate ingress that bypasses auth.
- [ ] Leave the Play attestation work open. Do not label the alpha mechanism as app identity or wire the public alpha release to a private key.
