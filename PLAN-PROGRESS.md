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
Outside review, round 1. Required 1: tests/SliceRunner.Tests.ps1:373 lets the cleanup end a process that started up to 1 second after its marker. Required 2: with GIT_TRACE=1 the setup Suite fails at tests/WorktreeLocalDevSetup.Tests.ps1:797 and passes at c3e104f8.
```

**Recovery task:** Task R1: the marker stores the start time of its process, and the cleanup compares it exactly on Windows. Task R2: the setup Suite compares with the line that git itself prints. The same pass fixes the three optional findings: a test for a warning with an answer and for half an answer, the empty error line on Windows PowerShell 5.1, and the citation in workflow.md:374.

