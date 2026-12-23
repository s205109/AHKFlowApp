# 238 - Two PowerShell suites fail once on CI

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suites)
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

`WorktreeLocalDevSetup.Tests.ps1` and `SliceRunner.Tests.ps1` each failed once on GitHub Actions on
2026-12-23. The pull requests under test changed no file that these Suites load. This item finds the
cause of both failures and fixes them.

## User story

As a developer, I want a red check to mean that my change is wrong, so that I do not have to run a job
again to find out.

## Acceptance criteria

- [ ] This item states the cause of each failure with a citation of the line. Where a cause is not
      proven, it says so.
- [ ] When git prints nothing during the worktree setup, the error names the git command, its exit
      code and its error text.
- [ ] Each fix has a test or a repeatable proof that fails without the fix.
- [ ] No test is skipped or weakened, and no Suite runs again by itself after a failure.

## Out of scope

- The `ObjectDisposedException` crashes in the runs 51319787390 (`MeasureTestModes`) and 49123355326
  (`SliceRunner`), unless they turn out to have the same cause.

## Notes / dependencies

- **Failure 1**, `WorktreeLocalDevSetup.Tests.ps1`: run 51377951979, attempt 1, job 158739838572, commit
  `7c985001`. The case "a suffixed item number is recorded, not dropped" ended at
  (`tests/WorktreeLocalDevSetup.Tests.ps1:738`, "& $setupScript -RepoRoot $wtPath -Quiet") with
  `You cannot call a method on a null-valued expression.` Attempt 2 on the same commit passed.
- Likely cause of failure 1, not proven: git printed nothing. The scripts call `.Trim()` on the output
  of git and hide its error text:
  - (`scripts/setup-worktree-local-dev.ps1:295`, "rev-parse --abbrev-ref HEAD 2>$null).Trim()")
  - (`scripts/setup-worktree-local-dev.ps1:576`, "rev-parse --abbrev-ref HEAD 2>$null).Trim()")
  - (`scripts/worktree-git.common.ps1:7`, "rev-parse $Kind 2>$null).Trim()")
- The log does not show which call it was, or why git printed nothing.
- **Failure 2**, `SliceRunner.Tests.ps1`: run 51372086519, job `powershell-suites-1`, commit `2733d162`. The
  case "On Windows every process of a Slice is in its job" failed with `Process 2788 is not in the job.`
  The check is at (`tests/SliceRunner.Tests.ps1:697`, "::IsProcessInJob((Get-Process -Id $id).Handle").
  The cause is unknown.
- Both Suites passed in the next CI run, and in the local Gate of the same day.
- GitHub keeps the logs for 90 days, so until about 2027-03-23.
- `backlog/done/137-powershell-worktree-suites-fail-13b421fb.md` found the same error text in another
  worktree Suite. The cause there was a file that a test read too early.
- Spec: none yet
- Plan: none yet
