# 224 - LaneFileLockPrimitive holder does not acknowledge acquisition

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (`tests/LaneFileLockPrimitive.Tests.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

`LaneFileLockPrimitive.Tests.ps1` failed three times in CI with the same message: "Holder did not
acknowledge acquisition. stderr: " with an empty stderr. The failing case is "Windows PowerShell 5.1
repeats native cases". Each time, the next attempt passed with no code change. The cause is not
known, and about 2,000 runs on hosted runners did not reproduce it (see **Investigation**). This
item makes a stalled holder report what it was doing, so that the next CI failure names the cause.
A follow-up item removes the cause.

## User story

As a developer, I want a stalled holder to report what it was doing, so that the next failure names
its cause and nobody mistakes it for a broken lock primitive.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [x] When a holder has not printed `READY` within 10 seconds, the Suite fails with a message that
      starts "Holder did not acknowledge acquisition" and carries a `HOLDER-STALL` report. The report
      says whether `READY` came late or never, whether the holder is alive, its CPU time, its threads,
      its stderr, and the last step it reached: script started, files opened, or `READY` written. A
      case in the Suite forces both outcomes, under pwsh and under Windows PowerShell 5.1.
- [x] A follow-up item in `backlog/blocked/` waits for the first CI failure that carries a
      `HOLDER-STALL` report. That item names the cause from the report and removes it.
- [x] The item records how a failure of this kind is now told apart from a real failure of the lock
      primitive.

### Criteria changed at Design (2026-12-08)

The human chose "instrument, then wait" after the investigation below. Two criteria of the filed
item were replaced:

- "The item names the cause of the failure, with evidence from a run or a reproduction." No run
  reproduced the fault, so the cause cannot be named yet. The follow-up item carries this.
- "The case passes in 50 runs in a row, where the same number of runs of the old code fails at
  least once in a stress run." The old code passed about 2,000 runs on hosted runners, so no stress
  run that fails it is known.

## Out of scope

- Other flaky Suites. Backlog 216 and 217 fixed two, and backlog 196 lists the other failures.
- Changing the lock primitive itself, unless the cause is in it.

## Notes / dependencies

- Evidence: CI run 42247854240 (2026-11-06) and CI run 44584436752 (2026-11-19). Both failed in the
  job `powershell-suites`, step `Run PowerShell suites`, and both passed on attempt 2. Backlog 196
  lists them in `docs/development/cycle-time-record.md`, under `## After, measures 3 to 5 (backlog 196)`.
- The message comes from `Wait-Ready`, after a wait of 10 seconds for the holder process
  (`tests/LaneFileLockPrimitive.Tests.ps1:317`, "Holder did not acknowledge acquisition within $ReadyMs ms."). Before backlog 224, the message ended "stderr:" and nothing else. The log shows no error from the holder. A slow start on a loaded
  runner is one possible cause. It is not proven.
- Backlog 196 judged the flaky failures at 3.18 per 30 days, against a target of 1 or less. This
  Suite caused 2 of the 5.
- Follow-up: backlog 225 (`backlog/blocked/225-name-and-remove-the-lanefileloc-d6136e93.md`),
  filed in pull request 508. It waits for the first CI failure that carries a `HOLDER-STALL` report.
- Spec: none — a bug with an unknown cause.
- Plan: `docs/superpowers/plans/2026-12-08-report-the-lane-holder-stall-plan-224.md`

## Investigation (2-design, 2026-12-08)

The cause is still not known. The fault did not reproduce in about 2,000 runs on hosted runners.

### What the three failures share

- A third failure has the same message: CI run 47199752342 (2026-12-03), job 144588404107,
  attempt 1, on a pull request.
- In all three, the failing holder is the first one that the Windows PowerShell 5.1 child starts.
  The call sits outside any case (`tests/LaneFileLockPrimitive.Tests.ps1:437`, "$holder = Start-Holder $paths").
  The other five holders in the same run never failed.
- The runner was not slow overall. The 2026-12-03 run took 17.0 s. The median of 99 recent runs is
  7.6 s. So the run lost about the 10-second wait and nothing more.
- The empty stderr proves nothing. `Get-Stderr` returns text only after the holder closes stderr
  (`tests/LaneFileLockPrimitive.Tests.ps1:171`, "function Get-Stderr($Child) {"). A holder that is
  still alive always shows an empty stderr.

### What was ruled out

- **CPU load.** On a 16-thread laptop, 80 copies of the Suite (16 at once) and 96 instrumented
  copies (24 at once) all passed. Under that load the pwsh holders got closest to the limit: 8.7 s
  at most. The 5.1 holders reached 3.0 s at most. In CI only a 5.1 holder ever failed.
- **A cold module analysis cache.** With a new, empty `PSModuleAnalysisCachePath`, a 5.1 holder took
  750 ms, against about 400 ms with a warm cache.
- **The neighbour Suites.** The schedule runs the longest Suite first, so passing runs have the same
  neighbours as failing ones.
- **Another Suite killing the holder.** Every Suite kills only a process ID it started itself. A
  killed holder would also end with "Holder exited before acquisition acknowledgement".

### The stress runs on hosted runners

A throwaway workflow on the branch `fix/wt-exp-lane-holder-probe` ran the Suite on `windows-latest`.
It started each Suite the way the Suite runner does
(`scripts/powershell-suites.common.ps1:301`, "$output = & $HostExe -NoProfile -File $Path 2>&1 | Out-String"). An instrumented copy
stamped each holder step into a trace file: script start, files opened, `READY` written. On a late
holder it also recorded the holder's threads and the processes started in the 30 s before.

| Round | Run | What ran | Runs | Late holders |
|---|---|---|---|---|
| 1 | 48131831249 | Instrumented Suite alone, 4 at once, 3 runners | 900 | 0 |
| 2 | 48135203023 | Full `run-powershell-suites.ps1`, instrumented Suite in its slot and in a loop beside it, 4 runners | 423 | 0 |
| 3 | 48139191846 | As round 2, with the original Suite, 6 runners | 670 | 0 |

At the CI rate of 2 to 3 failures in 100 runs, round 3 alone should have shown more than 10. In
round 1, the slowest of 2,700 holders under Windows PowerShell 5.1 took 1.4 s, against the 10 s
limit.

So the trigger is not in this Suite, and not in the full Suite run on a fresh hosted runner. It is
outside anything these rounds reproduced: for example, load on the host machine under the runner.

## How to read a holder stall

A failure of this kind now carries a report: the message starts "Holder did not acknowledge
acquisition within 10000 ms." and holds `HOLDER-STALL|<outcome>|...`. The holder stamps each step
into a trace file. The report lists the stamps and names the last one as `lastStep=`.

### What each stamp proves

- `started`: the holder ran the first lines of the Suite.
- `files-opened`: both opens returned, so this holder held both lock files.
- `ready-written`: the holder flushed `READY` to its output.
- A missing stamp proves nothing by itself. It means only that no stamp was seen. Either the step
  was not reached, or the stamp's own write failed. A failed write shows in the holder's stderr as
  `TRACE-WRITE-FAILED|<step>|<message>`. The holder goes on after it, so a failed stamp never fails
  the Suite by itself.
- A failure of the lock primitive can still look like a stall. An open that hangs, instead of
  failing, leaves the holder `stuck` before `files-opened`. Only `files-opened` rules out the open.

### What each outcome means

- `HOLDER-STALL|slow`: `READY` came after the limit. The holder was slow. `files-opened` shows the
  open worked.
- `HOLDER-STALL|exited`: no `READY`, and the holder exited. Read its stderr. Treat it as a real
  failure until the stderr says otherwise.
- `HOLDER-STALL|output-closed`: the holder's output ended, but its exit was not confirmed within
  1 second. Read stderr and `end=`. Treat it as a real failure until they say otherwise.
- `HOLDER-STALL|read-failed`: the parent could not read the holder's output. `firstLine` holds the
  read error. Nothing is known about the holder's own output. Look at the parent's read side.
- `HOLDER-STALL|unexpected-output`: the holder printed another first line. `firstLine` holds it
  after the prefix `line:`. Read it and stderr. Treat it as a real failure until they say
  otherwise.
- `HOLDER-STALL|stuck` with `lastStep=none` or `lastStep=started`: the open was not seen to return.
  The stall may be in the host's start or in the open. Treat it as a possible failure of the lock
  primitive. Compare `cpuMs` and the thread waits with a slow report.
- `stuck` with `lastStep=files-opened`: both opens returned, so the open worked. The report does
  not show whether `READY` was flushed. The holder may have flushed it and then failed, or been
  killed, before its `ready-written` stamp. Read stderr and `end=`.
- `stuck` with `lastStep=ready-written`: the holder wrote `READY`, and the parent did not read it.
  The open worked. Look at the parent's read side.

### The other fields

- A stall of the first holder happens outside any case. Windows PowerShell 5.1 then wraps the error
  in stderr at about 106 characters, which can split a field such as `lastStep=`. The same report
  also appears unbroken on one line that starts `SUITE-ERROR|`. Search the log for that line.
- `end=` says how the holder ended: `exited` by itself, `kill-sent` by the report,
  `kill-timed-out`, or `kill-failed: <error>`. `kill-sent` means the report sent a kill and then saw
  the exit. It does not prove that the kill caused the exit: a holder can exit by itself just before
  the kill call. A holder that the report found already gone shows `exited`. A failed kill call never
  hides an exit that the report confirmed.
- Any field with `unavailable:` could not be read. The rest of the report still stands. Only a
  missing trace file shows `trace=none`. A trace file that exists but cannot be read shows
  `trace=unavailable:` with the error.
- Each step carries its time after the holder process started, so a slow start shows as a large
  `started@` value.
- `CLEANUP-ERROR|<message>` after a stall: the cleanup failed too. The stall is still the error that
  ended the run. Fix the stall first.
- The stamps add two small file writes before `READY`. The hosted runs showed no stall with or
  without them (423 and 670 runs), so nothing shows that they change the failure rate.
