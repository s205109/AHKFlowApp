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
