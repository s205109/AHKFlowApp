# 237 - Delete the watch-task script

## Metadata

- **Epic**: Developer workflow
- **Type**: Chore
- **Interfaces**: none (`scripts/watch-task.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

`scripts/watch-task.ps1` finds no running task since early November 2026, because Claude Code
changed the names of its task folders. This item deletes the script and its Suite. Agents hand over
one PowerShell line instead, which follows the task output file by its full path.

## User story

As a developer, I want one short command that shows the live output of a long run, so that I can
tell a working run from a hung one. I do not want to maintain 2500 code lines for it.

## Acceptance criteria

- [ ] `scripts/watch-task.ps1` and `tests/WatchTask.Tests.ps1` do not exist, and
      `tests/powershell-suites.json` has no entry for the Suite.
- [ ] `.claude/CLAUDE.md` tells an agent which command to hand over for a background run. That
      command prints new lines as they arrive, and it stops at the line `[exited with code N]` or
      `[killed]`.
- [ ] `CONTEXT.md` holds no term that only the deleted script used.
- [ ] `docs/adr/0014-a-running-task-is-one-holding-its-file-open.md` says that the script is gone,
      and why.
- [ ] `-Mode Gate -Change Script` in `scripts/measure-test-modes.ps1` still changes a script that a
      Suite loads.
- [ ] No script, hook, test, rule or guide names the deleted script as something to run.

## Out of scope

- `src/`, `.github/`, the worktree guard, and the code of any hook.
- Records of past work, such as `docs/development/cycle-time-record.md`,
  `docs/development/test-audit-deferred.md` and `backlog/done/`.
- A new tool that finds a running task. The agent already knows the path of its task.

## Notes / dependencies

- This work builds on the branch of pull request 520 (item 236), which also changes the script. Merge
  pull request 520 first.
- Evidence of 2026-12-23, with Claude Code 2.1.355:
  - The script looks for a folder named after the project path. The folder name is now 16 hexadecimal
    digits. The first such folder is from 2026-11-03, and the last project folder with the old name is
    from 2026-11-06.
  - Agents handed over the command 81 times in November and 75 times in December. No short message of
    the user names the script in those months.
  - Claude Code gives the agent the full path of the file when a task starts.
  - Two live tasks kept the same file until the end, and Claude Code only added text to it. 1030 starts
    had 1030 different task IDs. So the code that handles a replaced file has no known use.
- The user chose "delete" over "repair" on 2026-12-23. A repair would depend on folder names that
  Claude Code does not document.
- Findings 3 to 6 of the outside review of pull request 520 are about this script. The deletion
  answers all four.
- Spec: none — a moderate item
- Plan: `docs/superpowers/plans/2026-12-23-delete-the-watch-task-script-plan-237.md`
