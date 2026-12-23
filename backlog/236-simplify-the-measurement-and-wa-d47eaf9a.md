# 236 - Simplify the measurement and watch scripts

## Metadata

- **Epic**: Development process
- **Type**: Chore
- **Interfaces**: none (`scripts/watch-task.ps1`, `scripts/measure-test-modes.ps1`)
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

The measurement scripts and the watch script hold code that nobody uses any more, and edge cases
that cost more to maintain than they save. This item deletes that code. The purpose is less code to
maintain.

## User story

As the maintainer, I want fewer lines in the measurement and watch scripts so that a change to
them takes less time to understand and to test.

## Acceptance criteria

- [ ] `scripts/measure-process-friction.ps1` and `tests/ProcessFriction.Tests.ps1` do not exist,
      and `tests/powershell-suites.json` does not name the suite.
- [ ] `scripts/measure-verdict.ps1`, `scripts/measure-evidence.common.ps1` and
      `tests/MeasureEvidence.Tests.ps1` do not exist, and `tests/powershell-suites.json` does not
      name the suite.
- [ ] `scripts/measure-test-modes.ps1` has no `-Setting` and no `-SoakMode` parameter. Its other
      parameters work as before.
- [ ] `docs/development/friction-samples/` is unchanged, and each document about that measurement
      says that the script is gone.
- [ ] The pull request names each deleted edge case, its commit, why it is safe, and what happens
      now when it occurs. It also names the edge cases that were considered and kept.
- [ ] The pull request states the code lines of both scripts before the work, after part 2, and
      after part 3.

## Out of scope

- `src/`, `.github/`, the worktree guard, and the code of any hook.
- Shared code in other scripts that this work leaves without a user. The pull request lists it.
- Records of past work, such as `docs/development/cycle-time-record.md` and `backlog/done/`.

## Notes / dependencies

- The user wrote the scope and the rules in the prompt of 2026-12-23, and approved that prompt as
  the spec. The user also approved skipping the Design and Plan stages and the Outside review.
- Baseline at `1eaf67ef`, in code lines without blank lines and comments:
  `scripts/watch-task.ps1` has 1023 and `scripts/measure-test-modes.ps1` has 735.
- Spec: none — the approved prompt of 2026-12-23 is the spec
- Plan: none — the user approved skipping the Plan stage on 2026-12-23
