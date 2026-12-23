# 240 - SliceRunner stop cases count ended Linux processes

<!-- citation-check:ignore-file -->
<!-- The citations show the code before the fix, at 34df1cdc. -->

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suites and the Slice runner)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

On Linux, `SliceRunner.Tests.ps1` counts a process that has ended as one that still runs. So two of its
stop cases fail there. The Slice runner has the opposite mistake: it can take a process that still
runs for one that has ended. This item gives both one shared rule that is right.

## Cause

On Linux, a process that has ended stays visible until its parent has waited for it. Such a process is a
**zombie**, and `ps` shows it with the state `Z`.

**The Suite counts a zombie as running.** It asks only `Get-Process`, and `Get-Process` returns a zombie
too. A small probe showed that: `state: Z Get-Process finds it: True`. The case then writes the number of
an ended process to `released.txt`:
(`tests/SliceRunner.Tests.ps1:581`, "if ($null -ne (Get-Process -Id $id -ErrorAction SilentlyContinue)) { $running.Add"). The
runner had returned correctly, and the case fails with a message such as `released.txt: '954 930'`.
Measured on 2026-12-23 in Linux containers with a real init process: in 8 of 8 full runs, at least one of
the two cases failed.

**The runner takes every `Z` for ended.** (`scripts/slice-runner.common.ps1:432`, "if ($fields[2].StartsWith('Z')) { continue }").
The manual of `ps` says that `Z` is "Also shown for a still-running multi-threaded process whose main
thread has exited" (man7, ps(1)). `ps` then adds the letter `l`, which means multi-threaded. So the runner
could release the test-run lock while such a process still runs. Nobody has seen that happen.

The difference is easy to measure. A PowerShell process started a child and ended, 25 times. In 21 runs
there was a moment in which the process was a `Z` and still owned its child. In every one of those moments
it had two or more threads.

## Fix

- **The rule:** `Test-AhkFlowEndedState` in `scripts/slice-runner.common.ps1` counts a process as ended when
  `ps` shows `Z` without the letter `l`. The runner uses it, so the stop waits until the last thread has
  ended.
- **The Suite:** `Test-ProcessRunning` in `tests/SliceRunner.Tests.ps1` uses the same function on Linux. On
  Windows it asks `Get-Process`, as before.
- **Measured after the fix:** 8 of 8 full runs on Linux passed, and one full run on Windows. A copy of the
  runner whose stop ends nothing still fails seven cases on Linux.
- **After the review:** the case for an ended process passes its path to the shell as an argument. Before, it
  failed when the temporary folder had a space or a quote in its name. It now always uses such a folder.

## User story

As a developer who runs the Suites on Linux, I want a red case to mean that a process really still runs, so
that I do not have to run the Suite again to find out.

## Acceptance criteria

- [x] On Linux, the Suite counts a zombie with no other thread as ended, and a case shows it.
- [x] The runner counts a `Z` process that still has other threads as running, and a case shows it. That case
      runs on Windows too, because CI runs this Suite only there.
- [x] The Suite and the runner decide this with the same function.
- [x] The full Suite passes in eight container runs in a row on Linux, and it passes on Windows.
- [x] No case is skipped or weakened, and nothing runs again by itself after a failure.

## Out of scope

- The Linux program `kill` refuses a low process group number: the numbers up to 88 that were tried failed,
  and 104 and higher worked. It prints its usage text and ends with exit code 1. The runner hides that
  (`scripts/slice-runner.common.ps1:467`, "& kill -s KILL -- ('-' + [string]$Owner.GroupId) 2>$null"), and then the stop never
  ends. It needs a system with fewer than about 100 processes started, such as a container that starts the
  runner directly.
- `LanePool.Tests.ps1` also asks only `Get-Process` after a cleanup. Nobody has seen that case fail.

## Notes / dependencies

- Found while working on item 238. This branch is stacked on the branch of
  [pull request 523](https://github.com/s205109/AHKFlowApp/pull/523), because both change
  `tests/SliceRunner.Tests.ps1`. Merge that one first.
- CI has never failed this way, because it never runs this Suite on Linux. The three Suite jobs run on
  `windows-latest`.
- Spec: none. The item is `moderate`.
- Plan: `docs/superpowers/plans/2026-12-23-slicerunner-stop-cases-count-ended-linux-processes-plan-240.md`.
