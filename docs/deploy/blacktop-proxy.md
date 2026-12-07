# Deploying the personal gateway

Status (2026-12-06): **owner reports the Worker is set up; hosted checks are pending.** The Worker lives in
`tools/blacktop-proxy` and was previously verified locally against the real providers. A successful `/health` confirms
that the Worker responds, not that its bindings, upstreams or app integration work.

## Why it exists

Three properties, none of which a sideloaded app can have on its own:

1. **The provider key stays on the server.** Blacktop needs `x-api-key`; an app that ships it gives it away.
2. **One cache serves every user.** A weekend timetable fetched once is answered from KV for the next 5–30 minutes to
   everyone, so upstream requests stay near constant while users grow — that is what keeps 7 500/month (250/day)
   viable.
3. **The cache absorbs an outage.** OpenF1 answers `401` for the whole of a live session; the gateway keeps serving
   the last good timetable with `x-cache: STALE` instead of handing the app an error.

## Steps, in order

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

## After deploy

```powershell
curl.exe -s -o NUL -w "%{http_code}`n" https://<name>.<subdomain>.workers.dev/health
curl.exe -s -H "x-proxy-token: <token>" "https://<name>.<subdomain>.workers.dev/v1/weekend?year=2026"
```

After the hosted data route succeeds, set the personal gateway address and token in the app, restart, and verify
that a timetable explicitly reports its source and that a Blacktop schedule offers no replay. Keep the token in
`SecureStorage` on the devices that need it, never in the repo or a screenshot.

## Rollback

`npx wrangler rollback` restores the previous Worker version; `npx wrangler delete` removes it and the KV namespace is
deleted separately with `npx wrangler kv namespace delete --binding BLACKTOP_CACHE`.
