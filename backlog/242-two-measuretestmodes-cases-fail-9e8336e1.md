# 242 - Two MeasureTestModes cases fail on a busy computer

<!-- citation-check:ignore-file -->
<!-- This item cites the lines as they were before the fix, at commit d2908cc2. -->

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suite)
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

Two cases of `tests/MeasureTestModes.Tests.ps1` compare real run times with a fixed limit, so they fail
when the computer is busy. This item gives both cases a clock that the test controls.

## Cause

Both cases run the harness `scripts/measure-test-modes.ps1` in its own process, with a stub in place of
`test-fast.ps1`. The stub sleeps for a requested time. The harness measures the real time around the stub.
That time also holds the start of the stub and every moment in which the process waits for the CPU.

**Case 1, `A slow head is discarded and the median is the flat tail`.** The harness times each run with a
real stopwatch (`scripts/measure-test-modes.ps1:246`, "$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()").
The two counted runs ask for 0.02 s each. The case needs their median below a fixed limit
(`tests/MeasureTestModes.Tests.ps1:576`, "Assert-True ($median -lt 0.3) `"). On a busy computer the time
around the 0.02 s passes 0.3 s. The harness is right, and the case is red.

**Case 2, `The warm-up ceiling caps the runs and never the wait`.** The harness starts another warm-up run
only while the build is younger than the settle time. It reads the real clock for that
(`scripts/measure-test-modes.ps1:710`, "$secondsSinceBuild = ([DateTime]::UtcNow - $buildCompletedAtUtc).TotalSeconds").
The case expects that four warm-up runs of 0.3 s take less than 5 s
(`tests/MeasureTestModes.Tests.ps1:625`, "Assert-True ($calls.Count -eq 5) "). On a busy computer the 5 s end
first. The harness then stops the warm-up runs, as it should, and never reaches the ceiling that the case
is about.

Measured on 2026-12-23 on a computer with 16 logical processors, with only these two cases:

| Load | Case 1 | Case 2 |
|---|---|---|
| None | 1 of 1 passed | 1 of 1 passed |
| 48 busy processes, 6 copies of the cases at a time | 10 of 12 failed, median 0.3 to 0.47 s | 7 of 12 failed |

Case 2 failed in two ways. Once it got 4 calls and not 5. Six times it got 5 calls, but the 5 s had already
passed after the fourth warm-up run, so the harness had no reason to name the ceiling.

## Fix

Both cases now use a test clock. The new fixture function `Use-TestClock` in
`tests/MeasureTestModes.Tests.ps1` edits the copy of the harness that the case runs. In that copy, the
stopwatch, the build age and the wait at the ceiling all use the test clock. Only the sleep of the stub and
the wait of the harness move it. `scripts/measure-test-modes.ps1` itself does not change.

- **Case 1** checks for a median of exactly 0.02 s.
- **Case 2** checks for 4 warm-up runs and 1 counted run, for a wait of exactly 4 s, and for a build age of
  exactly 5 s.

The load test ran the cases while 48 other processes kept 16 logical processors busy:

| Cases | Runs | Case 1 | Case 2 |
|---|---|---|---|
| Old | 15 | 12 failed | 8 failed |
| New | 9 | none failed | none failed |

For 3 runs of each, the old and the new cases ran at the same time, under the same load.

Four broken copies of the harness each fail the right case, and only that one:

| Broken rule | Case that fails | Message |
|---|---|---|
| The counted runs keep the slow head | 1 | `Got 0.6.` |
| The median takes the warm-up runs too | 1 | `Got 0.6.` |
| The harness ignores the ceiling | 2 | `Expected 4 warm-up plus 1 counted run, got 18.` |
| The ceiling also ends the wait | 2 | `Reaching the ceiling must say so` |

One thing is lost. Case 2 was the only case that ran the settle clock on real time. `Use-TestClock` replaces
the real calls, so no case runs them. It fails with a message about the test clock when the harness no longer
holds one of the four texts it replaces. Two of those texts occur more than once in the harness. When only one
place that these cases use changes, the case itself fails, and its message does not name the clock.

## User story

As a developer, I want a red `MeasureTestModes` Suite to mean that the harness is wrong, so that I do not
have to run a Gate again to find out.

## Acceptance criteria

- [x] Both cases pass in every run of a repeatable load test in which the old cases fail.
- [x] Case 1 fails when the harness keeps the slow head.
- [x] Case 2 fails when the harness ignores the ceiling, and when the ceiling also ends the wait.
- [x] Neither case compares a real run time with a fixed number.
- [x] No case is skipped, no case runs again after a failure, and no limit is raised.

## Out of scope

- The 15 second wait in `tests/CoverageRunnerLanes.Tests.ps1`. It has its own task.
- Other cases of the Suite. They compare the harness's output with its own printed runs, or read no times.
- The numbers that the harness reports in a real measurement.

## Notes / dependencies

- Case 1 failed in a Gate run for backlog 238 on 2026-12-23, with a median of 0.34 s. The Suite took 149 s
  against a budget of 64.5 s, while a test run from another worktree was active. The next Gate run on the
  same revision passed.
- Case 2 failed once in three runs of the Suite alone on the same day, with 3 calls.
- Backlog 188 already met case 2 on a GitHub runner, and raised the sleep and the settle time.
- Spec: none. The item is `moderate`.
- Plan: `docs/superpowers/plans/2026-12-23-two-measuretestmodes-cases-fail-on-a-busy-computer-plan-242.md`
