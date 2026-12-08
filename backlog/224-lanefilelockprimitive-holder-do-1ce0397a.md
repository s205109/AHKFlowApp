# 224 - LaneFileLockPrimitive holder does not acknowledge acquisition

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (`tests/LaneFileLockPrimitive.Tests.ps1`)
- **Difficulty**: to-be-determined
- **Stage**: 1-pickup

## Summary

`LaneFileLockPrimitive.Tests.ps1` failed twice in CI with the same message: "Holder did not
acknowledge acquisition. stderr: " with an empty stderr. The failing case is "Windows PowerShell 5.1
repeats native cases". It passed on the next attempt both times, with no code change. The cause is
not known. This item finds the cause with evidence, and removes it.

## User story

As a developer, I want the Suite to fail only when the lock primitive is broken, so that a red
`powershell-suites` job is a signal and not a reason to run it again.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.

- [ ] The item names the cause of the failure, with evidence from a run or a reproduction.
- [ ] The case "Windows PowerShell 5.1 repeats native cases" passes in 50 runs in a row, where the
      same number of runs of the old code fails at least once in a stress run that the item describes.
- [ ] The item records how a failure of this kind is now told apart from a real failure of the lock
      primitive.

## Out of scope

- Other flaky Suites. Backlog 216 and 217 fixed two, and backlog 196 lists the other failures.
- Changing the lock primitive itself, unless the cause is in it.

## Notes / dependencies

- Evidence: CI run 42247854240 (2026-11-06) and CI run 44584436752 (2026-11-19). Both failed in the
  job `powershell-suites`, step `Run PowerShell suites`, and both passed on attempt 2. Backlog 196
  lists them in `docs/development/cycle-time-record.md`, under `## After, measures 3 to 5 (backlog 196)`.
- The message comes from `tests/LaneFileLockPrimitive.Tests.ps1:152`, in `Wait-Ready`, after a wait of
  10 seconds for the holder process. The log shows no error from the holder. A slow start on a loaded
  runner is one possible cause. It is not proven.
- Backlog 196 judged the flaky failures at 3.18 per 30 days, against a target of 1 or less. This
  Suite caused 2 of the 5.
- Spec: none — a bug with an unknown cause.
- Plan: none — written at the Plan stage.
