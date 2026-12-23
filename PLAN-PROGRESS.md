- Task 1, delete the process friction measurement: done at 7f436ee5. Tests: pass. Deferrals: none.
- Task 2, delete the settings comparison mode: done at 97361c3f. Tests: pass. Deferrals: none.
- Task 3, delete edge cases: done at f46156ba. Tests: pass. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: the four affected Suites, green.
- Document: testing-workflow.md and the four friction documents updated, boxes ticked.
- Gate green at 4ef50944.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Claude review round 1 (review 6478162003) at f8515322. (1) A failed Fast or E2E run in measure-test-modes.ps1 no longer keeps its TRX files, and run.json is not written. main writes both, with Failed and Message. (2) watch-task.ps1 says that output is missing when a task ended before the first read, and nothing is missing. (3) The order liveness probe first, state read second in Get-WatchTaskRecord has no test: swapping the two lines keeps the Suite green. (4) No test covers the unfinished last line with -NoFollow: -KeepPartial from Record.Running keeps the Suite green. (5) Commit 5980ffa4 holds deletions that revert one by one, so it breaks the rule of one commit per deletion. Optional: (6) a -Root on a missing drive gives a PowerShell parameter error, (7) the promptSource rule of the Stop hook has no test.
```

**Recovery task:** Task 4: write the evidence of a failed run again, regression test first. Task 5: a true sentence for the end of a follow, regression test first. Task 6: cases for the probe order, for the unfinished last line with -NoFollow and for promptSource. Task 7: revert 5980ffa4, keep the missing folder check, and delete the rest again with one commit per deletion.


- Task 4, evidence of a failed run: done at 3c1cdfd2. Tests: pass. Deferrals: none.
- Task 5, a true notice at the end of a follow: done at b63b9ad3. Tests: pass. Deferrals: none.
- Task 6, cases for live behaviour that had lost its test: done at 3e6171f0 and d842bdf6. Tests: pass. Deferrals: none.
- Task 7, one commit per deletion: 5980ffa4 reverted at d45b6dc6 and split into 6837f055, f2516eb2, 9ed59209, 1aba2b66 and 897d8aff. The missing folder check stays, with a case at 9fe04c44. Tests: pass. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: the four affected Suites, green, and a broken copy that fails each new coverage case.
- Document: item 236 notes and the line numbers in item 212 updated. No guide describes the changed text.
- Gate green at 1d1a62d7, on the second run. The first run failed two time-based cases of MeasureTestModes.Tests.ps1 while 31 of 77 Suites ran over budget. This branch did not change those cases.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Claude review round 2 (review 6479169644) at 14dd0e22. (8) In Invoke-TimedRun of measure-test-modes.ps1, the age check reads the creation time of the timing folder after the run. On Linux that time moves when a file is added to the folder, so the copy can leave out a TRX file of the run itself. A passing Integration run with two stub projects kept only B.Tests.trx. Optional: (9) the pull request text says that the seven deleted WatchTask cases covered only deleted edge cases, and two of them covered more.
```

**Recovery task:** Task 8: read the start time before the run starts. The stub writes a timing file as the real recorder does, so the existing cases fail on Linux first.


- Task 8, the start time of a timed run on Linux: done at 5dac3256. Tests: pass, on Windows and in a Linux container. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: two cases of MeasureTestModes.Tests.ps1 fail on Linux without the fix. The whole Suite passes there with it.
- Document: item 236 notes and the line numbers in item 212 updated.
- Gate green at 8925a77b.

## Failure edge to 4-execute (2026-12-23)

**Red evidence:**

```
Outside review at 553092ce. (1) Required: watch-task.ps1 -NoFollow says 'This task is still running' under a printed exit marker, when the task ended between the search and the read. main prints the exit code. (2) Optional: in Invoke-TimedRun of measure-test-modes.ps1 a time stamp decides which run wrote a TRX file. A run that the test lock refuses copies the fresh TRX files of the run that holds the lock. (7) Optional: the same mode expression is calculated twice. Findings 3 to 6 are deferred to the separate watcher task, with the approval of the human.
```

**Recovery task:** Task 9: a message for -NoFollow that is true in both cases, regression test first. Task 10: decide by the run ID in attempt.txt which TRX files belong to a run, regression test first. Task 11: one mode expression.


- Task 9, a true message for -NoFollow: done at dcbb68d2. Tests: pass, also with dbac549b reverted. Deferrals: none.
- Task 10, the run ID decides which TRX files belong to a run: done at b0958378. Tests: pass, on Windows and in a Linux container. Deferrals: none.
- Task 11, one mode expression: done at 2bbe80ad. Tests: pass. Deferrals: findings 3 to 6 of the outside review go to the separate watcher task.
- Simplify: nothing to simplify.
- Verify: both new checks fail on the scripts before the fix, for the stated reason. Each of the nine deletion commits still reverts alone.
- Document: item 236 notes and the line numbers in item 212 updated. No guide describes the changed text.
- Gate green at 13cd5ff5. One real Fast run through measure-test-modes.ps1 kept its TRX file by run ID.
