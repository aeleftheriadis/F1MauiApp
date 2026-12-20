# Secrets

Every credential this project can involve, where it lives, and whether it exists at all. There are three separate
places, and mixing them up is the usual mistake:

| Where | What lives there | Needed today? |
| --- | --- | --- |
| **GitHub Actions secrets** | values the workflows inject into a build | one, optional |
| **Cloudflare Worker secrets** | values a deployed proxy holds so the app never can | two, only if you deploy the proxy (`tools/blacktop-proxy`) |
| **API keys** | provider keys for the data sources | **none** — the five data sources take no key; the only two providers that ask for one (OpenF1 while a session is live, Blacktop) are not wired |

Nothing is stored on the device except the user's own preferences, and no credential is ever written to source.

## GitHub Actions secrets

Set these at `github.com/aeleftheriadis/F1MauiApp/settings/secrets/actions`, or from a terminal with the `gh` CLI.

**SENTRY_DSN is optional, and both workflows run without it.** Android packaging also requires the stable signing
keystore secrets below; without them the Android build job fails before publishing.

| Name | Type | Required? | What it is | What happens without it |
| --- | --- | --- | --- | --- |
| `SENTRY_DSN` | secret | **No** | The DSN of the Sentry project that receives crash reports (`https://<public-key>@o<org>.ingest.sentry.io/<project-id>`) | The build is compiled with no DSN. `Diagnostics` logs `sentry off`, the Settings **CRASH REPORTS** toggle does not appear, and nothing is ever sent — the local log and **Report a problem** still work exactly as before |

### Android signing secrets — required for Android packaging

The Android builds in `private-alpha.yml` and `release-alpha.yml` use one stable signing key so APKs can update in
place. Store the keystore and passwords outside the repo and GitHub; losing the keystore means existing installs
cannot be updated. Add these four **repository secrets**:

| Name | What it is |
| --- | --- |
| `ANDROID_KEYSTORE_BASE64` | Base64 of the PKCS#12/JKS signing keystore |
| `ANDROID_KEYSTORE_PASSWORD` | Keystore password |
| `ANDROID_KEY_ALIAS` | Key alias inside the keystore |
| `ANDROID_KEY_PASSWORD` | Key password |

Generate a key once (on a machine you control), then encode the keystore before setting the secrets:

```powershell
keytool -genkeypair -v -keystore f1app-android.p12 -storetype PKCS12 `
  -alias f1app -keyalg RSA -keysize 4096 -validity 10000 `
  -dname "CN=F1 Telemetry, O=F1Telemetry, C=GR"

[Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\path\to\f1app-android.p12")) |
  Set-Content -Encoding ascii .\android-keystore.b64
gh secret set ANDROID_KEYSTORE_BASE64 --repo aeleftheriadis/F1MauiApp < .\android-keystore.b64
Remove-Item .\android-keystore.b64
gh secret set ANDROID_KEYSTORE_PASSWORD --repo aeleftheriadis/F1MauiApp
gh secret set ANDROID_KEY_ALIAS --repo aeleftheriadis/F1MauiApp
gh secret set ANDROID_KEY_PASSWORD --repo aeleftheriadis/F1MauiApp
```

