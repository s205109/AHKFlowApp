# 225 - Name and remove the LaneFileLockPrimitive holder stall

## Metadata

- **Epic**: Test reliability
- **Type**: Bug
- **Interfaces**: none (`tests/LaneFileLockPrimitive.Tests.ps1`)
- **Difficulty**: to-be-determined
- **Stage**: 0-intake

## Blocked

**What would unblock this item:** a CI run fails with a `HOLDER-STALL` report from
`tests/LaneFileLockPrimitive.Tests.ps1`.

## Summary

The stall in backlog 224 did not reproduce in about 2,000 hosted runs. Backlog 224 made the Suite
report it as `HOLDER-STALL`. This item names the cause from the first such report and removes it.

## User story

As a developer, I want the cause of the holder stall named and removed, so that
`LaneFileLockPrimitive.Tests.ps1` stops failing once in a while with no code change.

## Acceptance criteria

Write each criterion as state a reader can observe in the repository, not as a change to it.
"The handler returns `Result.NotFound()` for a missing id" can be checked. "The old check is
removed" and "tests cover the new API" cannot.

- [ ] This item names the cause of the stall, and quotes the `HOLDER-STALL` report that shows it.
- [ ] The cause is gone: the Suite no longer stalls for that reason, and the item shows the
      evidence.
- [ ] This item links backlog 224 and its section "How to read a holder stall".

## Out of scope

- Other flaky Suites.
- Changing the report that backlog 224 added, unless the first report shows that it misleads.

## Notes / dependencies

- Follow-up of backlog 224 (`backlog/224-lanefilelockprimitive-holder-do-1ce0397a.md`). Read its
  section "How to read a holder stall" first.
- Spec: none — a bug with an unknown cause.
- Plan: none — blocked until a `HOLDER-STALL` report names the cause.
