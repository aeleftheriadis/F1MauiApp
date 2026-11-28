# GitHub secrets

Everything the workflows read from the repository's settings. Set these at
`github.com/aeleftheriadis/F1MauiApp/settings/secrets/actions`, or from a terminal with the `gh` CLI.

**There is exactly one, and both workflows run without it.** That is the point of `ADR-001`: five of the seven services
this app talks to take no credential at all, so there is nothing else to store.

## The register

| Name | Type | Required? | What it is | What happens without it |
| --- | --- | --- | --- | --- |
| `SENTRY_DSN` | secret | **No** | The DSN of the Sentry project that receives crash reports (`https://<public-key>@o<org>.ingest.sentry.io/<project-id>`) | The build is compiled with no DSN. `Diagnostics` logs `sentry off`, the Settings **CRASH REPORTS** toggle does not appear, and nothing is ever sent — the local log and **Report a problem** still work exactly as before |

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

## Change or remove it

| Want | Do |
| --- | --- |
| Rotate the key | Create a new client key in the Sentry project, `gh secret set SENTRY_DSN` again, release a new build. Old installs keep reporting to the old key until they are replaced |
| Stop reporting entirely | `gh secret remove SENTRY_DSN --repo aeleftheriadis/F1MauiApp`. New builds send nothing; existing installs keep the DSN they were compiled with, which is why the Settings toggle exists for the person holding the device |
| Keep a DSN out of releases but test locally | `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -p:SentryDsn="https://…"` |

Provisioning Sentry itself — creating the project, inbound filters, the client-key rate limit — is in
[`services.md`](services.md#sentry--crash-reporting-optional-off-in-any-build-without-a-dsn).