Keep `.jks`, `.keystore`, `.p12` and password files out of Git (`.gitignore` excludes those extensions and
`/.private-alpha/`). Environment-scoped Worker/private-alpha secrets (`JOLPICA_ALPHA_KEY`, `JOLPICA_WRITER_KEY`, etc.)
are documented in the [private-alpha runbook](jolpica-cache.md#4-build-and-download-the-encrypted-private-alpha) and
[CI runbook](ci.md).

Nothing else is needed:

- no `GITHUB_TOKEN` to add — the default one is issued per run, and `.github/workflows/` declares only the permissions it
  uses (`contents: read` for CI, `contents: write` to create a release);
- no NuGet or Azure Artifacts credential — every package comes from public nuget.org, and central package management
  pins them in `Directory.Packages.props`;
- no OpenF1, Jolpica, Wikimedia or news-feed key — none of those providers takes one.

## Set it

```bash
# prompts for the value, so it never lands in your shell history
gh secret set SENTRY_DSN --repo aeleftheriadis/F1MauiApp
```

Or non-interactively from a file (delete the file afterwards):

```bash
gh secret set SENTRY_DSN --repo aeleftheriadis/F1MauiApp < ~/.sentry-dsn
rm ~/.sentry-dsn
```

## Verify it

```bash
gh secret list --repo aeleftheriadis/F1MauiApp     # SENTRY_DSN, updated <today>
```

A secret's value cannot be read back — that is the feature. To prove the value reached a build, check the app rather than
the secret:

| Check | Expected |
| --- | --- |
| first line of `logs/app.log` in app data | `… INFO diagnostics started · sentry on` |
| Settings screen | a **CRASH REPORTS** section; absent means the build had no DSN |
| one real crash | an event in the Sentry project, with `%USERPROFILE%` where your account name used to be in the frames |

Nothing in the workflows echoes the value, and `-p:SentryDsn=…` is passed to `dotnet publish` on the three build jobs;
a secret that has not been set expands to an empty string, which the csproj's `Condition` turns into *no attribute at
all* — not an empty DSN the SDK would reject.

## Cloudflare Worker secrets — only if you deploy the proxy

`tools/blacktop-proxy` is a Worker that holds a provider key so the app never has to (`BlacktopClient` sends
`x-proxy-token` instead of `x-api-key` when a proxy is configured). It is **verified locally and not deployed**, and the
app uses no provider that needs it — so today these secrets exist only after you choose to deploy it. Deployment steps:
[`blacktop-proxy.md`](blacktop-proxy.md).

| Name | Put it with | What it is | Without it |
| --- | --- | --- | --- |
| `BLACKTOP_KEY` | `npx wrangler secret put BLACKTOP_KEY` | the upstream provider key the Worker adds to its own requests | upstream calls fail; the Worker cannot serve anything |
| `PROXY_TOKEN` | `npx wrangler secret put PROXY_TOKEN` | a long random string **you** generate; the app's proof it is allowed to use your Worker | every request without the header gets `401` — the Worker is not an open proxy |
| `BLACKTOP_CACHE` | `wrangler.toml` → `[[kv_namespaces]] id` | the KV namespace binding, **not a secret** but it must be created and its id pasted in | `wrangler deploy` refuses to start |

Generate the token rather than inventing one:

```bash
node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"
```

Verify after deploying (the Worker prints its URL):

```bash
curl -s -o /dev/null -w "%{http_code}
" https://<name>.<subdomain>.workers.dev/health          # 200
curl -s -o /dev/null -w "%{http_code}
" https://<name>.<subdomain>.workers.dev/v1/weekend      # 401 without the token
```

Rotate with `npx wrangler secret put PROXY_TOKEN`; roll back code with `npx wrangler rollback`; remove everything with
`npx wrangler delete`. **These are never GitHub secrets** — they belong to the Worker. If the app is ever wired to a
proxy, the token must not be baked into a released build either: it is a personal token, so it belongs in a field the
user fills in, not in `AssemblyMetadata`.

## API keys — none, and why

| Provider | Key? | Note |
| --- | --- | --- |
| OpenF1, Jolpica, F1 media, Wikimedia Commons, news feeds | **none** | anonymous, no account, no card — `ADR-001` |
| OpenF1 **during a live session** | a key, measured 2026-11-28 | every `/v1` call answered `401` during the Qatar weekend ("restricted to authenticated users until the session ends", with a Stripe link) and `200` anonymously hours earlier. Deliberately **not wired**: a sideloaded app cannot hold it, and the tier is paid |
| Blacktop (`api.ocblacktop.com`) | `x-api-key` | why it is not a candidate, and the one route that would keep the key off the device: the Worker above |

So there is nothing to paste into CI for data. If a live-session key or a paid tier ever becomes acceptable, the only
compliant shape is the one already built for Blacktop: key on a server, a token in the client, cache in front.

## Change or remove it

| Want | Do |
| --- | --- |
| Rotate the key | Create a new client key in the Sentry project, `gh secret set SENTRY_DSN` again, release a new build. Old installs keep reporting to the old key until they are replaced |
| Stop reporting entirely | `gh secret remove SENTRY_DSN --repo aeleftheriadis/F1MauiApp`. New builds send nothing; existing installs keep the DSN they were compiled with, which is why the Settings toggle exists for the person holding the device |
| Keep a DSN out of releases but test locally | `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -p:SentryDsn="https://…"` |

Provisioning Sentry itself — creating the project, inbound filters, the client-key rate limit — is in
[`services.md`](services.md#sentry--crash-reporting-optional-off-in-any-build-without-a-dsn).
