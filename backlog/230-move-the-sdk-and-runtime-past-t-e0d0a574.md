# 230 - Move the SDK and runtime past the December .NET advisories

## Metadata

- **Epic**: CI/CD
- **Type**: Fix
- **Interfaces**: API | CLI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

Two .NET advisories from 2026-12-10 also cover the .NET runtime itself, up to 10.0.15. NuGet audit does not check runtime packs, so restore stays green. But the released CLI carries the runtime of the SDK that builds it, and the API runs on the runtime that App Service provides. Move both to runtime 10.0.16 or later.

## Evidence

- GHSA-jhxf-6qff-p2jg (high) covers `Microsoft.NETCore.App.Runtime.*` from 10.0.0 to 10.0.15. GHSA-rqwp-67g9-2w53 (high) covers `Microsoft.AspNetCore.App.Runtime.*` below 10.0.16. Both have the fix in 10.0.16.
- The CLI is published self-contained: (`scripts/publish-cli.ps1:115`, "--self-contained true"). So `ahkflow-win-x64.zip` carries the runtime pack of the SDK that builds it.
- Before this item, `global.json` pinned SDK 10.0.201 with `rollForward` set to `latestFeature`. The newest SDK on the laptop where this was found, 10.0.400, bundles runtime 10.0.11. That is still inside both ranges.
- The API's App Service names only the major version: (`infra/modules/web.bicep:68`, "linuxFxVersion: 'DOTNETCORE|10.0'"). So the patch level on TEST and PROD is whatever Azure provides.
- Found by the Claude review of pull request #512, finding 3. That pull request fixed the package advisories, which NuGet audit does report.
- The released v0.1.3 CLI carries runtime 10.0.8. Read on 2026-12-11: `gh release download v0.1.3 --repo s205109/AHKFlowApp --pattern ahkflow-win-x64.zip`, extracted, then `COREHOST_TRACE=1 COREHOST_TRACE_VERBOSITY=3 ./ahkflow.exe --help 2>&1 | grep 'Processing package runtimepack'` printed `Processing package runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.8`.
- The CLI that `scripts/publish-cli.ps1` builds under SDK 10.0.405 carries runtime 10.0.16. Read on 2026-12-11. The script ran from the worktree root with the release flags and wrote `ahkflow-win-x64.zip`. In the extracted zip, `COREHOST_TRACE=1 COREHOST_TRACE_VERBOSITY=3 ./ahkflow.exe --help 2>&1 | grep -E 'Invoked apphost|Processing package runtimepack'` printed `--- Invoked apphost [version: 10.0.16 ...]` and `Processing package runtimepack.Microsoft.NETCore.App.Runtime.win-x64/10.0.16`.
- This is the CLI that `release-cli.yml` publishes. The workflow runs the same script from the repository root. Its `setup-dotnet` step installs the newest SDK of channel 10.0, and `global.json` now refuses any SDK below 10.0.405. The CI run on this branch at `e686d428` shows this on Linux. Run 48857435835, job `build-test` on `ubuntu-24.04`, logged `dotnet-install: Installed version is 10.0.405`. The release's `package` job runs on `windows-latest`, and no release has run at this revision. That job uses the same `setup-dotnet` step and the same `global.json`, so it resolves 10.0.405 or later too. This last point is an inference, not a read.
- TEST runs runtime 10.0.16. Read on 2026-12-11 in the API App Service's SSH shell (Azure portal, **Development Tools** > **SSH** > **Go**) with `dotnet --list-runtimes`: `Microsoft.AspNetCore.App 10.0.16` and `Microsoft.NETCore.App 10.0.16`.
- PROD runs runtime 10.0.16. Read on 2026-12-11 the same way: `Microsoft.AspNetCore.App 10.0.16` and `Microsoft.NETCore.App 10.0.16`. Both environments are at 10.0.16, so no follow-up item was needed.

## User story

As a user of the CLI and the web app, I want the shipped .NET runtime to have the fixes for the December advisories so that a known denial-of-service flaw does not reach me.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] `global.json` names an SDK that bundles .NET runtime 10.0.16 or later.
- [x] The CLI that `release-cli.yml` publishes carries runtime 10.0.16 or later, and this item records how that was read.
- [x] This item records the .NET runtime version that the API reports on TEST and on PROD, and that both are 10.0.16 or later, or what was done when one was not.

## Out of scope

- The NuGet package advisories. Pull request #512 fixed those.
- Moving to .NET 11.

## Notes / dependencies

- Found in the Claude review of pull request #512, round 1, finding 3.
- Spec: none — a `moderate` item goes from Pickup to Plan
- Plan: `docs/superpowers/plans/2026-12-11-sdk-and-runtime-past-december-advisories-plan-230.md`
