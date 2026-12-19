# Deploying the personal gateway

**Status (2026-12-18): the personal Worker is deployed.** The deployment run verified `blacktop-proxy` at 100%.
Live `/health` returned `200`; `/v1/weekend?year=2026` and `/f1/events?year=2026` returned `401` without a token.
These checks do not prove authenticated upstream access or app integration. The remaining step for this deployment is
[verify and configure it](#verify-and-configure-the-existing-gateway), not recreate it.

## Why it exists

Three properties, none of which a sideloaded app can have on its own:

1. **The provider key stays on the server.** Blacktop needs `x-api-key`; an app that ships it gives it away.
2. **One cache serves your devices.** A fetched weekend timetable is answered from KV for the next 5–30 minutes,
   conserving the measured free-plan request budget.
3. **The cache absorbs an outage.** OpenF1 answers `401` for the whole of a live session; the gateway keeps serving
   the last good timetable with `x-cache: STALE` instead of handing the app an error.

## Initial setup for a new personal Worker

```powershell
cd tools/blacktop-proxy
npm install
npx --yes wrangler@4.169.0 login          # browser OAuth; --browser=false, --device, --use-keyring exist
npx --yes wrangler@4.169.0 whoami         # confirm the account

npx wrangler kv namespace create BLACKTOP_CACHE
#   -> paste the printed id into wrangler.toml where REPLACE_WITH_YOUR_KV_NAMESPACE_ID sits

npx wrangler secret put BLACKTOP_KEY      # the ocblacktop.com key
npx wrangler secret put PROXY_TOKEN       # long random string; node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"

npm run deploy                            # prints https://<name>.<subdomain>.workers.dev
```

Free plan: 100 000 requests/day, no card, no cold start. KV: 100 000 reads/day, **1 000 writes/day** — a cache fill
costs two writes (payload + monthly counter), so ~250 fills/day is the ceiling the deployment should stay under.

## Verify and configure the existing gateway

1. Keep `BLACKTOP_KEY` (the provider key) and `PROXY_TOKEN` (the personal gateway token) as **Cloudflare Worker
   secrets**. The app needs only the gateway URL and `PROXY_TOKEN`. Neither is the Jolpica enrollment key. For local
   acceptance runs, the owner's gateway values are read in memory from the Visual Studio user-secrets store; they are
   never copied into GitHub or this deploy document.
2. With the gateway token, make one HTTPS request to `/f1/events?year=<current-year>` using the `x-proxy-token`
   header. This is the route the app's Blacktop client uses. Expect `200` and a populated event schedule. Read
   `x-cache`: a hit proves the authenticated cache path, not a fresh provider request. Do not put the token in
   command-line arguments, logs, or screenshots. If the check fails, diagnose before redeploying or rotating keys.
3. On your own phone, open **More → Settings → Gateway (optional)**, enter
   `https://blacktop-proxy.f1mauiapp.workers.dev` and the gateway token, then fully restart the app. In Weekend,
   OpenF1 still takes priority. When OpenF1 cannot supply a timetable, verify the Blacktop source label (`· source Blacktop · this timetable is timings only`), the
   published session times, and that replay is not offered for those sessions. If OpenF1 is working, the fallback
   has not been exercised. Use Windows and Android when recording app acceptance.

The proxy is optional and personal. Leave it unconfigured for distributed builds. It does not unlock live
telemetry, lap charts, or other paid Blacktop endpoints, and it is separate from the private Jolpica cache.
For a later approved Worker code rollout, use the [manual GitHub workflow](ci.md#deploy-workersyml--on-demand-cloudflare-deploys).

## Rollback

`npx wrangler rollback` restores the previous Worker version; `npx wrangler delete` removes it and the KV namespace is
deleted separately with `npx wrangler kv namespace delete --binding BLACKTOP_CACHE`.
