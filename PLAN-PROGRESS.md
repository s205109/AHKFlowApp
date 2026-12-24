- Task 1, the runner waits for a process whose threads still run: done at 590b142a. Tests: pass. Deferrals: none.
  - Before the fix: `FAIL  A process whose main thread ended still counts while another thread runs`, `Got: 100`, exit code 1.
  - Windows PowerShell 5.1 gives the same answers from `Test-AhkFlowEndedState`: ended = Z, Zs.
- Task 2, the Suite uses the runner's rule: done at 97212e9c. Tests: pass. Deferrals: none.
  - Before the fix, on Linux: `The ended child (770) counts as running.`, exit code 1.
  - Eight full runs on Linux, at most four at the same time: exit code 0 and 31 cases passed in each. They took 37, 39, 40, 40, 45, 48, 48 and 48 seconds.
  - One full run on Windows: `All SliceRunner cases passed.`, exit code 0.
  - Mutation, a stop that ends nothing, on Linux: seven cases fail, and `released.txt` names the running processes. So the new check still sees them.
- Simplify: nothing to simplify.
- Verify: `SliceRunner` on Windows and on Linux, all green. The Gate runs the other Suites that load the runner.
- Document: item 240 has a Fix section and ticked boxes. No guide describes the changed code.
- Gate green at 071fea26.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Outside review, round 1. Required 1: the Linux case for an ended process in tests/SliceRunner.Tests.ps1 fails when the temporary folder has a space or a single quote in its name. Repeated in a Linux container with TMPDIR set to each name: Timed out waiting for child.txt, exit code 1. Before item 240 the Suite passed with a space.
```

**Recovery task:** Task R1: the case starts its shell with separate arguments, and it uses a folder with a space and a quote in its name. Task R2: merge the branch of item 238, which changed the cleanup in the same Suite.

- Task R2, the branch of item 238 merged: done at 680068c1. Tests: pass. Deferrals: none.
  - The merged cleanup case uses `Test-ProcessRunning` on this branch, so an ended Linux process does not count as running there either.
- Task R1, the case for an ended Linux process works in any temporary folder: done at 32977b19. Tests: pass. Deferrals: none.
  - Before the fix, on Linux: `Timed out waiting for: /tmp/slice-runner-<id>/it's a folder/child.txt`, exit code 1.
  - After the merge and the fix, on Linux: 6 of 6 full runs passed with 31 cases each. Three more runs passed with a temporary folder that has a space, a quote, and both in its name.
  - One full run on Windows: `All SliceRunner cases passed.`, exit code 0.
- Simplify: the case no longer writes a script file.
- Verify: `SliceRunner` on Windows and on Linux, all green.
- Document: the Fix section of item 240 updated.
- Gate, first run at 0fa4b673: red in Coverage. The browser test `RowButtons_OnDesktopViewport_SitInsideTheActionsCellOnOneLine` found the second and third row button 48 px below the first one. `docs/development/cycle-time-record.md` records the same failure in CI on 2026-11-06, with an unknown cause. No file of this branch reaches the page or the browser tests.
- Gate green at 0fa4b673.
- Merged `main` at eb32bf96 after item 238 was merged, in e4e877b5. The only conflict was this file. `SliceRunner` after the merge: 3 of 3 full runs on Linux passed with 31 cases each, and 1 run on Windows with 34.
- Gate green at e4e877b5. All 9 CI checks passed on the same commit, the first CI run of this item.
