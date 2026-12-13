# Services

What this app talks to, what each one needs from you, and what to configure before a build is worth shipping.

**The app does not require a backend.** By default it reads providers directly and caches on the device. Sentry and
the two Cloudflare Workers are optional; none is required to use the app.

**2026-12-06:** The owner reports setting up the personal Blacktop Worker and Sentry DSN. Their hosted paths have
not been independently verified as of that date. See the [Jolpica cache runbook](jolpica-cache.md) for the hosted
private-alpha deployment and the outstanding scheduled-refresh check.

---

## The register

| Service | Used for | Account needed? | Cost | Configured in |
| --- | --- | --- | --- | --- |
| **OpenF1** `api.openf1.org/v1` | sessions, telemetry, laps, positions, weather, race control (2023+) | **No** — but a key is required *while a session is live* | free | nothing |
| **Jolpica-F1** `api.jolpi.ca` | calendar, results, qualifying, pit stops, standings, champions (1950+) | **No** | free | nothing |
| **F1 media** `media.formula1.com` | portraits, cars, logos, circuit cards, flags | **No** | free, hotlinked and credited | nothing |
| **Wikimedia Commons** | CC-licensed photographs | **No** | free, attributed | nothing |
| **9 news feeds** | headlines as links | **No** | free | nothing |
| **GitHub** | source, CI, releases, issues | **Yes** — an account and a repo | free for public repos | `.github/workflows/`, `SENTRY_DSN` secret |
| **Sentry** | crash and error reporting **when a build carries a DSN** | **Yes** — free Developer plan | free: 1 user, 5 000 errors/month, 30-day retention | `SENTRY_DSN` repo secret → baked into the build |
| **Cloudflare Workers** (`tools/blacktop-proxy`) | a proxy that would hold a provider key so the app never does | **Yes** — Cloudflare account, only if deployed | free plan: 100 000 requests/day, KV 1 000 writes/day | `wrangler secret put BLACKTOP_KEY` / `PROXY_TOKEN`; owner reports setup, hosted verification pending; off by default |
| **Cloudflare Workers** (`tools/jolpica-cache`) | optional scheduled snapshot cache for Jolpica; no HTTP-triggered upstream reads | **No** user account; operator needs a Cloudflare account | free-tier candidate; verify quotas before activation | `JOLPICA_CACHE_ORIGIN` (HTTPS origin only); the live Worker requires a separately enrolled device key; the public app is not connected |

The direct app data path needs no user account or credential (`ADR-001`).

---

## Sentry — crash reporting (optional, off in any build without a DSN)

The app has no reporting endpoint of its own. `Diagnostics` writes every crash to `logs/app.log`, and forwards the
exception to Sentry **only if** the build was compiled with a DSN (`ADR-028`). No DSN, no reporting — that is the
default for a local build.

### Set it up

1. **Create a project** at `sentry.io` → *Projects* → *Create Project*. Platform **.NET** (the app uses the `Sentry`
   core SDK, not `Sentry.Maui`). Name it something like `f1-companion`. The free **Developer** plan is enough: one
   user, 5 000 errors/month, 30-day lookback.
2. **Copy the DSN** from *Settings → Client Keys (DSN)*. It looks like
   `https://<public-key>@o<org>.ingest.sentry.io/<project-id>`.
3. **Add it as a repository secret** named exactly `SENTRY_DSN` (the full register of secrets is in
   [`secrets.md`](secrets.md)):

   ```bash
   gh secret set SENTRY_DSN --repo aeleftheriadis/F1MauiApp
   # paste the DSN when prompted; it never appears in the repo, the logs, or the workflow file
   ```

   The workflow passes it to all three publishes as `-p:SentryDsn=…`, and `F1App.App.csproj` turns it into an
   `AssemblyMetadata` attribute **only when the property is non-empty**.
4. **Build and release.** A push to `master` (or a `v*` tag) produces a build that can report.

### Verify it works

| Check | Expected |
| --- | --- |
| `logs/app.log` first line | `… INFO diagnostics started · sentry on` — `off` means no DSN reached the build |
| Settings screen | a **CRASH REPORTS** section with a toggle; it is absent in a build without a DSN, because a switch that changes nothing is a lie |
| A real crash | an event appears in the Sentry project within seconds, with a stack trace whose frames carry `%USERPROFILE%` instead of your account name |

Local build with a DSN, without touching the repo secret:

```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -p:SentryDsn="https://…"
```

### What is and is not sent

| Sent | Not sent |
| --- | --- |
| the exception type, message and stack trace | your file paths — every frame's `FileName` is scrubbed to `%USERPROFILE%` |
| app version (`Release`) and build configuration (`Environment`) | the machine name (cleared) |
| platform and OS version, from the SDK | user identity, IP, cookies, request bodies (`SendDefaultPii = false`) |
| nothing at all while the Settings toggle is off | session replays, performance transactions, breadcrumbs from your activity |

The DSN is a **public write key by design** — Sentry documents a visible DSN as not being a vulnerability, because it
grants no read access. The real risk is that somebody who extracts it can send junk to your project and burn the
monthly quota, so:

- add **Inbound Filters** (*Project Settings → Inbound Filters*) for errors you know are noise — filtered events do not
  consume quota;
- set a **rate limit** on the client key (*Client Keys → Rate Limits*), so a flood cannot exhaust the 5 000;
- to rotate, create a new key or project and update the secret; the old DSN stops accepting once disabled, and no code
  change is needed because the value comes from the build.

### When the quota runs out

Past 5 000 errors in a month, Sentry stops accepting new events until the period resets. Nothing in the app changes: the
crash is still in `logs/app.log`, and **Report a problem** still opens a prefilled GitHub issue with that trace. The app
never depends on Sentry being reachable.

---

## GitHub — source, CI, releases, issues

| Item | Value |
| --- | --- |
| Repository | `aeleftheriadis/F1MauiApp` (default branch `master`) |
| Secrets | `SENTRY_DSN` (only one; both workflows run without it) |
| CI | `.github/workflows/ci.yml` — pull requests into `master`: .NET and Jolpica Worker tests, builds, format, live checks compile |
| Releases | `.github/workflows/release-alpha.yml` — push to `master` or a `v*` tag: tests, then Android APK (debug-signed), Windows zip, optional iOS simulator build, published as a **prerelease** |
| Issues | GitHub Issues, five triage labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix` |

Permissions the workflows need: `contents: read` for CI, `contents: write` for the release (to create the release). The
default `GITHUB_TOKEN` covers both; no personal access token is stored.

Nothing else has to be provisioned — and nothing anywhere holds a credential for the five data sources, because none of
them takes one.
