# Progress — backlog 222

Plan: `docs/superpowers/plans/2026-12-07-show-in-progress-backlog-items-plan-222.md`. Execution is inline.

- Task 1: done at 6cde5157 (parser move at 911a68f3). Tests: pass. Deferrals: none.
  - UTF-8 mutation, first try: with the `[Console]::OutputEncoding` line removed, the suite stayed green. The suite ran the script in a child `pwsh` after it set its own console to UTF-8, and the child inherited that code page. So the script's switch was never needed.
  - Fix: the suite now runs the script in its own process, with the console at code page 437. The script's lines arrive as strings, so only the decoding of gh's output depends on the script.
  - UTF-8 mutation, second try: line removed, one failure, the em dash assertion on #504. Line restored: `Show in-progress tests passed.`
- Task 2: done at f21ac7e5. Tests: pass. Deferrals: none.
  - Live smoke check, `pwsh -NoProfile -File scripts/show-in-progress.ps1` from the worktree, exit 0:

    ```
    #504                                               222  4-execute  Show in-progress backlog items in one list
    worktree wt-measure-the-three-slow-cycle-measures  196  0-intake   Measure the three slow cycle measures
    branch ccr-62c2caec-elcjpw                         222  1-pickup   Show in-progress backlog items in one list
    Done: 3 row(s).
    ```
- Simplify: done at 38de0126. The worktree lookup lists file names instead of reading every item file. There is one row constructor with no-item defaults, and the several-items title is derived. Skipped: a shared common file with take-stage-transition.ps1 (outside this diff), parallel gh calls, and `--jq` (D5).
- Verify: `tests/ShowInProgress.Tests.ps1` green after Simplify, live run `Done: 3 row(s).`. Final review (opus): 0 Critical, 0 Important, 5 Minor deferred.
- Document: all 11 acceptance boxes ticked; workflow.md section 4 names the script. Nothing else to document.
- Gate green at da420271. The first run failed CitationFreshness (two citations moved by the parser move); fixed in da420271.

## Failure edge to 4-execute (2026-12-07)

**Red evidence:**

```
Review round 1 of PR #504 at 8ba865c6, Outside review, four required findings, all CONFIRMED.
Reproduced with a throwaway script on Windows:
O1 git worktree list decoded at code page 437: "C:/.../caf<e9>/wt-x exists=False"; decoded as UTF-8: exists=True.
O2 scripts/show-in-progress.ps1, at revision 8ba865c6, built the open-branch list and the branch skip list from head.ref only, so a fork PR on a same-named branch hides a local worktree and a remote branch.
O3 a removed worktree stays in the porcelain as "prunable gitdir file points to non-existent location" and still gets a row, and its branch is skipped.
O4 Get-ChildItem -Filter on a folder with read denied: "no error, count=0"; without -Filter: "Access to the path ... is denied."
```

**Recovery task:** Task 3: fix review round 1 findings. O1 decode git worktree list as UTF-8. O2 only a pull request whose head repository is s205109/AHKFlowApp covers a worktree or a remote branch. O3 skip worktree records whose folder is gone. O4 list backlog folders without -Filter, so an access error ends in Failed:. Also Claude finding 2 (optional, same pass): end-to-end cases for the several-items row and the no-item remote branch row.


- Task 3: done at 8f648242. Tests: pass. Deferrals: none. RED first: 8 failures for O1 to O4. GREEN after the fix. UTF-8 mutation on the new shared helper: the em dash, café and row-count assertions failed, then passed once the line was restored.
- Simplify: nothing to simplify. The fix adds one helper, Invoke-Utf8Native, which replaces the encoding code in Invoke-GhApi, so no copy is left.
- Verify: tests/ShowInProgress.Tests.ps1 green; live run Done: 3 row(s).
- Document: the 11 acceptance boxes are still true. The workflow.md sentence names the ahead-of-main condition (42498227). Nothing else to document.
- Gate green at 0e2108a1. The coverage step failed once on E2E VersionHistoryFlowTests.RestoreOfSnapshotFailingCurrentRules_WarnsThenStillSaysWhyAfterAReload, with "Locator expected to be visible". It passed on a rerun. This branch changes no compiled code. An earlier run failed CitationFreshness on a bare citation in the failure record, fixed in 0e2108a1.

## Failure edge to 4-execute (2026-12-08)

**Red evidence:**

```
Review round 2 of PR #504 at d1c67720, Outside review, two required findings still open, both CONFIRMED.
O2 scripts/show-in-progress.ps1 uses -notin for both skip checks, which ignores case, so a pull request on fix/wt-case hides the distinct branch fix/wt-Case.
O3 the stale-record filter only tests whether the folder exists. A record that git marks prunable, with an empty folder recreated at its path, still prints a worktree row and hides its remote branch.
```

**Recovery task:** Task 4: fix review round 2 findings. O2 compare branch names with case in both skip checks (-cnotin). O3 skip worktree records that git marks prunable, as well as records whose folder is gone; ConvertFrom-WorktreePorcelain records the prunable line. Also the Claude optional citation: tests/CitationFreshness.Tests.ps1 must cite workflow.md:903.



- Task 4: done at b5e73be8. Tests: pass. Deferrals: none. RED first: 3 failures (no wt-C worktree line, a wt-emptied worktree line, branch lines missing fix/wt-B and fix/wt-emptied). GREEN after the fix. tests/WorktreeLockHonored.Tests.ps1 still passes with the new Prunable field.
- Citation fix for the Claude round 2 finding at 7aa22c24.
- Simplify: nothing to simplify. The fix changes two operators and one filter, and adds one parser field.
- Verify: tests/ShowInProgress.Tests.ps1 green.
- Document: the 11 acceptance boxes are still true. Nothing else to document.
- Gate green at ebf0507f. All five steps passed on the first run.
