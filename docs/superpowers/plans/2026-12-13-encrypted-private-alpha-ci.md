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

[PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24) targets `master`. Keep the final workflow manual,
restricted to `master`, and gated on a calendar no older than 90 minutes. Do not merge the acceptance branch.

## Operational acceptance (in order)

- [x] Step 2 (2026-12-18): [scheduled Actions refresh](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173)
  produced the first verified batch. Anonymous `401` and enrolled `200` confirmed on the live reader.
- [x] Step 3: [run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386) passed on the
  branch-restricted acceptance environment at `556a122`. Downloaded three expected `.age` files: Android APK,
  Windows ZIP and the separately encrypted Windows enrollment key. Only the acceptance branch used a 12-hour
  freshness allowance; the final workflow retains 90 minutes. No local MAUI builds.
- [x] Step 4: Windows and an isolated Android API 36 emulator used separate keys and showed the same 2026 Standings
  snapshot: 25 drivers and 11 teams. The installed APK was not touched. Ailoha is unavailable in Release.
- [x] Step 5: [runbook](../../deploy/jolpica-cache.md#acceptance-record) records the hosted run, native UI evidence,
  and enrollment outcome without credentials.
