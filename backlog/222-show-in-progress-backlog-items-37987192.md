# 222 - Show in-progress backlog items in one list

## Metadata

- **Epic**: Developer workflow
- **Type**: Tooling
- **Interfaces**: none (scripts)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

No single command shows which backlog items are in progress. A read-only script prints one line
for each open pull request, with the item number, title, Stage and pull request number.

## User story

As the maintainer, I want one command that lists the work in progress, so that I can see what is
open without reading every pull request and every worktree.

## Detail

An item's Stage changes on its work branch, not on `main`
(`docs/development/workflow.md:869`, "The field lives in the work branch during a task. The draft pull request is the live").
So the `backlog/` folder on `main` cannot show what is in progress. The open pull requests can.

An `in-progress/` folder was considered and rejected, for three reasons:

1. The move to that folder happens on the work branch. The Ship pull request then moves the item
   to `backlog/done/`. So on `main` the item goes from `backlog/` to `done/` in one merge, and
   `in-progress/` is always empty.
2. To show the move on `main`, the move needs a commit on `main`, or one extra pull request for
   each item. The pre-commit hook refuses the first, and the second doubles the pull requests.
3. The folder repeats the Stage field. The process keeps one record of where work stands
   (`docs/development/workflow.md:4`, "One durable record says where a piece of work stands.").

Every tracked item opens a draft pull request at Pickup, and its title holds `(backlog NNN)`
(`AGENTS.md:292`, "Put `(backlog NNN)` in a pull request title.").
Do not trust the title for the number. A title can go stale. Read the item file on the branch.

The script can read the Stage line with the existing helper
(`scripts/backlog-snapshot.common.ps1:23`, "function Get-SingleBacklogStage {").
It must look up the item's path, because the item can live in a subfolder
(`docs/development/workflow.md:359`, "**Look the path up; do not hard-code `backlog/`.** Ship moves the item to `backlog/done/`").

## Acceptance criteria

- [ ] `scripts/show-in-progress.ps1` prints one row for each open pull request, draft or ready.
      Each row holds the item number, the item title, the Stage and the pull request number
- [ ] The script reads the Stage from the item file on `origin/<branch>`, in any backlog folder,
      and not from the pull request title
- [ ] A row for an item in `backlog/blocked/` on its branch says `blocked`, because the folder
      supersedes the Stage field
- [ ] A row for a housekeeping round shows the `Stage:` line from the round pull request body
- [ ] A pull request with no backlog item and no `Stage:` line still prints a row, marked
      `no item`
- [ ] A local worktree with no pull request prints a row with its name and the Stage from its
      working copy
- [ ] The script calls only `gh api` REST endpoints, so it also runs in a cloud session, where
      `gh pr list` is refused
- [ ] The script writes nothing: no file, no commit, no push, no pull request change
- [ ] A remote branch with no pull request and no local worktree prints a line, when it holds
      commits that `main` does not have
- [ ] A PowerShell suite proves the rows from fixture data, and `tests/powershell-suites.json` lists
      it with a `platform` array
- [ ] `docs/development/workflow.md` section 4 names the script next to the sentence about the
      live pointer from `main`

## Out of scope

- An `in-progress/` folder, or any other second record of the Stage. See **Detail**
- Any change to an item, a branch or a pull request. The script only reads
- A web page or HTML board. A text list in the terminal is enough

## Notes / dependencies

- Filed from a chat about an `in-progress/` folder. The chat decided against the folder.
- Spec: none — a `moderate` item jumps from Pickup to Plan and needs no spec.
- Plan: `docs/superpowers/plans/2026-12-07-show-in-progress-backlog-items-plan-222.md`
- Answered in Plan: the script also lists a remote branch that has no pull request and no local
  worktree, when the branch holds commits that `main` does not have. The human chose this on
  2026-12-07. See D8 of the plan.
