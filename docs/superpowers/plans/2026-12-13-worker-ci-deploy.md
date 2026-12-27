# Worker CI Deployment Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Test both Workers on pull requests and let the owner deploy either production Worker manually from `master`.

**Architecture:** Keep PR checks credential-free. A separate manual workflow verifies the active and candidate bindings, promotes the exact uploaded version at 100%, and never reconciles Cloudflare triggers.

**Tech Stack:** GitHub Actions, Node 24, Wrangler from each Worker's lockfile, Node's built-in test runner.

**Spec:** [GitHub Actions deployment for both Cloudflare Workers](../specs/2026-12-13-worker-ci-deployment-design.md).

> **Status (2026-12-19): implemented and active.** First hosted deploys were verified 2026-12-18; checkboxes below are historical.

## Global Constraints

- `feature/worker-ci-deploy`, based on merged PR #22. Preserve unrelated local files. No commit/push without a separate explicit request.
- `blacktop-proxy` uses `tools/blacktop-proxy/wrangler.toml`; `f1app-jolpica-cache` uses `tools/jolpica-cache/wrangler.live.toml` only.
- Manual dispatch from `refs/heads/master`, one GitHub environment and one concurrency group per Worker. Never cancel an active deployment.
- Only the deploy step gets `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID` from the selected environment; never copy Worker runtime secrets.
- No trigger changes, live workflow dispatch, GitHub environment setup, release, or app changes as part of implementation.

## Review Focus

- Node 24 rejects Blacktop's current directory argument: test the npm command used by CI, not a bypass.
- Unknown target, wrong ref, missing CI credentials, or invalid/placeholder TOML binding: stop before any remote command.
- Binding drift, mixed active deployment, or missing/mistyped runtime secret: stop before uploading, or before promoting if the candidate is the one that differs.
- Missing/mismatched version-upload record or promotion that fails to put the candidate at 100%: fail, do not report success.
- A live protected response other than the expected `401` is a failed smoke test, not permission to change triggers or automatically restore an older allowlist.

### Task 1: Credential-free PR Workflows

**Modify:** `tools/blacktop-proxy/package.json`. **Create:** `.github/workflows/blacktop-tests.yml`.

**Produces:** `npm --prefix tools/blacktop-proxy test` and the existing analogous Jolpica command on Node 24.

- [x] Run Blacktop's existing test script on Node 24.22.3: expected `MODULE_NOT_FOUND` before the suite. Run `node --test tools/blacktop-proxy/test/policy.test.js` on the same runtime: 13 pass.
- [x] Change Blacktop's npm script to `node --test test/policy.test.js`; do not change the lockfile or Wrangler version.
- [x] Add a standalone Blacktop PR check targeting `master` with checkout, Node `24`, and no install, environment or secrets. Leave the existing `ci.yml` unchanged to avoid unrelated formatting violations.
- [x] Run both npm test commands on Node 24.22.3: Blacktop 13/13, Jolpica 20/20. `actionlint` passed on the new workflow and existing `ci.yml`.

### Task 2: Manual Version-Only Deploy

**Result:** Implemented locally. On Node 24.22.3 the deployment fixture suite passed 17/17; both workflows passed
`actionlint`, and clean lockfile installs passed the two Wrangler dry runs. The first hosted dispatch is not part of
this implementation and still requires the owner's GitHub environment setup and approval.

**Create:** `.github/workflows/deploy-workers.yml`, `tools/cloudflare/deploy-worker.mjs`, `tools/cloudflare/deploy-worker.test.mjs`, and operator instructions in `docs/deploy/ci.md`.

**Consumes:** Task 1's npm scripts. **Produces:** `node tools/cloudflare/deploy-worker.mjs <worker>` in the master-only deployment step, with its Workers dependencies installed from the checked-in lockfile. Pass the workflow input through an environment variable or an allowlisted job selection, not through interpolated shell code.

- [x] Write `node:test` cases against `deployWorker({ worker, ref, accountId, apiToken, readConfig, wrangler, smoke })`: stub dependencies with fixture manifests and explicit call logs. Invalid inputs never call Wrangler. Active drift/mixed traffic/missing `secret_text` stops before `versions upload`. Wrong upload worker/ID, candidate KV or DO mismatch, or missing candidate credential stops before `versions deploy`. A candidate serving 100% runs the correct smoke; wrong final version/status fails the run. Assert success commands never contain `triggers deploy`, bare `wrangler deploy`, or `--secrets-file`.
- [x] Run `node --test tools/cloudflare/deploy-worker.test.mjs`; expected red until the deployment module exists.
- [x] Implement the two-name allowlist and configured KV validation (single expected binding, a 32-digit nonzero hex namespace ID). Read the normalized TOML using each installed Wrangler's `unstable_readConfig({ config })`; no new TOML dependency. Run binary commands with argument arrays. Inspect `deployments status --json` and `versions view <id> --json` for the expected KV binding and required `secret_text` names. Jolpica must also preserve the active `JOLPICA_REFRESH` namespace and `RefreshGate` class. Do not log raw binding metadata or credentials.
- [x] Upload using `versions upload --keep-vars` with an isolated `WRANGLER_OUTPUT_FILE_PATH`. Require one matching `type: version-upload`, `worker_name`, and `version_id` record. Verify candidate bindings before `versions deploy <id>@100% --yes`. Re-read active status and run a bounded smoke check with no credentials or redirects: Blacktop `/health` → 200 and `/v1/weekend?year=<UTC year>` → 401; Jolpica `/v1/<UTC year>/calendar` → 401. On failure surface the failed stage; do not auto-rollback.
- [x] Add a `workflow_dispatch` choice `worker` containing only the two canonical names, `contents: read`, job `if` requiring the master ref and a listed Worker, same-named GitHub environment per Worker, and concurrency `deploy-worker-<worker>` with `cancel-in-progress: false`. Install and test the selected Worker and run deployment-module tests before the credential-bearing step. Give the latter only the selected environment's two Cloudflare secrets.
- [x] Run the fixture tests and `actionlint` on both workflows. Run `versions upload --dry-run` for each checked-in config with lockfile Wrangler; do not upload, promote, or dispatch. Document the two master-only environments, required secret names and operator smoke/rollback policy in `docs/deploy/ci.md`.

**Reconciled 2026-12-26:** the six boxes above are implemented: `tools/cloudflare/deploy-worker.mjs`, its
`deploy-worker.test.mjs` (17/17 passed with `node --test`) and `.github/workflows/deploy-workers.yml` exist and
match the description; the local note at the top of this section records the actionlint and dry-run results.
