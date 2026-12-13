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

Submit the reviewed implementation as a PR to `master` without dispatching the workflow before Step 2.

## Operational acceptance (in order)

- [ ] Step 2: confirm anonymous `401` and enrolled `200` with a fresh scheduled `fetchedAt` on the canonical Worker. The protected preflight repeats the check with the device key without logging it. **Blocked:** 17:33 UTC on 2026-12-13, authorized calendar and standings were both `404 cache miss`.
- [ ] Step 3: after merge and environment setup, dispatch the private workflow. Verify the three downloadable files are ciphertext. No local MAUI builds.
- [ ] Step 4: decrypt privately, exercise Android and Windows enrollment and Standings, and keep the owner's Android install intact if the signer differs. Record Ailoha evidence or state what is blocked.
- [ ] Step 5: record the hosted run ID, verification evidence, and enrollment outcome without keys. A written runbook alone is not device or hosted verification.
