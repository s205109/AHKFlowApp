# 228 - Progress estimate checks fail on a very slow runner

## Metadata

- **Epic**: Test reliability
- **Type**: Fix
- **Interfaces**: none (`tests/Progress.Tests.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

Four checks in the `Progress.Tests.ps1` Suite ask for an exact estimate: (`tests/Progress.Tests.ps1:68`, "remaining ~1m00s"), (`tests/Progress.Tests.ps1:83`, "remaining ~40s"), (`tests/Progress.Tests.ps1:325`, "remaining ~525600m00s") and (`tests/Progress.Tests.ps1:348`, "remaining ~666666m40s"). In each, the unit that starts has history. The module subtracts that unit's running time from its history (`scripts/progress.common.ps1:235`, "$Tracker.History[$unitName] - $Tracker.CurrentWatch.Elapsed.TotalSeconds"). The checks run inside the Suite's own pwsh 7 process, so they are far less exposed than the Windows PowerShell 5.1 check was. But a stall of more than about 0.5 s turns the estimate down by one second, and the required `powershell-suites` job fails. Backlog 226 fixed the same defect in the 5.1 check: it times the print and accepts the total less that time, rounded down, up to the total. The Claude review of PR #509 asked for this item. <!-- citation-check:ignore: backlog 228 changed these checks; the citations record the tree before the fix. -->

## User story

As a developer, I want the Progress estimate checks to give the same result on a fast and a slow runner so that a required check does not turn red for a reason that is not a defect.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [x] The four estimate checks in `tests/Progress.Tests.ps1` pass however long the progress line takes to print.
- [x] A run that delays the print on purpose passes. The result of that run is recorded in the pull request.
- [x] The same delayed run fails against the Suite as it is on `main`, which shows the delay reproduces the defect.

## Out of scope

- Changing how `scripts/progress.common.ps1` estimates the remaining time.
- The Windows PowerShell 5.1 check. Backlog 226 fixed it.

## Notes / dependencies

- Backlog 226 and PR #509 hold the 5.1 fix, and a delay harness that wraps `Format-ProgressDuration` so its first call sleeps. The PR description holds the harness text. An in-process version needs the same wrap in the pwsh 7 process.
- Spec: none — a test fix like backlog 226.
- Plan: `docs/superpowers/plans/2026-12-10-progress-estimate-checks-slow-runner-plan-228.md`
