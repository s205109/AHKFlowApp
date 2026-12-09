# 226 - Fix the Progress test that fails on a slow CI runner

## Metadata

- **Epic**: Developer workflow
- **Type**: Fix
- **Interfaces**: CLI
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

Before this fix, the Windows PowerShell 5.1 check in `tests/Progress.Tests.ps1` asked for exactly `remaining ~12s`, after a history of 12 s. The module subtracts the elapsed time of the running unit from that history (`scripts/progress.common.ps1:235`, "$Tracker.History[$unitName] - $Tracker.CurrentWatch.Elapsed.TotalSeconds"). On a loaded CI runner the line took about 1 s to print. The Windows PowerShell 5.1 check then saw `[1/1] unit  elapsed 1s  remaining ~11s` and failed with "History was not read". This happened in CI run 48199244679, on a branch that does not change this test. The test runs in the required `powershell-suites` jobs, so one failure means a red required check and a rerun.

## User story

As a developer, I want the Progress test to give the same result on a fast and a slow runner so that a required check does not turn red for a reason that is not a defect.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [x] The Windows PowerShell 5.1 test in `tests/Progress.Tests.ps1` passes however long the progress line takes to print.
- [x] A run that delays the print on purpose, for example by several seconds, passes. The result of that run is recorded in the pull request.
- [x] The same delayed run fails against the test as it is on `main`, which shows the delay reproduces the defect.

## Out of scope

- Changing how `scripts/progress.common.ps1` estimates the remaining time. The subtraction at line 235 is correct behavior.

## Notes / dependencies

- Failing run: CI run 48199244679, check `powershell-suites`, Windows PowerShell 5.1.
- Spec: none — a small test fix
- Plan: `docs/superpowers/plans/2026-12-09-progress-test-on-a-slow-runner-plan-226.md`
