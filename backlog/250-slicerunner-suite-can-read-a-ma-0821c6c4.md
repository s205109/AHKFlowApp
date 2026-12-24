# 250 - SliceRunner Suite can read a marker before it is complete

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (PowerShell Suite)
- **Difficulty**: moderate
- **Stage**: 1-pickup

## Summary

The fake program in `SliceRunner.Tests.ps1` writes marker files, and the cases read them. A case can read
a marker before its text is complete, and then the case fails although nothing is wrong. This item makes
a marker visible only when it is complete.

## Cause

`Write-Marker` calls `File.WriteAllText`, which creates the file first and writes the text after that.
`Wait-ForPath` waits only until the file exists, and the case then reads it at once. On Windows that read
can fail because the file is in use. On Linux it can return an empty text.

Measured on 2026-12-24. A new process wrote each marker, and a reader looked for it without a pause:

| Way to write the marker | Windows, first read bad | Linux, first read bad |
|---|---|---|
| `WriteAllText`, as now | 25 of 100, for 0.30 ms on average | 19 of 100, for 0.20 ms on average |
| Write to another name, then `File.Move` | 0 of 40 | 0 of 40 |

`Wait-ForPath` looks every 100 ms, and five waits in the Suite read a marker directly after it. So about
1 in 70 runs on Windows and 1 in 100 on Linux can fail in this way. That is an estimate from the table.
Nobody has looked for this failure in the old CI logs.

## User story

As a developer, I want a red `SliceRunner` Suite to mean that something is wrong, so that I do not have to
run it again to find out.

## Acceptance criteria

- [ ] A marker has its final name only when its text is complete.
- [ ] `Stop-MarkedProcess` reads each marker once. A marker that it cannot read does not stop the cleanup of
      the others.
- [ ] The case `The cleanup ends a process only when it has the start time in its marker` fails when the
      cleanup accepts a difference of 100 ms.
- [ ] The same case fails when `Get-StartTime` returns one fixed number for every process.
- [ ] This item records how often a first read is bad after the fix, on Windows and on Linux.
- [ ] No case is skipped or weakened, and no case runs again by itself after a failure.

## Out of scope

- `Test-ProcessGone` and `released.txt` compare only the process number, not the start time. A number that
  Windows uses again could make a good run red. Nobody has seen it happen.
- `Get-GitOutput` in `scripts/worktree-git.common.ps1`.

## Notes / dependencies

- Start this after pull requests 523 (backlog 238) and 524 (backlog 240) are merged. Both change the same
  lines. This branch started before those merges, so merge `main` into it first.
- Found in round 3 of the review of pull request 523, which had two Outside reviews. The item takes optional
  findings 1, 2 and 5 of one review, and optional finding 1 of the other.
- Suggested fix: in `Write-Marker`, write to `"$path.new"`, then call `[System.IO.File]::Move("$path.new", $path)`.
  The cleanup reads only `*.txt` files, so it does not see the `.new` file.
- Suggested change to the case: `$difference = 1`, the smallest step of the marker on both systems. On
  2026-12-24 the case failed with it when the cleanup accepted 100 ms, and passed with the real cleanup.
- Suggested check for a fixed number: assert that the last fields of the two markers in the case differ. The
  case changes the marker text itself, so today it also passes when `Get-StartTime` reads a field that is
  always 0.
- Spec: none — the item is `moderate`
- Plan: to be written at Plan
