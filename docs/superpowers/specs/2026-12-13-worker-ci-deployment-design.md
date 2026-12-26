# GitHub Actions deployment for both Cloudflare Workers

**Status:** manual CI handoff verified 2026-12-18. The [task ledger](../../agent/tasks.md) records hosted deployments
for Blacktop (`49123060669`) and Jolpica (`49130103171`). [Scheduled refresh](../plans/2026-12-17-jolpica-actions-cutover.md) is separate.

## Intent

Keep one production name per Worker and let the owner deploy either one on demand from `master`. The existing
protected Jolpica Worker, hourly UTC trigger and replacement production KV are the starting point. App rollout and
retirement of the disabled rehearsal Worker are separate.

## Approach

Use one `workflow_dispatch` workflow with an explicit selector for `blacktop-proxy` or `f1app-jolpica-cache`. Keep PR tests secret-free and test the selected Worker again before deployment. An on-demand workflow avoids production deploys from an unrelated merge; a separate staging clone would add names and state the owner does not want. Use independent deployment jobs or environments so Blacktop and Jolpica can be deployed and rolled back separately.

Use a version-only rollout: run `wrangler versions upload`, inspect the uploaded version, then promote that
version at 100% with `wrangler versions deploy`. Do not run `triggers deploy`. A single `wrangler deploy` is simpler,
but it also reconciles triggers and promotes before an explicit binding check. Automatic merge-to-deploy is out of
scope because the owner chose manual dispatch. See [Cloudflare versions and deployments][cf-versions].

| Worker | Checked-in Wrangler config | Required bindings to preserve |
| --- | --- | --- |
| `blacktop-proxy` | `tools/blacktop-proxy/wrangler.toml` | `BLACKTOP_CACHE`, `BLACKTOP_KEY`, `PROXY_TOKEN` |
| `f1app-jolpica-cache` | `tools/jolpica-cache/wrangler.live.toml` | replacement production `JOLPICA_CACHE`, original `JOLPICA_REFRESH`, `JOLPICA_ALPHA_KEY_DIGESTS` |

Use a [separate GitHub environment per Worker][gh-environments], restricted to `master`. Require the workflow's
ref to be `refs/heads/master` too. Only the deployment step gets an account-scoped Cloudflare deployment token and
account ID from the selected environment; test jobs need no secrets. Do not copy runtime secrets into GitHub or
pass `--secrets-file`; preserve existing variables with `--keep-vars` and verify secret names and types, not values.
The checked-in config is the source of the expected KV binding; compare against the active and candidate versions
and stop for drift. Never upload the local Jolpica config or target the rehearsal Worker. Use the lockfile versions
of Wrangler and serialize deployments of the same Worker without canceling a running deploy.

## Acceptance and non-goals

- PR CI runs both Worker suites without secrets or deploys. Correct Blacktop's Node 24 test entry point without
  upgrading dependencies.
- Before any hosted deployment: lint the workflow, run both suites and Wrangler dry runs, and verify target
  selection, branch guard and fail-closed binding validation. Do not commit or push without instruction.
- After promotion, confirm the expected version serves 100% and check Blacktop `/health` (`200`) plus a protected
  data route (`401` without credentials), or a Jolpica calendar GET (`401` without credentials). Authenticated
  Blacktop upstream reads and active Jolpica cache-fill checks are separate. Do not roll Jolpica back to its
  former anonymous version or roll back an allowlist that would re-enable a revoked key.
- Do not change app code, the release workflow, routes, cron, provider quotas or hosted resources while preparing CI.
  The existing alpha release workflow already reads `JOLPICA_CACHE_ORIGIN`; leave it unset for public builds.
- The [Jolpica runbook](../../deploy/jolpica-cache.md) tracks independent app enrollment, scheduled-fill verification,
  rehearsal cleanup and pending-claim recovery. None of these is triggered by CI setup.

[cf-versions]: https://developers.cloudflare.com/workers/versions-and-deployments/
[gh-environments]: https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments
