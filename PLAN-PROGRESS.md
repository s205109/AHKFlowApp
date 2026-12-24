- Task 1, the setup names a git that gives no answer: done at ba6893b2. Tests: pass, on PowerShell 7 and Windows PowerShell 5.1. Deferrals: none.
- Task 2, the job check holds the process: done at 17b476a5. Tests: pass. Deferrals: none.
  - Ruling: the forced collection sits in a function of its own. The plan put it inside `Test-ProcessInJob`, and there the mutation passed. In fresh processes the inline form lost 0 of 24 handles, and the separate function lost 24 of 24. An object that is held lost 0 of 24. Cost if wrong: the case passes although the handle is lost, as before.
  - Mutation, handle read from `(Get-Process -Id $Process.Id).Handle`: `FAIL  On Windows every process of a Slice is in its job`, `IsProcessInJob gave no answer: The handle is invalid.`, exit code 1.
  - Without the mutation: `All SliceRunner cases passed.`, exit code 0.
- Task 3, the cleanup ends only processes of its Suite: done at 2053d1e6. Tests: pass. Deferrals: none.
  - Before the fix: `The cleanup ended a process that started after the marker was written.`
- Simplify: nothing to simplify.
- Verify: the setup Suite on PowerShell 7, on Windows PowerShell 5.1 and in a Linux container, and `SliceRunner` on Windows, all green. In a Linux container the new `SliceRunner` case passes. Two older cases there fail now and then, with and without this branch: they count an ended process that nobody has waited for as a running one.
- Document: item 238 has a Fix section and ticked boxes. No guide describes the changed text.
- Gate green at 966f7178.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Outside review, round 1. Required 1: Stop-MarkedProcess in tests/SliceRunner.Tests.ps1 ends a process that started up to 1 second after its marker. Required 2: with GIT_TRACE=1 tests/WorktreeLocalDevSetup.Tests.ps1 fails in the case for a folder with no repository, and it passes at c3e104f8.
```

**Recovery task:** Task R1: the marker stores the start time of its process, and the cleanup compares it exactly on Windows. Task R2: the setup Suite compares with the line that git itself prints. The same pass fixes the three optional findings: a test for a warning with an answer and for half an answer, the empty error line on Windows PowerShell 5.1, and the outdated citation in workflow.md.

- Task R1, the marker holds the start time of its process: done at c95941d4. Tests: pass. Deferrals: none.
  - Before the fix: `The cleanup ended process 28488, although its marker has another start time.`
  - Ruling: Windows compares exactly, Linux allows one second. Two readers got the same start time in 24 of 24 tries on Windows and in 0 of 24 on Linux, with at most 3.8 ms between them. Removing the tolerance from the old check was not possible: in 15 of 100 tries on Windows the file time of the marker was up to 5.2 ms before the start time. Cost if wrong: on Linux the cleanup could end a process that started within one second of the marked one and got the same number.
- Task R2, the setup Suite takes the expected text from git: done at ff467909. Tests: pass, also with GIT_TRACE=1. Deferrals: none.
  - Not reproduced: a translated git. Neither this computer nor the Linux container has the translations.
- Optional findings: done at ff467909 and 1108647b.
  - Before the fix, the empty line case showed `System.Management.Automation.RemoteException`. The two cases for an answer with a warning and for half an answer passed at once, because the code was right. Without the exit code check, `Half an answer from a failed git is not used.` fails.
- Simplify: nothing to simplify.
- Verify: the setup Suite on PowerShell 7 and on Windows PowerShell 5.1, and `SliceRunner` on Windows, all green. In a Linux container the new `SliceRunner` case passed in 3 of 3 runs. One of those runs failed in the older case `A process that outlives the first kill`, which item 240 fixes.
- Document: item 238 and the line numbers in `workflow.md` updated.
- Gate, first run at b2abc9f8: red. `MeasureTestModes.Tests.ps1` failed in `A slow head is discarded and the median is the flat tail`, with a median of 0.34 s against a limit of 0.3 s. A test run from another worktree was active on the computer. The fixture of that Suite loads no file that this branch changes. Alone, it passed in 2 of 3 runs. The other run failed in a different case that depends on time, `The warm-up ceiling caps the runs and never the wait`.
- Gate green at b2abc9f8.

## Failure edge to 4-execute (2026-12-24)

**Red evidence:**

```
Outside review, round 2. Required 1: on Linux, Stop-MarkedProcess in tests/SliceRunner.Tests.ps1 still accepts a process whose start time differs from the marker by up to 1 second. With a difference of 500 ms in the test, the Suite fails in a Linux container: The cleanup ended process 942, although its marker has another start time.
```

**Recovery task:** Task R3: on Linux the marker holds the start time of the kernel, field 22 of /proc/<id>/stat, and the cleanup compares it exactly. The test uses a difference of 500 ms on Linux too. No pidfd: the human accepted that part of the suggested fix as declined.

- Task R3, the cleanup compares the start time of the kernel on Linux: done at 96b27c61. Tests: pass. Deferrals: none.
  - Before the fix, on Linux with a difference of 500 ms: `The cleanup ended process 942, although its marker has another start time.`, exit code 1.
  - Two readers got the same kernel value in 24 of 24 tries. The .NET value differed by up to 8 ms.
  - Ruling: no pidfd. The human accepted this on 2026-12-24. It covers only the moment between the check and the kill. Linux here has 4194304 process numbers, and at the fastest rate measured, 5194 each second, a number comes back after about 13 minutes. Cost if wrong: in that moment the cleanup could end a program that got the same number.
- Simplify: `Get-StartTime` has one definition, which the fake program shares.
- Verify: `SliceRunner` on Windows is green. The cleanup case passed in 3 of 3 Linux runs. Two of those runs failed in older cases that item 240 fixes. Together with item 240, 3 of 3 Linux runs passed with 31 cases each.
- Document: the Fix section of item 238 updated.
- Gate green at 11e10497.
