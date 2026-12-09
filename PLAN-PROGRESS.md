- Task 1: done at dd6d403e. Tests: pass. Deferrals: none.
- Task 2: done at 24700ad0. Tests: pass. Deferrals: none.
- Task 3: done at 93f6a934. Tests: pass. Deferrals: none.
- Review round 1, Claude reviewer: three optional findings fixed at 275427b9.

## Failure edge to 4-execute (2026-12-09)

**Red evidence:**

```
Outside review round 1 at 275427b9, tests/LaneFileLockPrimitive.Tests.ps1. (1) Wait-Ready reports end=killed with exit code 0 when the holder exits between its two HasExited checks; Stop-ChildProcess returns without a kill and the caller treats WaitForExit true as a kill. (2) Get-HolderTrace uses File.Exists, which is false for a directory at the trace path, so the report prints trace=none instead of trace=unavailable: with the UnauthorizedAccessException.
```

**Recovery task:** Task 4: make the stall report claim only what it saw. Stop-ChildProcess says whether it sent a kill, and end=killed needs that. Get-HolderTrace opens the file directly, and only a missing file means none. Regression tests first.

- Task 4: done at 4e8cdb57. Tests: pass. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: the Suite under pwsh 7 and the 5.1 child, green, plus a mutation that fails the new case.
- Document: item 224 reading guide updated, boxes ticked.
- Gate green at a527aae7b354faf643a813e5c562c54cbd050a66 except ShowInProgress.Tests.ps1, which fails the same way on origin/main.
