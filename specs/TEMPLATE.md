# Spec: <title>

Status: draft
Owner: <human>
Created: <yyyy-mm-dd>

## Problem

What problem are we solving, and why now?

## Goals

- 

## Non-Goals

- 

## Current Behavior

Relevant current behavior and likely files/modules, if known.

## Desired Behavior

Target behavior in enough detail that an agent can test it.

## Acceptance Criteria

- [ ] 
- [ ] 
- [ ] 

## Edge Cases

- 

## Suggested Approach

Optional guidance, likely files, trade-offs, rejected alternatives.

## Testing Plan

Run the repository PR gate from `.github/workflows/ci.yml` and `.github/workflows/blacktop-tests.yml`:

```bash
# .NET core: build, tests, and format check
dotnet restore src/F1App.Domain/F1App.Domain.csproj
dotnet restore src/F1App.Telemetry/F1App.Telemetry.csproj
dotnet restore src/F1App.Visuals/F1App.Visuals.csproj
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet restore tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj
dotnet build src/F1App.Domain/F1App.Domain.csproj -c Release --no-restore
dotnet build src/F1App.Telemetry/F1App.Telemetry.csproj -c Release --no-restore
dotnet build src/F1App.Visuals/F1App.Visuals.csproj -c Release --no-restore
dotnet build tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --no-restore
dotnet build tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --no-restore
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --no-build --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes

# Worker suites
npm --prefix tools/jolpica-cache test
npm --prefix tools/blacktop-proxy test
node --test tools/cloudflare/deploy-worker.test.mjs

# Compile every live check; do not run network probes
for script in tools/*.cs; do dotnet build "$script" -v quiet; done

# MAUI app compile gates (workloads must be installed)
dotnet workload restore src/F1App.App/F1App.App.csproj
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
```

Do not run deploy, publish, release, live-provider probes, or opt-in Appium suites as part of default validation; add spec-specific manual checks only when required.

## Documentation Updates

Docs, README sections, examples, or comments that should change.

## Risks / Open Questions

- 
