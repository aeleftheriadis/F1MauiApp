# GitHub Actions deployment for both Cloudflare Workers

**Status:** proposed, 2026-12-13; no CI workflow was implemented. The rollout baseline below predates the
[protected Jolpica deployment](../../deploy/jolpica-cache.md#private-alpha-access). Before implementing CI, update
it to preserve the live KV binding, authentication, and hourly trigger rather than re-running first-deploy steps.

## Intent

Give each Worker one stable Cloudflare name and let the owner deploy either one on demand from `master`. The requested end state is an active `f1app-jolpica-cache` with scheduled real refreshes and the alpha app connected to its public HTTPS origin.

## Approach

Use one `workflow_dispatch` workflow with an explicit selector for `blacktop-proxy` or `f1app-jolpica-cache`. Keep PR tests secret-free and test the selected Worker again before deployment. An on-demand workflow avoids production deploys from an unrelated merge; a separate staging clone would add names and state the owner does not want. Use independent deployment jobs or environments so Blacktop and Jolpica can be deployed and rolled back separately.

| Worker | First CI deploy | What stays unchanged |
| --- | --- | --- |
| `blacktop-proxy` | Take over the existing personal Worker after the owner confirms the account, name and current KV binding. | Existing URL, namespace and Cloudflare-side `BLACKTOP_KEY` and `PROXY_TOKEN`. No new clone, credential rotation or public access. |
| `f1app-jolpica-cache` | Use one real KV namespace and the existing SQLite Durable Object migration. Use the same `workers.dev` hostname for first deploy, verification and alpha activation. | No preview URLs, public refresh route, or fabricated results. On first deploy, keep cron and the alpha origin off until the activation gates pass. |

Use a separate GitHub environment per Worker, restricted to `master`, with an account-scoped deployment token and account ID as environment secrets. Only the deploy step gets Cloudflare credentials. Pass Jolpica's real KV ID via an environment variable and validate it before creating the deploy config; never send the local all-zero ID. Use exactly the lockfile versions of Wrangler. Serialize deployments of the same Worker without canceling a running deploy.

## Acceptance and non-goals

- PR CI runs both Worker suites without secrets or deploys. Correct Blacktop's existing test entry point without upgrading dependencies.
- Before any hosted deployment: lint the workflow, run both suites and Wrangler dry runs, and verify selection, branch guard and fail-closed KV validation. Do not commit or push without instruction.
- The first hosted Blacktop check confirms `/health` and auth enforcement; an authenticated upstream check is separate. The first Jolpica deploy verifies the anonymous `404 cache miss`, then follows the [activation sequence below](#jolpica-activation).
- No changes to app code, the release workflow, provider quotas, or hosted resources while preparing CI. The existing alpha release workflow already reads `JOLPICA_CACHE_ORIGIN`.

## Jolpica activation

1. Deploy the one Worker with cron off and the app disconnected. Verify bindings, cache-miss behavior and rollback in the [pilot runbook](../../deploy/jolpica-cache.md).
2. Before enabling upstream requests, approve and verify the private recovery procedure for a pending Durable Object claim. Then do the separately approved, bounded hosted refresh verification: record provider reachability, quota and a successful fill with real data. Enable the normal hourly schedule through CI only after those checks pass. No public refresh or reset endpoint.
3. Point a private verification build at the live HTTPS origin. Use Ailoha on Windows and Android to verify Season, Standings, Archive → Race and direct/local fallback. Once the checks pass, set the public `JOLPICA_CACHE_ORIGIN` repository variable and run the alpha release workflow. The variable is baked into the app at build time; setting it does not change installed builds.
