# 238 - Two PowerShell suites fail once on CI

<!-- citation-check:ignore-file -->
<!-- This item cites the lines as they were before the fix. -->

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suites)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

`WorktreeLocalDevSetup.Tests.ps1` and `SliceRunner.Tests.ps1` each failed once on GitHub Actions on
2026-12-23. The pull requests under test changed no file that these Suites load. This item finds the
cause of both failures and fixes them.

## Cause

**Failure 2 is explained.** The check reads the handle of a temporary object:
(`tests/SliceRunner.Tests.ps1:697`, "::IsProcessInJob((Get-Process -Id $id).Handle"). Nothing holds that
`Process` object after `.Handle` returns. When the .NET garbage collector removes it, .NET closes the
handle. `IsProcessInJob` then gets a closed handle and returns false with Win32 error 6, invalid handle.
The test throws the return value away, so `$inJob` keeps its start value `$false`. The message then
blames the job. Measured on 2026-12-23, with a process that was in the job every time:

| Shape of the check | Wrong answers |
|---|---|
| Temporary object, a collection forced before the call | 20 of 20, all with error 6 |
| Object held in a variable, a collection forced before the call | 0 of 20 |
| Line 697 unchanged, another thread collecting all the time | 124 of 775 |

The log of the failed run does not record a garbage collection. So the measurement proves that the line
can fail in this way, and that it gives this exact message. It does not prove the moment in that run.

**Failure 1 is half explained.** Git printed nothing, and the script called `.Trim()` on that. A run of
the real setup script with one `rev-parse` call silenced gives the same text as the CI log, and the same
position, for each of the six calls tried. So the log cannot say which call it was.

**Why git printed nothing is not proven.** Plain load does not explain it: 3116 calls from four workers
gave no empty answer. One possible cause was found. The cleanup of the other Suite ends processes by a
number that it reads from a file: (`tests/SliceRunner.Tests.ps1:364`, "if ($id) { Stop-Process -Id $id -Force").
By then the process has often exited, and Windows gives its number to a new process.

- Both Suites ran at the same time in the failed job. `SliceRunner` ended about 5 seconds after
  `WorktreeLocalDevSetup`.
- Under load, Windows used a process number again after 7.7 seconds (median of 724 cases).
- A git that another process ends in this way prints nothing, has exit code -1, and gives this exact
  error text in PowerShell.
- Against it: in three recorded runs of the Suite, none of the 129 numbers belonged to another process.
  So this is rare, and nobody has seen it happen.

This cleanup is a defect in any case. It can end a program that the Suite did not start.

## Fix

- **Failure 1:** the setup now asks git through `Get-GitOutput` in `scripts/worktree-git.common.ps1`. When
  git gives no answer, the error names the command, the exit code and git's error text. The setup also
  stops when `git worktree list` gives no answer. Before, it read that as "no other worktree", so it could
  hand out ports that are in use.
- **The possible cause of failure 1:** each marker in `SliceRunner.Tests.ps1` now holds the start time of its
  process. The cleanup ends a process only when it has that start time. On Linux the marker holds the
  number of the kernel, because .NET gives each reader a value that differs by a few milliseconds.
  This does not prove that the cleanup caused failure 1. If git prints nothing
  again, the exit code in the error helps to tell: a process that another process ends in this way has
  exit code -1.
- **Failure 2:** the check holds the `Process` object while it asks Windows, and it fails when Windows gives
  no answer. It forces a garbage collection first, so a lost handle fails on every run.

## User story

As a developer, I want a red check to mean that my change is wrong, so that I do not have to run a job
again to find out.

## Acceptance criteria

- [x] This item states the cause of each failure with a citation of the line. Where a cause is not
      proven, it says so.
- [x] When git prints nothing during the worktree setup, the error names the git command, its exit
      code and its error text.
- [x] Each fix has a test or a repeatable proof that fails without the fix.
- [x] No test is skipped or weakened, and no Suite runs again by itself after a failure.

## Out of scope

- The `ObjectDisposedException` crashes in the runs 51319787390 (`MeasureTestModes`) and 49123355326
  (`SliceRunner`), unless they turn out to have the same cause.

## Notes / dependencies

- **Failure 1**, `WorktreeLocalDevSetup.Tests.ps1`: run 51377951979, attempt 1, job 158739838572, commit
  `7c985001`. The case "a suffixed item number is recorded, not dropped" ended at
  (`tests/WorktreeLocalDevSetup.Tests.ps1:738`, "& $setupScript -RepoRoot $wtPath -Quiet") with
  `You cannot call a method on a null-valued expression.` Attempt 2 on the same commit passed.
- The scripts call `.Trim()` on the output of git and hide its error text:
  - (`scripts/setup-worktree-local-dev.ps1:295`, "rev-parse --abbrev-ref HEAD 2>$null).Trim()")
  - (`scripts/setup-worktree-local-dev.ps1:576`, "rev-parse --abbrev-ref HEAD 2>$null).Trim()")
  - (`scripts/worktree-git.common.ps1:7`, "rev-parse $Kind 2>$null).Trim()")
- **Failure 2**, `SliceRunner.Tests.ps1`: run 51372086519, job `powershell-suites-1`, commit `2733d162`. The
  case "On Windows every process of a Slice is in its job" failed with `Process 2788 is not in the job.`
  The check is at (`tests/SliceRunner.Tests.ps1:697`, "::IsProcessInJob((Get-Process -Id $id).Handle").
- Both Suites passed in the next CI run, and in the local Gate of the same day.
- GitHub keeps the logs for 90 days, so until about 2027-03-23.
- `backlog/done/137-powershell-worktree-suites-fail-13b421fb.md` found the same error text in another
  worktree Suite. The cause there was a file that a test read too early.
- Spec: none. The item is `moderate`.
- Plan: `docs/superpowers/plans/2026-12-23-two-powershell-suites-fail-once-on-ci-plan-238.md`
